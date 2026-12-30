using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Orbit
{
    // Progress and lifetime rewards must always come from the same snapshot.
    // Settings and diagnostic logs stay local to the machine.
    public sealed class OrbitSaveStore
    {
        [Serializable] sealed class Snapshot
        {
            public int format;
            public string state, meta, checksum;
        }
        [Serializable] sealed class Version { public int version = 0; }

        public enum Result { Empty, Loaded, Migrated, Recovered, Damaged, Newer, Unavailable }
        public string DirectoryPath { get; }
        public string Primary => Path.Combine(DirectoryPath, "progress.json");
        public string Backup => Path.Combine(DirectoryPath, "previous.json");
        string Staged => Path.Combine(DirectoryPath, "progress.tmp");
        public bool Writable { get; private set; }
        public string LastError { get; private set; }
        string lastChecksum;
        bool preserveBackup;
        readonly Func<string, string> legacy;

        public OrbitSaveStore(string directory, Func<string, string> legacyRead = null)
        {
            DirectoryPath = directory;
            legacy = legacyRead;
        }

        public static OrbitSaveStore Current()
        {
#if UNITY_EDITOR
            // Never let a PlayMode run touch a player's save.
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-runTests") >= 0)
                return new OrbitSaveStore(Path.Combine(Application.temporaryCachePath, "OrbitTests", Guid.NewGuid().ToString("N")));
            const string channel = "editor";
#elif ORBIT_STOVE
            const string channel = "stove";
#elif ORBIT_STEAM
            const string channel = "steam";
#else
            const string channel = "standalone";
#endif
            string dir = Path.Combine(Application.persistentDataPath, "Profiles", channel);
#if ORBIT_STOVE || ORBIT_STEAM
            return new OrbitSaveStore(dir);
#else
            return new OrbitSaveStore(dir, key => PlayerPrefs.GetString(key, ""));
#endif
        }

        static string Digest(string state, string meta)
        {
            using var sha = SHA256.Create();
            return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(state + "\n" + meta)));
        }

        static Result Decode(string state, string meta, out SweepSim sim)
        {
            sim = null;
            if (string.IsNullOrEmpty(state) || string.IsNullOrEmpty(meta)) return Result.Damaged;
            try
            {
                var header = JsonUtility.FromJson<Version>(state);
                if (header == null || header.version < 35) return Result.Damaged;
                if (header.version > SweepState.CurrentVersion) return Result.Newer;
                return SweepGame.TryLoad(state, meta, out sim) ? Result.Loaded : Result.Damaged;
            }
            catch (ArgumentException) { return Result.Damaged; }
        }

        Result Read(string path, out SweepSim sim)
        {
            sim = null;
            string json;
            try { json = File.ReadAllText(path); }
            catch (FileNotFoundException) { return Result.Empty; }
            catch (DirectoryNotFoundException) { return Result.Empty; }
            Snapshot snap;
            try { snap = JsonUtility.FromJson<Snapshot>(json); }
            catch (ArgumentException) { return Result.Damaged; }
            if (snap == null) return Result.Damaged;
            if (snap.format > 1) return Result.Newer;
            if (snap.format != 1 || snap.checksum != Digest(snap.state, snap.meta)) return Result.Damaged;
            var result = Decode(snap.state, snap.meta, out sim);
            if (result == Result.Loaded && path == Primary) lastChecksum = snap.checksum;
            return result;
        }

        Result LegacyPair(string suffix, out SweepSim sim)
        {
            sim = null;
            string state = legacy("sweep.state" + suffix), meta = legacy("sweep.meta" + suffix);
            if (string.IsNullOrEmpty(state) && string.IsNullOrEmpty(meta)) return Result.Empty;
            return Decode(state, meta, out sim);
        }

        public Result Open(out SweepSim sim)
        {
            Writable = preserveBackup = false;
            lastChecksum = LastError = null;
            sim = null;
            try
            {
                var result = Read(Primary, out sim);
                if (result == Result.Newer) return result;
                if (result == Result.Loaded) { Writable = true; return result; }
                var backup = Read(Backup, out sim);
                if (backup == Result.Newer) return backup;
                if (backup == Result.Loaded)
                {
                    preserveBackup = Writable = true;
                    return Result.Recovered;
                }
                if (result != Result.Empty || backup != Result.Empty) return Result.Damaged;
                // A first save may have been flushed but not renamed when the player
                // exited. Never let a staged file displace either committed generation.
                if (File.Exists(Staged))
                {
                    var pending = Read(Staged, out sim);
                    if (pending == Result.Newer) return pending;
                    if (pending == Result.Loaded)
                    {
                        File.Move(Staged, Primary);
                        Writable = true;
                        return Result.Recovered;
                    }
                }
                if (legacy != null)
                {
                    result = LegacyPair("", out sim);
                    if (result == Result.Newer) return result;
                    if (result == Result.Loaded) { Writable = true; return Result.Migrated; }
                    backup = LegacyPair(".good", out sim);
                    if (backup == Result.Newer) return backup;
                    if (backup == Result.Loaded) { Writable = true; return Result.Recovered; }
                    // Older versions could deliberately clear only the active run. Prefer
                    // a complete pair above, then retain a valid lifetime record on its own.
                    if (string.IsNullOrEmpty(legacy("sweep.state")) && !string.IsNullOrEmpty(legacy("sweep.meta"))
                        && SweepGame.TryLoad("", legacy("sweep.meta"), out sim))
                    {
                        Writable = true;
                        return Result.Migrated;
                    }
                    if (result == Result.Damaged || backup == Result.Damaged) return Result.Damaged;
                }
                Directory.CreateDirectory(DirectoryPath);
                Writable = true;
                return Result.Empty;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                LastError = e.Message;
                return Result.Unavailable;
            }
        }

        public bool Write(SweepSim sim, bool reset = false)
        {
            if (!Writable || sim == null) return false;
            string temp = Staged;
            try
            {
                SweepSaveValidation.Validate(sim.S, sim.M);
                var snap = new Snapshot { format = 1, state = JsonUtility.ToJson(sim.S), meta = JsonUtility.ToJson(sim.M) };
                snap.checksum = Digest(snap.state, snap.meta);
                if (!reset && lastChecksum == snap.checksum && File.Exists(Primary) && File.Exists(Backup)) return true;
                byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(snap));
                Directory.CreateDirectory(DirectoryPath);
                using (var file = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    file.Write(bytes, 0, bytes.Length);
                    file.Flush(true);
                }
                // Reset clears the fallback first. An interrupted reset must not resurrect
                // the previous campaign on the next load.
                if (reset) File.Copy(temp, Backup, true);
                // Never promote damaged data to the recovery slot.
                if (File.Exists(Primary))
                {
                    string old = preserveBackup ? Path.Combine(DirectoryPath, "damaged-" + Guid.NewGuid().ToString("N") + ".json") : Backup;
                    File.Replace(temp, Primary, reset ? null : old);
                }
                else File.Move(temp, Primary);
                preserveBackup = false;
                lastChecksum = snap.checksum;
                LastError = null;
                if (!File.Exists(Backup)) File.Copy(Primary, Backup, true);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is FormatException)
            {
                LastError = e.Message;
                return false;
            }
        }
    }
}

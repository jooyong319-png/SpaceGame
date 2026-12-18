using System;

namespace SalvageRun.Orbit.Sim
{
    // One pending cue belongs to this pilot. Save it with settlement, before opening the report.
    public static class DockStory
    {
        public static bool Seen(SweepMeta m, string id) => m.flags.Contains("dock:" + id);
        public static void Remember(SweepMeta m, string id)
        {
            if (!string.IsNullOrEmpty(id) && !Seen(m,id)) m.flags.Add("dock:" + id);
        }

        public static void NewSeason(SweepMeta m)
        {
            m.seasonStart = m.clone + 1;
            m.pendingEpisode = 0;
            m.flags.RemoveAll(f => f != null && (f.StartsWith("dock:", StringComparison.Ordinal)
                || f.StartsWith("broadcast:gate:", StringComparison.Ordinal)
                || f.StartsWith("chat:", StringComparison.Ordinal)));
        }

        public static string AfterRun(SweepState s, SweepMeta m, int zone)
        {
            if (s.dead || m.won || m.endless || zone < 0 || zone >= SweepSim.OrbitOrder.Length) return null;
            int loss = Math.Max(0, m.clone - Math.Max(1,m.seasonStart));
            string Unseen(string id) => Seen(m,id) ? null : id;
            if (s.runs == 1 && loss > 0)
            {
                if (loss == 1) return Unseen(Seen(m,"A02") ? "B01" : "B02");
                if (loss == 2) return Unseen("B04");
                if (loss == 3) return Unseen("B06");
                return Unseen(loss % 2 == 0 ? "B08" : "B09");
            }
            if (s.runs == 3 && loss > 0)
                return Unseen(loss == 1 ? "B03" : loss == 2 ? "B05" : loss == 3 ? "B07" :
                    loss % 2 == 0 ? "B10" : "B12");
            // Let an ordinary day slip in between the familiar gestures on later shifts.
            if (s.runs == 2 && loss >= 1 && loss <= 3)
                return Unseen(loss == 1 ? "D02" : loss == 2 ? "D03" : "D04");
            if (loss >= 4 && zone >= 8 && !Seen(m,"B11")) return "B11";
            if (m.legend > 0 && loss == 0 && s.runs == 4) return Unseen("L04");
            if (zone == 0 && loss == 0 && s.runs <= 3)
                return Unseen(s.runs == 1 ? "A01" : s.runs == 2 ? "D01" : "A02");
            if (zone > 0 && !Seen(m,"A"+(2*zone+2).ToString("00")))
                return "A"+(2*zone+2).ToString("00");
            // On a clean run every fourth return can be a gate clear. Use the quiet
            // preparation day instead, and leave a full sortie before the boss.
            if (s.gateWait != 1 || zone == 0) return null;
            string everyday = zone switch
            {
                1 => "C07", 2 => "C08", 3 => "C13", 5 => "C15", 6 => "C11", 8 => "C10",
                _ => null
            };
            if (everyday == null) return null;
            if (!Seen(m,everyday)) return everyday;
            // On repeat trips, let someone else call rather than replaying the same joke.
            for (int i = 0; i < 18; i++)
            {
                string id = "C"+(1+(m.totalRuns+i)%18).ToString("00");
                if (!Seen(m,id)) return id;
            }
            return null;
        }

        public static string TakeReturn(SweepState s, SweepMeta m, bool fullChat)
        {
            int rank = m.pendingEpisode - 1;
            m.pendingEpisode = 0;
            string id = s.pendingRadio;
            s.pendingRadio = null;
            if (s.dead || m.won || m.endless) return null;
            if (rank >= 0 && rank < SweepSim.OrbitOrder.Length)
            {
                string flag = "broadcast:gate:" + rank;
                if (m.flags.Contains(flag)) return null;
                m.flags.Add(flag);
                id = "A" + (rank*2+3).ToString("00");
                // Don't answer a deleted chat comment the player never saw.
                if (rank == 4 && (!fullChat || !Seen(m,"J02") && !m.flags.Contains("chat:intrusion:4"))) return null;
            }
            if (string.IsNullOrEmpty(id) || Seen(m,id)) return null;
            Remember(m,id);
            return id;
        }
    }
}

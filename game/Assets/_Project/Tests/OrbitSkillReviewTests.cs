using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using SalvageRun.Orbit;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.Tests
{
    public class OrbitSkillReviewTests
    {
        static int Index(string id) => Array.FindIndex(SweepSim.Nodes, n => n.id == id);
        static object Call(SweepSim sim, string method, params object[] args) => typeof(SweepSim).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(sim, args);
        static SweepSim New() { var sim = new SweepSim(null, null, 101); sim.PickMain(0); return sim; }

        [Test]
        public void VolleyStartsAttackingOnTheNextTick()
        {
            var sim=New();sim.S.lv[Index("w_laser")]=1;sim.S.lv[Index("w_mine")]=1;sim.S.lv[Index("v_volley")]=1;
            sim.StartRun();sim.R.junk.Clear();sim.R.junk.Add(new Junk{x=650,y=300,k=SweepSim.Sat,hp=10000,max=10000,fade=1});sim.R.volley=1;
            Assert.That(sim.FireVolley(),Is.True);sim.Events.Clear();Call(sim,"VolleyTick",.01);
            Assert.That(sim.Events.Any(e=>e.kind==SwEv.Proc),Is.True);
        }
        [Test]
        public void ReturningHarpoonStillWorksWhenTheFirstTargetDies()
        {
            int Damage(int level)
            {
                var sim=new SweepSim(new SweepState{main=SweepSim.HarpoonShip},new SweepMeta(),101);sim.S.lv[Index("fh_c")]=level;
                sim.StartRun();sim.R.junk.Clear();sim.R.ax=400;sim.R.ay=300;
                var first=new Junk{x=400,y=300,k=SweepSim.Chip,hp=1,max=1,fade=1};
                var second=new Junk{x=450,y=300,k=SweepSim.Sat,hp=10000,max=10000,fade=1};sim.R.junk.Add(first);sim.R.junk.Add(second);
                Call(sim,"Harpoon");Assert.That(first.dead,Is.True);return 10000-second.hp;
            }
            Assert.That(Damage(1),Is.GreaterThan(Damage(0)));
            Assert.That(Damage(2),Is.GreaterThan(Damage(1)));
        }
        [Test]
        public void StoredBlastMultiplierChangesActualDamage()
        {
            var sim=New();sim.StartRun();sim.R.junk.Clear();
            var target=new Junk{x=650,y=300,k=SweepSim.Chip,hp=10000,max=10000,fade=1};sim.R.junk.Add(target);
            Call(sim,"DoBlastScaled",650d,300d,50d,true,1d);int first=10000-target.hp;target.hp=10000;
            Call(sim,"DoBlastScaled",650d,300d,50d,true,2d);Assert.That(10000-target.hp,Is.EqualTo(first*2));
        }
        [Test]
        public void MineOnlyShowsItsBlastAtDetonation()
        {
            var sim = New();
            sim.S.lv[Index("w_mine")] = 1;
            sim.S.lv[Index("w_mine_u")] = 2;
            sim.StartRun();
            sim.R.junk.Clear();
            sim.Events.Clear();
            sim.DebugFireW(4, 650, 300);
            var placement = sim.Events.Single(e => e.kind == SwEv.Ring);
            Assert.That(placement.k, Is.EqualTo(SweepSim.MinePlacementRing));
            Assert.That(placement.k, Is.Not.EqualTo(3), "Electric impact on launch");
            Assert.That(sim.Events.Any(e => e.kind == SwEv.Blast), Is.False);

            var mine = sim.R.mines.Single();
            sim.R.junk.Add(new Junk { x = mine.x, y = mine.y, k = SweepSim.Sat, hp = 1000, max = 1000, fade = 1 });
            Call(sim, "Mines", sim.MineArmSeconds);
            Call(sim, "Mines", .01);
            Assert.That(sim.Events.Any(e => e.kind == SwEv.Blast), Is.False);
            sim.Tick(.02, 650, 300, false, false);
            var blast = sim.Events.Single(e => e.kind == SwEv.Blast && e.k == SweepSim.MineBlastFx);
            Assert.That(blast.x, Is.EqualTo(mine.x));
            Assert.That(blast.y, Is.EqualTo(mine.y));
            Assert.That(blast.v, Is.EqualTo(mine.R * sim.BlastK).Within(.001));
        }
        [Test]
        public void MineAwakeningCreatesAnImmediateWorkingFenceWithinCapacity()
        {
            var sim=New();sim.S.lv[Index("w_mine")]=1;sim.S.lv[Index("w_mine_u")]=1;sim.S.lv[Index("w_mine_a")]=1;
            sim.StartRun();sim.R.junk.Clear();var target=new Junk{x=650,y=300,k=SweepSim.Sat,hp=1000,max=1000,fade=1};sim.R.junk.Add(target);
            sim.DebugFireW(4,650,300);Assert.That(sim.R.mines.Count,Is.EqualTo(2));sim.Events.Clear();Call(sim,"Mines",.01);
            Assert.That(target.hp,Is.LessThan(1000));Assert.That(sim.Events.Any(e=>e.kind==SwEv.Laser&&e.k==16),Is.True);
            for(int n=0;n<8;n++)sim.DebugFireW(4,650,300);Assert.That(sim.R.mines.Count,Is.EqualTo(6));
        }
        [Test]
        public void OrbitalAwakeningExpandsBeyondTheInitialClearedArea()
        {
            var sim=New();sim.StartRun();sim.R.junk.Clear();sim.S.lv[Index("w_orb_a")]=1;
            sim.DebugFireW(8,650,300);double initial=sim.R.pend[0].R;
            var after=sim.R.pend.Where(p=>p.orbAfter).OrderBy(p=>p.t).ToArray();Assert.That(after.Length,Is.EqualTo(3));
            Assert.That(after[1].R,Is.GreaterThan(initial));Assert.That(after[2].R,Is.EqualTo(initial*1.5).Within(.001));
            Assert.That(after[0].R,Is.LessThan(after[1].R));Assert.That(after[1].R,Is.LessThan(after[2].R));
        }
        [Test]
        public void IcefallLocksSixNearestAndFollowsTheOriginalTargets()
        {
            var s=New();
            s.S.lv[Index("w_frz_a")]=1;
            s.S.lv[Index("w_frz_u")]=3;
            s.StartRun();
            var r=s.R;
            r.junk.Clear(); r.ax=480; r.ay=270;
            for(int i=8;i>=1;i--)r.junk.Add(new Junk{id=i,k=SweepSim.Sat,x=480+12*i,y=270,hp=5000,max=5000,fade=1});
            var objective=new Junk{bossProjectile=true,x=480,y=270,hp=3,max=3};
            r.junk.Add(objective);
            Call(s,"Awaken");
            CollectionAssert.AreEqual(new[]{1,2,3,4,5,6},r.frostLances.Select(p=>p.target.id));
            Assert.That(objective.frz,Is.Zero);
            Assert.That(r.junk[0].frz,Is.Zero);
            var first=r.frostLances[0];
            var second=r.frostLances[1];
            first.target.x+=32;
            int hp=first.target.hp,otherHp=second.target.hp;
            r.awkG=0;
            r.t=first.arrival-.001; Call(s,"TickFrostLances");
            Assert.AreEqual(hp,first.target.hp);
            r.t=first.arrival; Call(s,"TickFrostLances");
            Assert.That(first.x,Is.EqualTo(first.target.x));
            Assert.Less(first.target.hp,hp);
            Assert.AreEqual(otherHp,second.target.hp);
            hp=first.target.hp;
            second.target.dead=true;
            r.t+=.11; Call(s,"TickFrostLances");
            Assert.AreEqual(otherHp,second.target.hp);
            Assert.AreEqual(hp,first.target.hp);
            Assert.AreEqual(0,r.awkG);
            Assert.Greater(r.dmgBy[5],0);
            r.t+=.36; Call(s,"TickFrostLances");
            r.t+=SweepSim.FrostLanceAfter+.01; Call(s,"TickFrostLances");
            Assert.IsEmpty(r.frostLances);
        }

        [Test]
        public void LastFlightWaitsForTheFinalLanceBeforeSignOff()
        {
            var s=New();
            s.M.cleanReady=true;
            s.S.lv[Index("w_frz_a")]=1;
            s.StartRun();
            var r=s.R;
            r.junk.Clear();
            r.fuel=.001;
            r.ax=480; r.ay=270;
            r.junk.Add(new Junk {k=SweepSim.Sat,x=484,y=270,hp=2000,max=2000,fade=1});
            Call(s,"Awaken");
            var lance=r.frostLances.Single();
            s.Tick(.05,r.ax,r.ay,false,false);
            Assert.IsFalse(r.over);
            for(int i=0;i<30 && !r.over;i++)s.Tick(.05,r.ax,r.ay,false,false);
            Assert.IsTrue(lance.landed);
            Assert.IsTrue(s.M.awaitingSignOff && s.M.won);
            Assert.IsTrue(s.SignOff());
            Assert.IsFalse(s.SignOff());
        }

        [Test]
        public void IcefallDoesNotStealCargoOrRetargetAnEmptySpace()
        {
            var s=New();
            s.S.lv[Index("w_frz_a")]=1;
            s.StartRun();
            var r=s.R;
            r.junk.Clear();
            r.ax=480; r.ay=270;
            r.junk.Add(new Junk {fuelDrop=true, x=481,y=270,hp=100});
            r.junk.Add(new Junk {cargoCache=true, x=482,y=270,hp=100});
            r.junk.Add(new Junk {charged=true, x=483,y=270,hp=100});
            Call(s,"Awaken");
            Assert.IsEmpty(r.frostLances);
            var original=new Junk {k=SweepSim.Sat,x=484,y=270,hp=2000,max=2000,fade=1};
            r.junk.Add(original);
            Call(s,"Awaken");
            Assert.AreSame(original,r.frostLances.Single().target);
            int hp=original.hp;
            r.junk.Remove(original);
            var replacement=new Junk {k=SweepSim.Sat,x=484,y=270,hp=2000,max=2000,fade=1};
            r.junk.Add(replacement);
            r.t=r.frostLances[0].arrival;
            Call(s,"TickFrostLances");
            Assert.AreEqual(2000,replacement.hp);
            Assert.AreEqual(hp,original.hp);
        }

        [Test]
        public void FrostAwakeningKeepsTheFinalUpgradeDamageBonus()
        {
            int Damage(int level)
            {
                var sim=New();sim.S.lv[Index("w_frz")]=1;sim.S.lv[Index("w_frz_u")]=level;sim.S.lv[Index("w_frz_a")]=1;
                sim.StartRun();sim.R.junk.Clear();sim.R.ax=650;sim.R.ay=300;
                var target=new Junk{x=650,y=300,k=SweepSim.Chip,hp=10000,max=10000,fade=1};sim.R.junk.Add(target);
                Call(sim,"Awaken");return 10000-target.hp;
            }
            Assert.That(Damage(3),Is.GreaterThanOrEqualTo(Damage(2)*1.2));
        }
        [Test]
        public void DelayedMineAndClusterKeepTheirFinalUpgradeDamage()
        {
            var sim=New();sim.StartRun();sim.R.junk.Clear();
            sim.S.lv[Index("w_mine")]=1;sim.S.lv[Index("w_mine_u")]=3;
            sim.DebugFireW(4,650,300);
            Assert.That(sim.R.mines.Single().powerScale,Is.EqualTo(2));
            sim.R.junk.Add(new Junk{x=650,y=300,k=SweepSim.Chip,hp=10000,max=10000,fade=1});
            Call(sim,"Mines",.5);Call(sim,"Mines",.01);
            Assert.That(sim.R.pend.Single(p=>p.wid==4).powerScale,Is.EqualTo(2));
            sim.R.pend.Clear();sim.S.lv[Index("w_clus")]=1;sim.S.lv[Index("w_clus_u")]=2;
            sim.DebugFireW(6,650,300);double before=sim.R.pend[0].dk;
            sim.R.pend.Clear();sim.S.lv[Index("w_clus_u")]=3;sim.DebugFireW(6,650,300);
            Assert.That(sim.R.pend[0].dk,Is.EqualTo(before*SweepSim.UpgradeDamageScale(3)/SweepSim.UpgradeDamageScale(2)).Within(.0001));
        }
        [TestCase(TeslaCast.Upgraded)]
        [TestCase(TeslaCast.Awakened)]
        public void TeslaSurfaceKeepsTheCastAndBothActualBoltEndpoints(TeslaCast cast)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var shader = Resources.Load<Shader>("vfx/TeslaSurface");
            Assert.That(shader, Is.Not.Null);
            if (!shader.isSupported) Assert.Ignore("Tesla shader unavailable on this graphics device");
            var go = new GameObject("Tesla discharge test");
            go.SetActive(false);
            var game = go.AddComponent<SweepGame>();
            var sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0,0,1,1), new Vector2(.5f,.5f));
            try
            {
                typeof(SweepGame).GetField("square", flags).SetValue(game, sprite);
                var sim = game.sim = New();
                sim.StartRun();
                sim.R.junk.Clear();
                sim.R.junk.Add(new Junk { x=638, y=269, k=SweepSim.Sat, hp=10000, max=10000, fade=1 });
                var orb = new Orb { x=588, y=298, there=true, tesla=cast };
                sim.R.orbs.Add(orb);
                sim.Events.Clear();
                Call(sim, "OrbTick", .01);
                var bolt = sim.Events.Single(e => e.kind == SwEv.Bolt);
                Assert.That(bolt.tesla, Is.EqualTo(cast));
                object Invoke(string method, params object[] args) =>
                    typeof(SweepGame).GetMethod(method, flags).Invoke(game, args);
                Assert.That(Invoke("TryTeslaArc", new SwEvent { kind=SwEv.Bolt }), Is.False);
                Assert.That(Invoke("TryTeslaArc", bolt), Is.True);
                Invoke("DrawTeslaSalvos");
                var block = new MaterialPropertyBlock();
                var views = go.GetComponentsInChildren<SpriteRenderer>(true);
                var arc = views.Single(v => {
                    v.GetPropertyBlock(block);
                    return v.enabled && block.GetVector("_TeslaGrid").z == 0;
                });
                Assert.That(arc.sharedMaterial.shader, Is.EqualTo(shader));
                arc.GetPropertyBlock(block);
                var phase = block.GetVector("_TeslaPhase");
                Assert.That(phase.w > 0, Is.EqualTo(cast == TeslaCast.Awakened));
                float pixel = SweepGame.EffectPixelSize(game.OrthoBase, game.PixH);
                var offset = arc.transform.right * (phase.y * pixel * .5f);
                Assert.That(Vector3.Distance(arc.transform.position-offset, game.PxToWorld(bolt.x,bolt.y)), Is.LessThan(.001f));
                Assert.That(Vector3.Distance(arc.transform.position+offset, game.PxToWorld(bolt.x2,bolt.y2)), Is.LessThan(.001f));
                orb.x += 12;
                sim.R.t += .03;
                Invoke("DrawTeslaSalvos");
                arc.GetPropertyBlock(block);
                offset = arc.transform.right * (block.GetVector("_TeslaPhase").y * pixel * .5f);
                Assert.That(Vector3.Distance(arc.transform.position-offset, game.PxToWorld(orb.x,orb.y)), Is.LessThan(.001f));
                Assert.That(Vector3.Distance(arc.transform.position+offset, game.PxToWorld(bolt.x2,bolt.y2)), Is.LessThan(.001f));
                orb.t = sim.TeslaHoverDuration;
                Call(sim, "OrbTick", .01);
                var pulse = sim.Events.Single(e => e.kind == SwEv.Ring && e.k == 3);
                Assert.That(pulse.tesla, Is.EqualTo(cast));
                Assert.That(Invoke("TryTeslaBurst", pulse, game.PxToWorld(pulse.x,pulse.y)), Is.True);
                sim.R.t += .15;
                Invoke("DrawTeslaSalvos");
                var burst = views.Single(v => v.enabled);
                burst.GetPropertyBlock(block);
                Assert.That(block.GetVector("_TeslaPhase").y*pixel, Is.EqualTo(sim.BurstR/SweepGame.PxPerUnit).Within(.001));
                sim.R.over = true;
                Invoke("DrawTeslaSalvos");
                Assert.That(views.All(v => !v.enabled), Is.True);
            }
            finally
            {
                var material = (Material)typeof(SweepGame).GetField("teslaSurface", flags).GetValue(game);
                UnityEngine.Object.DestroyImmediate(go);
                UnityEngine.Object.DestroyImmediate(sprite);
                if (material != null) UnityEngine.Object.DestroyImmediate(material);
            }
        }

        [Test]
        public void ClusterHitsKeepTheirOwnSplitAndAwakeningDuringOverlappingSalvos()
        {
            var sim = New();
            sim.S.lv[Index("w_clus")] = 1;
            sim.S.lv[Index("w_clus_u")] = 2;
            sim.S.lv[Index("w_clus_a")] = 1;
            sim.StartRun();
            sim.R.junk.Clear();
            sim.Events.Clear();
            sim.ManualFire = true;
            sim.R.ax = 600; sim.R.ay = 290;
            sim.R.awkG = 1;
            Call(sim, "MainShotAfter");
            sim.DebugFireW(6, 600, 290);
            var flights = sim.Events.Where(e => e.kind == SwEv.Shell).ToArray();
            Assert.That(flights.Count(e => e.clusterAwake), Is.EqualTo(4 * (1 + sim.ClusN)));
            Assert.That(flights.Count(e => !e.clusterAwake), Is.EqualTo(1 + sim.ClusN));
            sim.Events.Clear();
            for (int i = 0; i < 72; i++) sim.Tick(1.0 / 60, 600, 290, true, false);
            var hits = sim.Events.Where(e => e.kind == SwEv.Blast && e.cluster != ClusterPart.None).ToArray();
            int Count(ClusterPart part, bool awake) => hits.Count(e => e.cluster == part && e.clusterAwake == awake);
            Assert.That(Count(ClusterPart.Shell, false), Is.EqualTo(1));
            Assert.That(Count(ClusterPart.Shell, true), Is.EqualTo(4));
            Assert.That(Count(ClusterPart.Shard, false), Is.EqualTo(sim.ClusN));
            Assert.That(Count(ClusterPart.Shard, true), Is.EqualTo(sim.ClusN * 4));
            Assert.That(Count(ClusterPart.Splinter, false), Is.Zero);
            Assert.That(Count(ClusterPart.Splinter, true), Is.EqualTo(sim.ClusN * 8));
        }

        [Test]
        public void ClusterSurfaceBatchesSimultaneousImpactsAndClearsOnExit()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var shader = Resources.Load<Shader>("vfx/ClusterSurface");
            Assert.That(shader, Is.Not.Null);
            if (!shader.isSupported) Assert.Ignore("Cluster shader unavailable on this graphics device");
            var go = new GameObject("Cluster test");
            go.SetActive(false);
            var game = go.AddComponent<SweepGame>();
            try
            {
                var sim = game.sim = New();
                sim.S.lv[Index("w_clus_u")] = 3;
                sim.StartRun();
                object Invoke(string method, params object[] args) =>
                    typeof(SweepGame).GetMethod(method, flags).Invoke(game, args);
                Assert.That(Invoke("UseClusterSurface", true), Is.True);
                var at = game.PxToWorld(500, 260);
                var hit = new SwEvent { kind = SwEv.Blast, k = 1, v = 11, cluster = ClusterPart.Splinter, clusterAwake = true };
                for (int i = 0; i < 32; i++) Invoke("BurstCluster", hit, at);
                Invoke("DrawClusterSalvos");
                var view = go.GetComponentsInChildren<MeshRenderer>(true).Single();
                Assert.That(view.sharedMaterial.shader, Is.EqualTo(shader));
                var mesh = view.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(mesh.vertexCount, Is.EqualTo(32 * 4));
                var vertices = mesh.vertices;
                Assert.That(Vector3.Distance((vertices[0] + vertices[2]) * .5f, at), Is.LessThan(.0001f));
                sim.R.over = true;
                Invoke("DrawClusterSalvos");
                Assert.That(view.enabled, Is.False);
                sim.StartRun();
                Invoke("DrawClusterSalvos");
                Assert.That(view.enabled, Is.False);
            }
            finally
            {
                var mesh = (Mesh)typeof(SweepGame).GetField("clusterMesh", flags).GetValue(game);
                var material = (Material)typeof(SweepGame).GetField("clusterSurface", flags).GetValue(game);
                UnityEngine.Object.DestroyImmediate(go);
                if (material != null) UnityEngine.Object.DestroyImmediate(material);
                if (mesh != null) UnityEngine.Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void ClusterAwakeningDoesNotDuplicateNormalUpgradeFragments()
        {
            var sim=New();sim.StartRun();sim.R.junk.Clear();sim.S.lv[Index("w_clus_u")]=3;
            sim.DebugFireW(6,650,300);int count=sim.R.pend.Count;sim.R.pend.Clear();
            sim.S.lv[Index("w_clus_a")]=1;sim.DebugFireW(6,650,300);
            Assert.That(sim.R.pend.Count,Is.EqualTo(count),"Owning awakening must not change ordinary volleys");
            sim.R.pend.Clear();typeof(SweepSim).GetField("awakening",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(sim,true);
            Call(sim,"ClusShot");Assert.That(sim.R.pend.Count,Is.GreaterThan(count));
        }
        [TestCase(0,false,false)] [TestCase(1,false,true)] [TestCase(1,true,false)] [TestCase(2,true,true)]
        public void DroneGearUnlocksDistinctTargets(int level,bool large,bool attacked)
        {
            var sim=New();sim.S.lv[Index("d_n")]=1;sim.S.lv[Index("d_grade")]=level;sim.StartRun();sim.R.junk.Clear();sim.R.drones.Clear();
            sim.R.drones.Add(new Drone{x=700,y=310,a=0,cd=0});
            var target=new Junk{x=700,y=310,k=large?SweepSim.Big:SweepSim.Sat,att=large?Att.None:Att.Armor,hp=10000,max=10000,fade=1};sim.R.junk.Add(target);
            Call(sim,"Drones",.01);Assert.That(target.hp<10000,Is.EqualTo(attacked));
            target.sig=SweepSim.GateSig;target.hp=10000;sim.R.drones[0].cd=0;Call(sim,"Drones",.01);
            Assert.That(target.hp,Is.EqualTo(10000),"Drone gear must not target gates");
        }
        [Test]
        public void TwinStarsCoverSeparateClustersAndExistingStarsKeepAging()
        {
            var sim=New();sim.S.lv[Index("n_seed")]=1;sim.S.lv[Index("n_twin")]=1;sim.StartRun();sim.R.junk.Clear();
            sim.R.ax=300;sim.R.ay=300;
            foreach(double x in new[]{300d,600d})sim.R.junk.Add(new Junk{x=x,y=300,k=SweepSim.Sat,hp=100,max=100,fade=1});
            sim.R.novaCd=0;Call(sim,"NovaTick",.1);
            Assert.That(sim.R.novas.Count,Is.EqualTo(2));Assert.That(Math.Abs(sim.R.novas[0].x-sim.R.novas[1].x),Is.GreaterThanOrEqualTo(180));
            var old=sim.R.novas[0];double life=old.t;sim.R.novaCd=0;Call(sim,"NovaTick",.1);
            Assert.That(old.t,Is.EqualTo(life-.1).Within(.0001));
        }
        [TestCase(1)] [TestCase(3)]
        public void RailAwakeningAddsARealAlignedReturnAtEveryUpgrade(int upgrade)
        {
            var sim=New();sim.S.lv[Index("w_rail")]=1;sim.S.lv[Index("w_rail_u")]=upgrade;
            sim.StartRun();sim.R.junk.Clear();sim.Events.Clear();
            sim.DebugFireW(7,600,240);
            var normal=sim.Events.Where(e=>e.kind==SwEv.Rail).ToArray();Assert.That(normal.Length,Is.EqualTo(1));
            sim.S.lv[Index("w_rail_a")]=1;sim.Events.Clear();sim.DebugFireW(7,600,240);
            var awake=sim.Events.Where(e=>e.kind==SwEv.Rail).ToArray();Assert.That(awake.Length,Is.EqualTo(2));
            var first=awake[0];var back=awake[1];
            Assert.That(back.x2,Is.EqualTo(first.x).Within(.001));Assert.That(back.y2,Is.EqualTo(first.y).Within(.001));
            double ax=first.x2-first.x,ay=first.y2-first.y,bx=back.x2-back.x,by=back.y2-back.y;
            Assert.That(ax*bx+ay*by,Is.LessThan(0));Assert.That(ax*by-ay*bx,Is.EqualTo(0).Within(.001));
        }
        [TestCase(false)]
        [TestCase(true)]
        public void RailShaderFollowsTheDamageLineAndClearsOnExit(bool awakened)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var shader = Resources.Load<Shader>("vfx/RailSurface");
            Assert.That(shader, Is.Not.Null);
            if (!shader.isSupported) Assert.Ignore("Rail shader unavailable on this graphics device");
            var go = new GameObject("Rail shot test");
            go.SetActive(false);
            var game = go.AddComponent<SweepGame>();
            var sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0,0,1,1), new Vector2(.5f,.5f));
            try
            {
                typeof(SweepGame).GetField("square", flags).SetValue(game, sprite);
                game.sim = New();
                game.sim.S.lv[Index("w_rail")] = 1;
                game.sim.S.lv[Index("w_rail_u")] = 2;
                if (awakened) game.sim.S.lv[Index("w_rail_a")] = 1;
                game.sim.StartRun();
                game.sim.Events.Clear();
                game.sim.DebugFireW(7, 320, 180);
                var rays = game.sim.Events.Where(e => e.kind == SwEv.Rail).ToArray();
                var emit = typeof(SweepGame).GetMethod("RailReadableFx", flags);
                foreach (var ray in rays) emit.Invoke(game, new object[]{ray});
                var draw = typeof(SweepGame).GetMethod("DrawRailShots", flags);
                void Step(float dt) => draw.Invoke(game, new object[]{dt});
                var views = go.GetComponentsInChildren<SpriteRenderer>(true);
                Step(.03f);
                Assert.That(views.Count(v => v.enabled), Is.EqualTo(1));
                Step(.08f);
                Assert.That(views.Count(v => v.enabled), Is.EqualTo(awakened ? 2 : 1));
                var block = new MaterialPropertyBlock();
                float pixel = SweepGame.EffectPixelSize(game.OrthoBase, game.PixH);
                foreach (var v in views)
                {
                    Assert.That(v.sharedMaterial.shader, Is.EqualTo(shader));
                    v.GetPropertyBlock(block);
                    var grid = block.GetVector("_RailGrid");
                    var ray = rays.Single(r => (r.k == 2) == (grid.w > 0));
                    float reach = v.sprite.bounds.size.x * v.transform.localScale.x * .5f - grid.y * pixel;
                    var offset = v.transform.right * reach;
                    Assert.That(Vector3.Distance(v.transform.position - offset, game.PxToWorld(ray.x,ray.y)), Is.LessThan(.01f*pixel));
                    Assert.That(Vector3.Distance(v.transform.position + offset, game.PxToWorld(ray.x2,ray.y2)), Is.LessThan(.01f*pixel));
                }
                game.sim.R.over = true;
                Step(.01f);
                Assert.That(views.All(v => !v.enabled), Is.True);
            }
            finally
            {
                var material = (Material)typeof(SweepGame).GetField("railSurface", flags).GetValue(game);
                UnityEngine.Object.DestroyImmediate(go);
                UnityEngine.Object.DestroyImmediate(sprite);
                if (material != null) UnityEngine.Object.DestroyImmediate(material);
            }
        }
        [TestCase("w_chain_u")] [TestCase("w_laser_u")] [TestCase("w_mine_u")] [TestCase("w_frz_u")]
        [TestCase("w_clus_u")] [TestCase("w_rail_u")] [TestCase("w_orb_u")]
        public void EachUpgradeStageExplainsItsOwnChange(string id)
        {
            var sim=New();int i=Index(id);
            Assert.That(sim.SkillStageDescription(i,1),Is.Not.EqualTo(sim.SkillStageDescription(i,2)));
            Assert.That(sim.SkillStageDescription(i,2),Is.Not.EqualTo(sim.SkillStageDescription(i,3)));
        }
        [Test]
        public void ChainBloomVisualStartsAtTheExplosionThatTriggeredIt() {
            var sim=New();sim.S.lv[Index("b_chain")]=3;sim.StartRun();sim.R.junk.Clear();sim.Events.Clear();
            for(int i=0;i<18;i++)sim.R.junk.Add(new Junk{x=400+i%6*6,y=300+i/6*6,k=SweepSim.Chip,hp=1,max=1,fade=1});
            typeof(SweepSim).GetField("blastW",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(sim,true);
            Call(sim,"DoBlast",400.0,300.0,60.0,true);
            var traces=sim.Events.Where(e=>e.kind==SwEv.ChainBloom).ToArray();Assert.That(traces.Length,Is.GreaterThan(0));
            foreach(var e in traces){Assert.That(e.x2,Is.EqualTo(400));Assert.That(e.y2,Is.EqualTo(300));}
        }
        [Test]
        public void LegacyWeakSkillsCannotRestoreGateWeakPoints() {
            var sim=New();foreach(var id in SweepSim.Nodes.Select(n=>n.id).Where(id=>id.EndsWith("_weak"))) {
                sim.S.lv[Index(id)]=1;Assert.That(SweepSim.Retired(Index(id)),Is.True);Assert.That(sim.Lv(id),Is.Zero);
                Assert.That(SweepSim.PlanetChains.Any(c=>c.ids.Contains(id)),Is.False);
            }
            sim.StartRun();Assert.That(sim.WeakVisible,Is.False);Assert.That(sim.WeakOpen,Is.False);Assert.That(sim.WeakDamageK,Is.EqualTo(1));
            sim.Events.Clear();sim.Tick(.1,500,300,true,true);Assert.That(sim.Events.Any(e=>e.kind==SwEv.WeakHit||e.kind==SwEv.WeakMove),Is.False);
        }
        [TestCase("z7_mark")] [TestCase("c_magnet")] [TestCase("z3_fan")] [TestCase("z4_lens")]
        public void RemovedUtilitySkillsKeepSaveSlotsButHaveNoEffectOrChain(string id) {
            var sim=New();int i=Index(id);sim.S.lv[i]=1;
            Assert.That(SweepSim.Retired(i),Is.True);Assert.That(sim.Lv(id),Is.Zero);
            Assert.That(SweepSim.PlanetChains.Any(c=>c.ids.Contains(id)),Is.False);
        }
        [TestCase(false)] [TestCase(true)]
        public void BeamPierceHitsOnlyTheNearestOtherDebrisWhenOwned(bool owned)
        {
            var sim = New();
            sim.S.lv[Index("g_pierce")] = owned ? 1 : 0;
            sim.StartRun();
            sim.R.junk.Clear();
            var source = new Junk { id = 1, x = 400, y = 300, k = SweepSim.Sat, hp = 100, max = 100 };
            var far = new Junk { id = 2, x = 530, y = 300, k = SweepSim.Sat, hp = 100, max = 100 };
            var near = new Junk { id = 3, x = 440, y = 300, k = SweepSim.Sat, hp = 100, max = 100 };
            sim.R.junk.AddRange(new[] { source, far, near });
            sim.Events.Clear();
            Call(sim, "BeamPierce", source, 100);
            Assert.That(source.hp, Is.EqualTo(100));
            Assert.That(far.hp, Is.EqualTo(100));
            Assert.That(near.hp, Is.EqualTo(owned ? 70 : 100));
            var traces = sim.Events.Where(e => e.kind == SwEv.PierceTrace).ToArray();
            Assert.That(traces.Length, Is.EqualTo(owned ? 1 : 0));
            if (owned)
            {
                Assert.That(traces[0].x, Is.EqualTo(source.x));
                Assert.That(traces[0].x2, Is.EqualTo(near.x));
            }
        }
        [Test]
        public void RetiredVerticalSweepDoesNotEmitRadius() {
            var sim=New();sim.S.lv[Index("z6_vertical")]=1;sim.StartRun();sim.R.verticalUntil=sim.R.t+1;
            sim.Events.Clear();Call(sim,"Strike");Assert.That(sim.Events.Any(e=>e.kind==SwEv.VerticalSweep),Is.False);
        }
        [TestCase("w_rail_b",1)] [TestCase("w_rail_a",2)]
        public void RailReturnSegmentsHaveDistinctVisualMetadata(string skill,int visual) {
            var sim=New();sim.S.lv[Index(skill)]=1;sim.StartRun();sim.R.ax=650;sim.R.ay=300;sim.Events.Clear();Call(sim,"Rail");
            var rays=sim.Events.Where(e=>e.kind==SwEv.Rail).ToArray();
            if(SweepSim.Retired(Index(skill))) {Assert.That(rays.Length,Is.EqualTo(1));return;}
            Assert.That(rays.Length,Is.EqualTo(2));
            Assert.That(rays[0].k,Is.Zero);Assert.That(rays[1].k,Is.EqualTo(visual));
            Assert.That(rays[1].x,Is.Not.EqualTo(rays[0].x));
        }
        [Test]
        public void OrbAwakeningKeepsThreeExpandingAfterblasts() {
            var sim=New();sim.S.lv[Index("w_orb_a")]=1;sim.StartRun();sim.R.pend.Clear();Call(sim,"Orbital");
            var hits=sim.R.pend;Assert.That(hits.Count,Is.EqualTo(4));
            for(int i=1;i<4;i++) {Assert.That(hits[i].dk/hits[0].dk,Is.EqualTo(.35).Within(.0001));Assert.That(hits[i].R/hits[0].R,Is.EqualTo(.6+.3*i).Within(.0001));Assert.That(hits[i].t-hits[0].t,Is.EqualTo(.5*i).Within(.000001));}
        }

        [Test]
        public void RetiredChargeGridDoesNotLeaveCells() {
            var sim=New();sim.S.lv[Index("z6_grid")]=1;sim.StartRun();sim.R.p5Lines.Clear();
            for(int i=0;i<4;i++)Call(sim,"P5OrbMove",new Orb{x=410,y=410},401.0,410.0);
            Assert.That(sim.R.p5Lines,Is.Empty);
        }
        [Test]
        public void ChargeGridMergesSharedEdgesAndDisablesExpiredViews() {
            var go=new GameObject("Charge grid test");go.SetActive(false);Sprite sprite=null;
            System.Collections.Generic.List<SpriteRenderer> views=null;
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
            try {
                var game=go.AddComponent<SweepGame>();game.sim=New();game.sim.StartRun();game.OrthoBase=6;
                sprite=(Sprite)typeof(SweepGame).GetMethod("Square",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,null);
                typeof(SweepGame).GetField("square",flags).SetValue(game,sprite);
                game.sim.R.p5Lines.Clear();
                for(int i=0;i<2;i++)game.sim.R.p5Lines.Add(new P5Line{x=400+i*40,y=400,x2=440+i*40,y2=440,grid=true,until=1});
                var draw=typeof(SweepGame).GetMethod("DrawChargeGrid",flags);draw.Invoke(game,null);
                var edges=(System.Collections.Generic.HashSet<string>)typeof(SweepGame).GetField("chargeGridEdges",flags).GetValue(game);
                Assert.That(edges.Count,Is.EqualTo(7));
                views=(System.Collections.Generic.List<SpriteRenderer>)typeof(SweepGame).GetField("chargeGridViews",flags).GetValue(game);
                foreach(var view in views)Assert.That(view.transform.localScale.y*sprite.bounds.size.y,Is.EqualTo(12f/540).Within(.00001));
                game.sim.R.t=1;draw.Invoke(game,null);Assert.That(views.All(v=>!v.enabled),Is.True);
            } finally {
                if(views!=null)foreach(var view in views)if(view!=null)UnityEngine.Object.DestroyImmediate(view.gameObject);
                UnityEngine.Object.DestroyImmediate(go);if(sprite!=null){UnityEngine.Object.DestroyImmediate(sprite.texture);UnityEngine.Object.DestroyImmediate(sprite);}
            }
        }

        [TestCase(1)] [TestCase(2)]
        public void AdditionalShotMetadataDoesNotLeakToNextAttack(int kind) {
            var sim=New();sim.StartRun();sim.R.junk.Clear();sim.Events.Clear();
            Call(sim,"ExtraPrimary",kind);
            Assert.That(sim.Events.Any(e=>e.kind==SwEv.Strike),Is.False,"Empty follow-up must stay silent");
            sim.R.junk.Add(new Junk{x=sim.R.ax,y=sim.R.ay,k=SweepSim.Chip,hp=100,max=100,fade=1});
            Call(sim,"ExtraPrimary",kind);
            Assert.That(sim.Events.Any(e=>e.kind==SwEv.Strike&&e.shot==kind),Is.True);
            Assert.That(sim.Events.Where(e=>e.kind!=SwEv.Strike).All(e=>e.shot==0),Is.True);
            sim.Events.Clear();Call(sim,"Fire",0);
            Assert.That(sim.Events.Any(e=>e.kind==SwEv.Strike),Is.True);
            Assert.That(sim.Events.All(e=>e.shot==0),Is.True);
        }
        [TestCase("ClusterPixelFx",.5f)] [TestCase("ClusterPixelFx",5f)]
        public void AreaEffectsKeepOneOrTwoPixelStrokesAtEveryRadius(string method,float radius) {
            const BindingFlags f=BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Public;
            var go=new GameObject("Area pixels test");go.SetActive(false);Sprite sprite=null;
            System.Collections.IList list=null;
            try {
                var game=go.AddComponent<SweepGame>();game.OrthoBase=6;
                sprite=(Sprite)typeof(SweepGame).GetMethod("Square",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,null);
                typeof(SweepGame).GetField("square",f).SetValue(game,sprite);
                object flag=method=="FrostPixelFx"?(object)true:0f;
                typeof(SweepGame).GetMethod(method,f).Invoke(game,new object[]{Vector3.zero,radius,flag});
                list=(System.Collections.IList)typeof(SweepGame).GetField("fx",f).GetValue(game);
                Assert.That(list.Count,Is.GreaterThan(0).And.LessThan(180));
                foreach(var stroke in list){float width=(float)stroke.GetType().GetField("size").GetValue(stroke)/(12f/540);Assert.That(width,Is.EqualTo(1).Within(.001).Or.EqualTo(2).Within(.001));}
            } finally {
                if(list!=null)foreach(var stroke in list){var sr=(SpriteRenderer)stroke.GetType().GetField("sr").GetValue(stroke);if(sr!=null)UnityEngine.Object.DestroyImmediate(sr.gameObject);}
                UnityEngine.Object.DestroyImmediate(go);if(sprite!=null){UnityEngine.Object.DestroyImmediate(sprite.texture);UnityEngine.Object.DestroyImmediate(sprite);}
            }
        }

        [TestCase("vfx_frost_hit",288,288,96,8)]
        [TestCase("vfx_w_frz_hit",192,128,64,6)]
        public void OriginalFrostSheetsKeepNativePixelFrames(string name,int width,int height,int cell,int count) {
            var tex=Resources.Load<Texture2D>("vfx/"+name);Assert.That(tex,Is.Not.Null);
            Assert.That(tex.width,Is.EqualTo(width));Assert.That(tex.height,Is.EqualTo(height));Assert.That(tex.filterMode,Is.EqualTo(FilterMode.Point));Assert.That(tex.mipmapCount,Is.EqualTo(1));
            var sheet=typeof(SweepGame).GetMethod("Sheet",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{name,14f,false});
            var frames=(Sprite[])sheet.GetType().GetField("f").GetValue(sheet);Assert.That(frames.Length,Is.EqualTo(count));
            foreach(var frame in frames){Assert.That(frame.rect.width,Is.EqualTo(cell));Assert.That(frame.rect.height,Is.EqualTo(cell));}
        }

        [TestCase(false,1,0)] [TestCase(false,3,0)] [TestCase(false,3,8)]
        [TestCase(true,1,0)] [TestCase(true,3,0)] [TestCase(true,3,8)]
        public void FrostEventRadiusMatchesCollisionBoundary(bool awakened,int upgrade,int range) {
            var sim=New();sim.S.lv[Index("w_frz")]=1;sim.S.lv[Index("w_frz_u")]=upgrade;sim.S.lv[Index("c_rad")]=range;
            if(awakened)sim.S.lv[Index("w_frz_a")]=1;
            sim.StartRun();sim.R.junk.Clear();sim.Events.Clear();sim.R.ax=480;sim.R.ay=310;
            double radius=sim.FrostR*(awakened?2.5:1);
            var inside=new Junk{k=SweepSim.Sat,x=480,y=310,hp=10000,max=10000,fade=1};
            var outside=new Junk{k=SweepSim.Sat,x=480,y=310,hp=10000,max=10000,fade=1};
            double jr=(double)Call(sim,"JR",inside);inside.x+=radius+jr-.01;outside.x+=radius+jr+.01;
            sim.R.junk.Add(inside);sim.R.junk.Add(outside);
            Call(sim,awakened?"Awaken":"FrostShot");
            var ev=sim.Events.Single(e=>e.kind==SwEv.Laser&&(e.k&96)==96);
            Assert.That(ev.v,Is.EqualTo(radius).Within(.0001));
            Assert.That(inside.frz,Is.GreaterThan(0));Assert.That(outside.frz,Is.EqualTo(0));
            if(awakened)Assert.That(sim.Events.Single(e=>e.kind==SwEv.Awake&&e.k==105).v,Is.EqualTo(ev.v));
        }
        [TestCase(false,.85f)] [TestCase(false,1.15f)] [TestCase(true,.85f)] [TestCase(true,1.15f)]
        public void FrostArtworkExtentEqualsAttackRadiusAndAwakeDoesNotDoubleDraw(bool awakened,float depth) {
            const BindingFlags f=BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Public;
            var go=new GameObject("Frost radius test");go.SetActive(false);
            try {
                var game=go.AddComponent<SweepGame>();game.sim=New();game.sim.StartRun();game.SetPerspective(true);
                float y=(float)(SweepSim.EY+(depth<1?-1:1)*game.sim.Bo*SweepSim.Tilt);
                var at=game.PxToWorld(480,y);const float radius=7.5f;
                if(awakened)typeof(SweepGame).GetMethod("FrostAwakeFx",f).Invoke(game,new object[]{at,radius,.85f});
                else typeof(SweepGame).GetMethod("FrostUpgradeFx",f).Invoke(game,new object[]{at,radius});
                var list=(System.Collections.IList)typeof(SweepGame).GetField("vfxLive",f).GetValue(game);
                Assert.That(list.Count,Is.EqualTo(1));var run=list[0];var rt=run.GetType();var sheet=rt.GetField("s").GetValue(run);
                var sr=(SpriteRenderer)rt.GetField("sr").GetValue(run);float pixels=(float)sheet.GetType().GetField("radiusPx").GetValue(sheet);
                Assert.That(sr.transform.localScale.x*pixels/100f,Is.EqualTo(radius).Within(.001));
                Assert.That(sr.transform.position,Is.EqualTo(at));
                if(awakened){typeof(SweepGame).GetMethod("FrostUpgradeFx",f).Invoke(game,new object[]{at,radius});Assert.That(list.Count,Is.EqualTo(1));}
                var shader = Resources.Load<Shader>("vfx/FrostSurface");
                Assert.That(shader, Is.Not.Null);
                if (shader.isSupported)
                {
                    Assert.That(sr.sharedMaterial.shader, Is.EqualTo(shader));
                    var block = new MaterialPropertyBlock();
                    sr.GetPropertyBlock(block);
                    var phase = block.GetVector("_FrostPhase");
                    Assert.That(phase.z, Is.EqualTo(awakened ? 1f : 0f));
                    Assert.That(phase.y * SweepGame.EffectPixelSize(game.OrthoBase, game.PixH), Is.EqualTo(radius).Within(.001));
                    game.sim.R.over = true;
                    typeof(SweepGame).GetMethod("UpdateVfx", f).Invoke(game, new object[]{.01f});
                    Assert.That(list.Count, Is.Zero);
                    Assert.That(sr.enabled, Is.False);
                    Assert.That(sr.sharedMaterial.shader, Is.Not.EqualTo(shader));
                    sr.GetPropertyBlock(block);
                    Assert.That(block.GetVector("_FrostPhase"), Is.EqualTo(Vector4.zero));
                }
            } finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        [Test]
        public void AimTrailDamagesItsSegmentWithoutEmittingDroneGrabEvents()
        {
            var sim=New();sim.S.lv[Index("z0_trail")]=1;sim.StartRun();sim.R.junk.Clear();sim.Events.Clear();
            var near=new Junk{k=SweepSim.Chip,x=425,y=240,hp=100,max=100,fade=1};
            var far=new Junk{k=SweepSim.Chip,x=425,y=260,hp=100,max=100,fade=1};
            sim.R.junk.Add(near);sim.R.junk.Add(far);sim.R.t=1;
            sim.R.oldAx=400;sim.R.oldAy=240;sim.R.ax=450;sim.R.ay=240;
            Call(sim,"AimTrail",.01d);
            Assert.That(near.hp,Is.LessThan(100));Assert.That(far.hp,Is.EqualTo(100));
            Assert.That(sim.Events.Any(e=>e.kind==SwEv.Beam),Is.False);
            Assert.That(sim.Events.Count(e=>e.kind==SwEv.TrailHit),Is.EqualTo(1));
            Assert.That(sim.Events.Single(e=>e.kind==SwEv.TrailHit).x,Is.EqualTo(425));
            Assert.That(sim.R.trailT,Is.EqualTo(.29).Within(.001));
            sim.R.oldAx=450;sim.Events.Clear();Call(sim,"AimTrail",.3d);int hp=near.hp;
            sim.R.t=2;Call(sim,"AimTrail",.05d);Assert.That(near.hp,Is.EqualTo(hp));Assert.That(sim.R.trailT,Is.LessThanOrEqualTo(0));
        }

        [TestCase(false)] [TestCase(true)]
        public void BeamEchoRepeatsOnceAtTheOriginalHitAfterDelay(bool owned)
        {
            var sim = New();
            sim.S.lv[Index("g_echo")] = owned ? 1 : 0;
            sim.StartRun();
            sim.ManualFire = true;
            sim.R.junk.Clear();
            var target = new Junk { id = 1, x = 420, y = 240, k = SweepSim.Sat, hp = 100, max = 100, free = true, fade = 1 };
            sim.R.junk.Add(target);
            sim.Events.Clear();
            Call(sim, "ScheduleBeamEcho", 420d, 240d, 20d, 100d);
            Assert.That(sim.Events.Count(e => e.kind == SwEv.BeamEcho && e.k == 1), Is.EqualTo(owned ? 1 : 0));
            Assert.That(sim.R.pend.Count(p => p.beamEcho), Is.EqualTo(owned ? 1 : 0));
            if (owned) Assert.That(sim.R.pend.Single(p => p.beamEcho).t, Is.EqualTo(.2).Within(1e-9));
            for (int i = 0; i < 3; i++) sim.Tick(.05, 820, 500, false, false);
            Assert.That(target.hp, Is.EqualTo(100));
            for (int i = 0; i < 4; i++) sim.Tick(.05, 820, 500, false, false);
            Assert.That(target.hp, Is.EqualTo(owned ? 70 : 100));
            Assert.That(sim.R.pend.Any(p => p.beamEcho), Is.False);
            Assert.That(sim.Events.Count(e => e.kind == SwEv.BeamEcho && e.k == 0 && e.x == 420 && e.y == 240), Is.EqualTo(owned ? 1 : 0));
        }
        [Test]
        public void ParticleReuseClearsDelayAndMotionWithoutReorderingOtherEffects()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var go = new GameObject("Particle pool test");
            go.SetActive(false);
            Sprite sprite = null;
            try
            {
                var game = go.AddComponent<SweepGame>();
                game.sim = New();
                game.sim.StartRun();
                sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f));
                var add = typeof(SweepGame).GetMethod("Add", flags);
                var update = typeof(SweepGame).GetMethod("UpdateFx", flags);
                var active = (System.Collections.IList)typeof(SweepGame).GetField("fx", flags).GetValue(game);
                object Spawn(float life) => add.Invoke(game, new object[] { sprite, Vector3.one, .1f, Color.white, 0, life, 0f });
                void Step(float dt) => update.Invoke(game, new object[] { dt });

                var first = Spawn(2f);
                var shortLived = Spawn(.05f);
                var last = Spawn(2f);
                var type = shortLived.GetType();
                var sr = (SpriteRenderer)type.GetField("sr", flags).GetValue(shortLived);
                type.GetField("age", flags).SetValue(shortLived, -.1f);
                foreach (string name in new[] { "a", "b", "v" })
                    type.GetField(name, flags).SetValue(shortLived, Vector3.right);
                Step(.04f);
                Assert.That(sr.enabled, Is.False);
                Step(.08f);
                Assert.That(sr.enabled, Is.True);
                Step(.05f);
                Assert.That(sr.enabled, Is.False);
                Assert.That(active.Count, Is.EqualTo(2));
                Assert.That(active[0], Is.SameAs(first));
                Assert.That(active[1], Is.SameAs(last));

                var recycled = Spawn(.5f);
                Assert.That(recycled, Is.SameAs(shortLived));
                Assert.That(sr.transform.position, Is.EqualTo(Vector3.one));
                Assert.That(sr.enabled, Is.True);
                Assert.That(type.GetField("age", flags).GetValue(recycled), Is.EqualTo(0f));
                foreach (string name in new[] { "a", "b", "v" })
                    Assert.That(type.GetField(name, flags).GetValue(recycled), Is.EqualTo(Vector3.zero), name);
                Step(3f);
                Assert.That(active.Count, Is.Zero);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
                if (sprite != null) UnityEngine.Object.DestroyImmediate(sprite);
            }
        }

        [TestCase(450)] [TestCase(540)] [TestCase(720)]
        public void EffectStrokesKeepFixedWorldGridAcrossDisplaySizes(int height)
        {
            const BindingFlags f=BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Public;
            var go=new GameObject("Pixel effects test");go.SetActive(false);Sprite sprite=null;
            try {
                var game=go.AddComponent<SweepGame>();game.OrthoBase=6;
                var viewport=SweepGame.PixelViewport(height*16/9,height);
                sprite=(Sprite)typeof(SweepGame).GetMethod("Square",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,null);
                typeof(SweepGame).GetField("square",f).SetValue(game,sprite);
                typeof(SweepGame).GetMethod("PixelStroke",f).Invoke(game,new object[]{new Vector3(.123f,.456f),new Vector3(1.123f,.456f),Color.white,.2f,2,118});
                var list=(System.Collections.IList)typeof(SweepGame).GetField("fx",f).GetValue(game);var stroke=list[0];
                float width=(float)stroke.GetType().GetField("size").GetValue(stroke);
                Assert.That(width,Is.EqualTo(24f/540).Within(.00001));
                Assert.That(width*viewport.height/12,Is.EqualTo(2f*height/540).Within(.00001));
                Assert.That(sprite.texture.filterMode,Is.EqualTo(FilterMode.Point));
            } finally {UnityEngine.Object.DestroyImmediate(go);if(sprite!=null){UnityEngine.Object.DestroyImmediate(sprite.texture);UnityEngine.Object.DestroyImmediate(sprite);}}
        }

        [Test]
        public void TeslaUnlocksAtSaturnAndRefundsOnlyItsOwnFiveStages()
        {
            var s=New();
            s.S.cash=10_000_000_000;
            for(int z=0;z<=4;z++) s.S.planets |= 1<<SweepSim.OrbitOrder[z];
            int orb=Index("w_chain"), up=Index("w_chain_u"), storm=Index("w_chain_a");
            int route=SweepSim.SkillRoute(orb);
            Assert.That(route, Is.GreaterThanOrEqualTo(0));
            Assert.That(s.ResearchVisible(route),Is.False);
            Assert.That(s.BuyTile(orb),Is.False);
            Assert.That(s.BuyTile(Index("auto_pilot")),Is.True);
            s.S.planets |= 1<<SweepSim.OrbitOrder[5];
            Assert.That(s.ResearchVisible(route),Is.True);
            Assert.That(SweepSim.Retired(Index("w_chain_b")),Is.True);
            var steps=s.RouteSteps(route);
            CollectionAssert.AreEqual(new[]{orb,up,up,up,storm},steps.Select(q=>q.stat));
            double initial=s.S.cash;
            double[] prices={4_400_000,18_000_000,360_000_000,1_800_000_000,4_100_000_000};
            for(int i=0;i<steps.Count;i++)
            {
                if(i<4) Assert.That(s.BuyTile(storm),Is.False);
                Assert.That(s.TileCost(steps[i].stat),Is.EqualTo(prices[i]));
                Assert.That(s.BuyTile(steps[i].stat),Is.True);
                Assert.That(s.AwkOwned,Is.EqualTo(i==4));
            }
            s=new SweepSim(JsonUtility.FromJson<SweepState>(JsonUtility.ToJson(s.S)),s.M,3);
            Assert.That(s.AwkOwned,Is.True);
            Assert.That(s.RouteRefund(route),Is.EqualTo(prices.Sum()));
            Assert.That(s.ResetSkillRoute(route),Is.True);
            Assert.That(s.S.cash,Is.EqualTo(initial));
            Assert.That(s.AutoUnlocked,Is.True);
            Assert.That(s.AwkOwned || s.WeaponOwned(2) || s.ResetSkillRoute(route),Is.False);
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void TeslaKeepsPowerToImpactAndOnlyStageThreeEchoes(int level)
        {
            var s=New();s.S.lv[Index("w_chain")]=1;s.S.lv[Index("w_chain_u")]=level;
            s.StartRun();var r=s.R;r.junk.Clear();
            var target=new Junk{x=s.ShipX,y=s.ShipY,k=SweepSim.Sat,hp=10000,max=10000,fade=1};
            r.junk.Add(target);
            s.DebugFireW(2,target.x,target.y);
            var orb=r.orbs.Single();
            Assert.That(orb.mul,Is.EqualTo(SweepSim.UpgradeDamageScale(level)));
            Assert.That(s.ZapN,Is.EqualTo(2+level));
            Assert.That(s.TeslaHoverDuration,Is.EqualTo(.5+.15*level).Within(.0001));
            Assert.That(s.ProcChance(2),Is.EqualTo(.18*SweepSim.UpgradeProcScale(level)).Within(.0001));
            for(int i=0;i<80;i++)Call(s,"OrbTick",1.0/60);
            Assert.That(target.hp,Is.LessThan(target.max));
            Assert.That(r.orbs,Is.Empty);
            Assert.That(r.pend.Count(p=>p.wid==SweepSim.TeslaCat),Is.EqualTo(level==3?1:0));
        }

        [Test]
        public void StormCannotRechargeItselfOrSuppressOtherAwakenings()
        {
            var s=New();s.S.lv[Index("w_chain")]=1;s.S.lv[Index("w_chain_u")]=3;s.S.lv[Index("w_chain_a")]=1;
            s.StartRun();var r=s.R;r.ax=s.ShipX;r.ay=s.ShipY;r.junk.Clear();
            r.junk.Add(new Junk{x=r.ax,y=r.ay,k=SweepSim.Sat,hp=10000,max=10000,fade=1});
            r.awkG=1;Call(s,"MainShotAfter");
            Assert.That(r.orbs.Count,Is.EqualTo(3));
            Assert.That(r.orbs.All(o=>o.tesla==TeslaCast.Awakened&&o.mul==4),Is.True);
            Call(s,"OrbTick",.15);
            Assert.That(s.Events.Any(v=>v.kind==SwEv.Bolt),Is.True);
            Assert.That(r.awkG,Is.Zero);
            r.awkG=1;Call(s,"MainShotAfter");
            Assert.That(r.awkG,Is.EqualTo(1));
            Assert.That(s.AwakeningWait,Is.EqualTo(SweepSim.StormInterval));
            s.S.lv[Index("w_frz_a")]=1;s.Events.Clear();
            Assert.That(s.AwakeningWait,Is.Zero);
            Call(s,"MainShotAfter");
            Assert.That(s.Events.Any(v=>v.kind==SwEv.Awake&&v.k==105),Is.True);
            Assert.That(r.orbs.Count,Is.EqualTo(3));
            r.t=SweepSim.StormInterval;r.awkG=1;Call(s,"MainShotAfter");
            Assert.That(r.orbs.Count,Is.EqualTo(6));
        }

        [TestCase("w_chain_a", 102)] [TestCase("w_frz_a", 105)] [TestCase("w_clus_a", 106)]
        public void SupportAwakeningWorksWithoutRetiredEquipmentSlots(string skill, int effect)
        {
            var sim = New(); sim.S.lv[Index(skill)] = 1;
            sim.S.weapon = 0; sim.S.weapon2 = 0; sim.StartRun();
            if(SweepSim.Retired(Index(skill))) {Assert.That(sim.AwkOwned,Is.False);return;}
            Assert.That(sim.AwkOwned, Is.True);
            sim.R.awkG = 0; Call(sim, "MainHitMod", new Junk { sig = SweepSim.GateSig });
            Assert.That(sim.AwkGauge, Is.GreaterThan(0));
            sim.R.awkG = 1; sim.Events.Clear(); Call(sim, "MainShotAfter");
            Assert.That(sim.Events.Any(e => e.kind == SwEv.Awake && e.k == effect), Is.True);
            Assert.That(sim.AwkGauge, Is.LessThan(1));
        }
        [Test]
        public void CombinedAwakeningsKeepFrostAtTheOriginalAim()
        {
            var sim = New(); sim.StartRun(); sim.R.ax = 421; sim.R.ay = 237;
            sim.S.lv[Index("w_chain_a")] = sim.S.lv[Index("w_frz_a")] = sim.S.lv[Index("w_clus_a")] = 1;
            sim.Events.Clear(); Call(sim, "Awaken");
            var frost = sim.Events.Single(e => e.kind == SwEv.Laser && (e.k & 32) != 0);
            var effect = sim.Events.Single(e => e.kind == SwEv.Awake && e.k == 105);
            Assert.That(frost.x2, Is.EqualTo(effect.x).And.EqualTo(421));
            Assert.That(frost.y2, Is.EqualTo(effect.y).And.EqualTo(237));
            Assert.That(sim.R.ax, Is.EqualTo(421)); Assert.That(sim.R.ay, Is.EqualTo(237));
        }
        static readonly int[] SideWeapons = { 1, 2, 4, 5, 6, 7, 8 };
        [TestCase(1,"laser",26)]
        [TestCase(2,"chain",13)]
        [TestCase(4,"mine",30)]
        [TestCase(5,"frz",7)]
        [TestCase(6,"clus",12)]
        [TestCase(7,"rail",13)]
        [TestCase(8,"orb",20)]
        public void BarrelLengthMatchesTurretArt(int weapon,string art,int padding)
        {
            var sprite=Resources.Load<Sprite>("ship/tur2/"+art+"_0");
            Assert.That(sprite,Is.Not.Null);
            double length=(sprite.rect.height-sprite.pivot.y-padding)*SweepSim.SideSpriteWidth/sprite.rect.width;
            Assert.That(SweepSim.SideReach(weapon),Is.EqualTo(length).Within(.02));
        }
        static SweepSim LoadedRack()
        {
            var sim = New();
            foreach (var w in SideWeapons) sim.S.lv[Index(SweepSim.WeaponNode[w])] = 1;
            sim.StartRun();
            sim.R.junk.Clear();
            sim.Events.Clear();
            return sim;
        }
        static void CheckSideShot(SweepSim s, SwEvent shot)
        {
            int w = shot.k;
            var pos = s.SideOrigin(w, shot.x2, shot.y2);
            Assert.That(shot.x, Is.EqualTo(pos.x).Within(.0001));
            Assert.That(shot.y, Is.EqualTo(pos.y).Within(.0001));
            s.SidePivot(w, out double x, out double y);
            Assert.That(Math.Abs(x - s.ShipX), Is.GreaterThan(12));
            Assert.That((shot.x-x)*(shot.x2-x)+(shot.y-y)*(shot.y2-y), Is.GreaterThan(0));
        }
        [TestCase(false)]
        [TestCase(true)]
        public void EveryWeaponUsesItsRackForDamageAndLaunch(bool zoom)
        {
            var s = LoadedRack();
            if (zoom) s.SetBossCameraView(4, 510, 330);
            else s.SetRackView(6.1, 480, 340);
            const double x = 517, y = 214;
            foreach (int w in SideWeapons)
            {
                s.Events.Clear();
                s.DebugFireW(w, x, y);
                var release = s.Events.Single(e=>e.kind==SwEv.SideShot);
                Assert.That(release.k, Is.EqualTo(w));
                CheckSideShot(s, release);
                if (w == 2 || w == 4)
                {
                    Assert.That(w == 2 ? s.R.orbs.Single().x : s.R.mines.Single().launchX, Is.EqualTo(release.x));
                    Assert.That(w == 2 ? s.R.orbs.Single().y : s.R.mines.Single().launchY, Is.EqualTo(release.y));
                }
                else if (w == 8) Assert.That(release.y2, Is.LessThan(y));
                else
                {
                    var kind = w == 7 ? SwEv.Rail : w == 6 ? SwEv.Shell : SwEv.Laser;
                    var trail = s.Events.First(e=>e.kind==kind);
                    Assert.That(trail.x, Is.EqualTo(release.x));
                    Assert.That(trail.y, Is.EqualTo(release.y));
                }
            }
        }
        [Test]
        public void RackClosesGapsAndKeepsEachBarrelLengthWhenZoomed()
        {
            var s=New();
            s.S.lv[Index("w_rail")]=1;
            s.StartRun();
            s.SetBossCameraView(5.1, 512, 311);
            Assert.That(s.RackX(7), Is.EqualTo(570));
            s.S.lv[Index("w_frz")]=1;
            Assert.That(s.RackX(7), Is.EqualTo(710));
            s.SidePivot(7, out var x, out var y);
            var tip=s.SideOrigin(7,x,y-170);
            Assert.That(tip.x,Is.EqualTo(x).Within(.001));
            Assert.That(y-tip.y,Is.EqualTo(SweepSim.SideReach(7)*s.MountK).Within(.001));
        }

        [Test]
        public void VolleyTriggersEveryOwnedTurretAndKeepsWorldSpaceEndpoints()
        {
            var s=LoadedRack();
            s.S.lv[Index("v_volley")]=1;
            s.S.lv[Index("w_rail_a")]=1;
            s.R.junk.Add(new Junk { x=570, y=205, k=SweepSim.Sat, hp=50000, max=50000, fade=1 });
            s.R.volley=1;
            Assert.That(s.FireVolley(),Is.True);
            Call(s,"VolleyTick",.01);
            var shots=s.Events.Where(e=>e.kind==SwEv.SideShot).ToDictionary(e=>e.k);
            CollectionAssert.AreEquivalent(SideWeapons,shots.Keys);
            foreach(var e in shots.Values) CheckSideShot(s,e);
            var back=s.Events.Single(e=>e.kind==SwEv.Rail && e.k==2);
            Assert.That(back.x2,Is.EqualTo(shots[7].x).Within(.001));
            Assert.That(back.y2,Is.EqualTo(shots[7].y).Within(.001));
            foreach(var shard in s.Events.Where(e=>e.kind==SwEv.Shell && e.k==1))
            {
                Assert.That(shard.x,Is.EqualTo(shots[6].x2));
                Assert.That(shard.y,Is.EqualTo(shots[6].y2));
            }
        }

        [Test]
        public void AwakeningFansLeaveTheirOwnBarrelsOnce()
        {
            var s = LoadedRack();
            foreach (string name in new[]{"w_chain_a","w_frz_a","w_clus_a"}) s.S.lv[Index(name)] = 1;
            s.R.ax = 450; s.R.ay = 205;
            Call(s,"Awaken");
            var starts = s.Events.Where(e=>e.kind==SwEv.SideShot).ToDictionary(e=>e.k);
            CollectionAssert.AreEquivalent(new[]{2,5,6},starts.Keys);
            foreach(var p in starts.Values) CheckSideShot(s,p);
            Assert.That(s.R.orbs.Count,Is.EqualTo(3));
            Assert.That(s.R.orbs.All(o=>o.x==starts[2].x && o.y==starts[2].y));
            var shells = s.Events.Where(e=>e.kind==SwEv.Shell && e.k==0).ToArray();
            Assert.That(shells.Length,Is.EqualTo(4));
            Assert.That(shells.All(e=>e.x==starts[6].x && e.y==starts[6].y));
            Assert.That(s.Events.Any(e=>e.kind==SwEv.Laser && e.x==starts[5].x && e.y==starts[5].y));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OrbitalShaderMatchesHitsOnceAndClearsOnExit(bool awakened)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var shader = Resources.Load<Shader>("vfx/OrbitalSurface");
            Assert.That(shader, Is.Not.Null);
            if (!shader.isSupported) Assert.Ignore("Orbital shader unavailable on this graphics device");
            var go = new GameObject("Orbital impact test");
            go.SetActive(false);
            var game = go.AddComponent<SweepGame>();
            var sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0,0,1,1), new Vector2(.5f,.5f));
            try
            {
                typeof(SweepGame).GetField("square", flags).SetValue(game, sprite);
                var sim = game.sim = New();
                sim.S.lv[Index("w_orb")] = 1;
                sim.S.lv[Index("w_orb_u")] = 2;
                if (awakened) sim.S.lv[Index("w_orb_a")] = 1;
                sim.StartRun();
                sim.Events.Clear();
                sim.DebugFireW(8, 602, 251);
                var rounds = sim.Events.Where(e => e.kind == SwEv.Orb).ToArray();
                Assert.That(rounds.Length, Is.EqualTo(2));
                object Invoke(string method, params object[] args) =>
                    typeof(SweepGame).GetMethod(method, flags).Invoke(game, args);
                foreach (var round in rounds) Invoke("OrbFx", round, game.PxToWorld(round.x, round.y));
                var first = rounds[0];
                var at = game.PxToWorld(first.x, first.y);
                float radius = (float)first.v / SweepGame.PxPerUnit;
                float pixel = SweepGame.EffectPixelSize(game.OrthoBase, game.PixH);
                var block = new MaterialPropertyBlock();
                void CheckImpact(int pass, float size)
                {
                    Invoke("DrawSkyShots", .02f);
                    var view = go.GetComponentsInChildren<SpriteRenderer>(true).Single(v => {
                        if (!v.enabled || v.sharedMaterial.shader != shader) return false;
                        v.GetPropertyBlock(block);
                        return block.GetVector("_OrbitalGrid").z == pass;
                    });
                    view.GetPropertyBlock(block);
                    Assert.That(view.transform.position, Is.EqualTo(at));
                    Assert.That(block.GetVector("_OrbitalPhase").y * pixel, Is.EqualTo(size).Within(.001f));
                }
                // Crossing the predicted timestamp alone must never produce a duplicate flash.
                sim.R.t += first.x2 + .01;
                Invoke("DrawSkyShots", .02f);
                Assert.That(Invoke("ResolveOrbitalShot", at, radius), Is.True);
                Assert.That(Invoke("ResolveOrbitalShot", at, radius), Is.False);
                CheckImpact(2, radius);
                if (awakened)
                {
                    var last = sim.R.pend.Last(b => b.orbAfter);
                    sim.R.t += last.t - first.x2;
                    Invoke("OrbAfterFx", new SwEvent { kind = SwEv.OrbAfter, v = last.R }, at);
                    CheckImpact(3, radius * 1.5f);
                }
                sim.R.over = true;
                Invoke("DrawSkyShots", .02f);
                Assert.That(go.GetComponentsInChildren<SpriteRenderer>(true).All(v => !v.enabled), Is.True);
            }
            finally
            {
                var material = (Material)typeof(SweepGame).GetField("orbitalSurface", flags).GetValue(game);
                UnityEngine.Object.DestroyImmediate(go);
                UnityEngine.Object.DestroyImmediate(sprite);
                if (material != null) UnityEngine.Object.DestroyImmediate(material);
            }
        }

        [Test]
        public void DenseOrbitalSalvosRetainAllScheduledImpacts()
        {
            var go = new GameObject("Orbital salvo test"); go.SetActive(false);
            try {
                var game = go.AddComponent<SweepGame>(); game.sim = New(); game.sim.StartRun();
                var flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var orb = typeof(SweepGame).GetMethod("OrbFx", flags);
                for (int i = 0; i < 30; i++) orb.Invoke(game, new object[] { new SwEvent { v = 40, x2 = .4 }, new Vector3(i, 0, 0) });
                var shots = (System.Collections.IList)typeof(SweepGame).GetField("skyShots", flags).GetValue(game);
                Assert.That(shots.Count, Is.EqualTo(30));
                Assert.That((Vector3)shots[0].GetType().GetField("at").GetValue(shots[0]), Is.EqualTo(Vector3.zero));
            } finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        [Test]
        public void ClickingCannotBypassFireCooldown()
        {
            var sim = New(); sim.StartRun(); sim.R.t = 10; sim.R.next = .4;
            for (int i = 0; i < 10; i++) sim.PressFire();
            Assert.That(sim.R.next, Is.EqualTo(.4));
        }
        [Test]
        public void FuelUpgradesDoNotApplyRetroactivePlanetBonuses()
        {
            var sim = New(); double previous = 0;
            for (int zone = 0; zone < 12; zone++)
            {
                sim.S.planets |= 1 << SweepSim.OrbitOrder[zone]; sim.S.lv[Index("c_fuel")] = 0;
                double plain = sim.FuelMax;
                if (zone > 0) Assert.That(plain - previous, Is.EqualTo(5).Within(.001));
                previous = plain; sim.S.lv[Index("c_fuel")] = 1;
                Assert.That(sim.FuelMax - plain, Is.EqualTo(2).Within(.001));
            }
        }
        [Test]
        public void SupplyPodsShareTheRunRecoveryCap()
        {
            var sim = New(); sim.S.lv[Index("c_find")] = 3; sim.StartRun();
            sim.R.fuel = 1; sim.R.fuelGot = sim.R.max * .25;
            foreach (var pod in sim.R.pods)
            {
                sim.R.t = pod.t; Call(sim, "Supply", 0.0);
                sim.R.ax = pod.x; sim.R.ay = pod.y; Call(sim, "Supply", 0.0);
            }
            Assert.That(sim.R.fuel, Is.EqualTo(1));
        }
        [Test]
        public void NewReadoutsMatchCombatAndNeverUseCurrentOwnedLevelForPreview()
        {
            var sim=New();
            Assert.That(sim.SkillReadout("d_n",3),Does.Contain("10"));
            Assert.That(sim.SkillReadout("w_laser",1),Does.Contain("21.6%"));
            Assert.That(sim.SkillReadout("w_laser",0),Does.Contain("0%"));
            Assert.That(sim.SkillReadout("n_rate",2),Does.Contain("5"));
            sim.S.lv[Index("d_n")]=3;Assert.That(sim.DroneCount,Is.EqualTo(10));
            sim.S.lv[Index("d_spd")]=2;Assert.That(sim.SkillReadout("d_spd",2),Does.Contain(sim.DroneCd.ToString("0.##")));
            sim.S.lv[Index("n_rate")]=2;Assert.That(sim.NovaCd,Is.EqualTo(5));
            sim.S.lv[Index("d_fix")]=3;double fuel=sim.FuelMax;sim.S.lv[Index("d_fix")]=0;Assert.That(sim.FuelMax,Is.EqualTo(fuel));
        }
        [TestCase("w_chain_u")] [TestCase("w_frz_u")] [TestCase("w_clus_u")]
        public void SupportUpgradeHasThreeIndependentPurchases(string id)
        {
            int index = Index(id);
            Assert.That(SweepSim.Tiles(index), Is.EqualTo(3));
            for (int stage = 1; stage <= 3; stage++) Assert.That(SweepSim.TileLv(index, stage), Is.EqualTo(stage));
        }
    }
}

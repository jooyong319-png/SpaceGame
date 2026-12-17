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
        [TestCase("w_laser_u")] [TestCase("w_mine_u")] [TestCase("w_frz_u")]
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
        [TestCase(SwEv.Rail, 0, 0, false)]
        [TestCase(SwEv.Rail, 0, 100, false)]
        [TestCase(SwEv.Vac, 0, 0, false)]
        [TestCase(SwEv.Laser, 16, 0, false)]
        [TestCase(SwEv.Laser, 64, 0, true)]
        [TestCase(SwEv.Shell, 1, 0, false)]
        [TestCase(SwEv.Bolt, 0, 100, false)]
        public void WorldSpaceEffectsAreNotMovedToTheMuzzle(SwEv kind, int flags, int offset, bool expected)
        {
            Assert.That(SweepGame.UsesMuzzleOrigin(new SwEvent { kind = kind, k = flags, x = 480 + offset, y = 520 }, 480, 520), Is.EqualTo(expected));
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
            Assert.That(sim.SkillReadout("n_rate",2),Does.Contain("6"));
            sim.S.lv[Index("d_n")]=3;Assert.That(sim.DroneCount,Is.EqualTo(10));
            sim.S.lv[Index("d_spd")]=2;Assert.That(sim.SkillReadout("d_spd",2),Does.Contain(sim.DroneCd.ToString("0.##")));
            sim.S.lv[Index("n_rate")]=2;Assert.That(sim.NovaCd,Is.EqualTo(6));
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

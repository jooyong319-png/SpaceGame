#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SalvageRun.Orbit;
using SalvageRun.Orbit.Sim;

namespace SalvageRun.EditorTools
{
    [InitializeOnLoad]
    public static class SalvageUiAudit
    {
        const string Active="salvage.ui.audit";
        static int step;
        static double next;
        static string Output => Path.GetFullPath(Path.Combine(Application.dataPath,"../../Builds/ui-simple-v7"));
        static SalvageUiAudit() { if(SessionState.GetBool(Active,false)) EditorApplication.update += Tick; }
        public static void Run()
        {
            if(!SweepGame.IsUiAudit) throw new Exception("Set SALVAGE_UI_QA=1 for isolated, non-saving UI audit");
            Directory.CreateDirectory(Output); SessionState.SetBool(Active,true);
            step=0; next=0; EditorApplication.update-=Tick; EditorApplication.update+=Tick;
            EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            AspectTour.SetSize(1280,720);
            EditorApplication.EnterPlaymode();
        }
        static void Prepare(SweepGame g,int mode)
        {
            Loc.SetLang(mode%2==1);g.sim=new SweepSim(null,null,101);
            g.sim.S.planets=4095;g.sim.S.orbit=SweepSim.OrbitOrder[6];g.sim.S.bill=7;g.sim.S.runs=40;g.sim.M.company=2;g.sim.S.hired=true;g.sim.S.cash=1e8;
            g.sim.S.genPick=true;g.sim.S.lv[SweepSim.NodeAt("q_auto")]=1;
            foreach(string key in new[]{"dlg:bay","dlg:shop","dlg:stock","dlg:fuel","dlg:gate","tour:done"})g.sim.M.flags.Add(key);
            g.hud.lobby=false;g.hud.settingsOpen=false;g.hud.newsOpen=false;g.hud.loanOpen=false;g.hud.lottoOpen=false;
            foreach(string field in new[]{"tutId","dlgId"})typeof(SweepHud).GetField(field,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(g.hud,null);
            foreach(string field in new[]{"zoomInT","zoomOutT"})typeof(SweepHud).GetField(field,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(g.hud,0f);
            g.hud.flow=mode<2?2:mode<4?3:mode<6?3:5;
            if(mode==4 || mode==5)g.hud.TestOffer(false);
            if(mode>=6)g.sim.MerchantArrive();
            SweepHud.Probe=true;SweepHud.ProbeHits.Clear();
        }
        static void ValidateFlow(SweepGame g)
        {
            void Check(bool ok,string name){if(!ok)throw new Exception(name);}
            Prepare(g,0);g.hud.OnRunEnd();Check(g.hud.flow==1,"result");
            g.hud.TestResultNext();Check(g.hud.flow==3,"result directly to skills");
            g.sim.QueueSalvage();g.hud.Go();Check(g.sim.R.over && g.hud.flow==3,"pending part choice blocks launch");
            Check(g.sim.PickOffer(0),"simple part choice");g.sim.S.overdue=true;g.hud.Go();Check(g.sim.R.over,"bill blocks launch");
            g.sim.S.overdue=false;g.hud.Go();Check(!g.sim.R.over && g.hud.flow==0,"launch from skills");
            File.WriteAllText(Path.Combine(Output,"flow-checks.txt"),"6 simplified flow assertions passed. Save disabled.");
        }
        static void Tick()
        {
            if(!EditorApplication.isPlaying || EditorApplication.timeSinceStartup<next)return;
            var g=UnityEngine.Object.FindFirstObjectByType<SweepGame>();if(g==null || g.hud==null)return;
            try
            {
                if(step==0)ValidateFlow(g);
                if(step<16)
                {
                    int mode=step/2;
                    if(step%2==0)Prepare(g,mode);
                    else {string name=(mode%2==0?"ko-":"en-")+(mode<2?"cockpit":mode<4?"skills":mode<6?"offer":"shop");ScreenCapture.CaptureScreenshot(Path.Combine(Output,name+".png"));File.WriteAllLines(Path.Combine(Output,name+"-probe.txt"),SweepHud.ProbeHits);}
                    step++;next=EditorApplication.timeSinceStartup+2;return;
                }
                File.WriteAllText(Path.Combine(Output,"complete.txt"),"Eight simplified UI states captured. Save disabled.");
                SessionState.SetBool(Active,false);EditorApplication.update-=Tick;EditorApplication.Exit(0);
            }
            catch(Exception ex) {File.WriteAllText(Path.Combine(Output,"failure.txt"),ex.ToString());SessionState.SetBool(Active,false);EditorApplication.update-=Tick;EditorApplication.Exit(1);}
        }
    }
}
#endif

using UnityEngine;
using SalvageRun.Orbit.Sim;
namespace SalvageRun.Orbit {
 public partial class SweepGame {
  SweepRun bossFrameRun;int bossFrameSerial=-1;
  float bossFrameWeight,bossFrameHalf;
  Vector3 bossFrameGoal,bossFramedCenter;
  void UpdateWorldCamera(float dt){
            // 조종실에선 카메라가 물러나 지구가 창 가운데 오게 (창 = SweepHud.Win)
            bool cockpit = hud != null && hud.CockpitView;
            // 출동 중엔 궤도 띠가 화면에 차도록 당긴다 (사장님 「좀 더 확대」) — 띠가 넓어지면 그만큼 물러난다
            float wantSize = cockpit ? 9.6f : (float)sim.ViewHalf;   // 🗺 11-13 맵 크기 따라감 (sim.ViewHalfAt)   // 아래 계기판 몫만큼 물린다 (sim.ViewHalf 와 같은 식)   // 09-24 「화면에 작게 보인다」 — 더 당긴다 (띠는 30% 넓어짐)
            float aspect = (float)WorldPixelWidth / WorldPixelHeight;
            float fitted = Mathf.Max((float)sim.Bo / PxPerUnit / (0.91f * aspect), (float)(sim.Bo * SweepSim.Tilt) / PxPerUnit / 0.72f);   // 임시값: 좌우 9%, 위 HUD 아래~포탑 위 72% 안에 바깥 타원 (11-28 PM 검수: 60%는 좌우가 너무 빔)
            bool expandedMap = !sim.HomeFlight && sim.Widen > SweepSim.WideStart + 0.001;
            if (expandedMap) wantSize = Mathf.Max(wantSize, fitted);
            OrthoBase = Mathf.Lerp(OrthoBase, wantSize, 1 - Mathf.Exp(-dt * 5f));
            JunkVis = Mathf.Lerp(JunkVis, (float)sim.JunkK, 1 - Mathf.Exp(-dt * 5f));   // 🗺 11-13 잔해 그림도 카메라와 같이 천천히 (판정은 sim 이 바로)
            NarrowK = 1f; // ViewRect already fits the entire 16:9 world inside narrow displays.
            cam.orthographicSize = OrthoBase * NarrowK;
            float camY = cockpit ? -0.3f * OrthoBase : expandedMap && fitted > (float)sim.ViewHalf ? -0.12f * OrthoBase : -0.1f * OrthoBase;   // 임시값: 커진 타원만 화면 높이 56%로
            camBase = Mathf.Lerp(camBase, camY, 1 - Mathf.Exp(-dt * 5f));
            float camX = hud != null ? -hud.CockpitDx * 2f * OrthoBase / 600f : 0f;   // 옆 방으로 밀리면 창밖도 같이
            cam.transform.position = new Vector3(camX, camBase, -10) + (Vector3)(Random.insideUnitCircle * shake * (hud != null && hud.reduceMotion ? 0 : ShakeMul));
            ApplyBossFraming(dt);
            BridgeCamera(dt);
            float offsetY=Mathf.Sin((detailedSky+1)*2.39f);
            float halfHeight=cam.orthographicSize;
            foreach(var bp in bgParts)
            {
                if(!bp.sr.enabled)continue;
                float x=Mathf.Sign(bp.at.x)*halfHeight*(bp.galaxy?1.36f:1.15f);
                float y=halfHeight*(bp.galaxy?.53f:.34f)*Mathf.Sign(bp.at.y)*offsetY;
                bp.sr.transform.position=new Vector3(x+(PerspectiveOn?cam.transform.position.x:camX)*bp.par,
                    y+(PerspectiveOn?cam.transform.position.y:camBase)*bp.par,0);
            }
            UpdateStars();
            if (bgView != null)
            {
                float bh = cam.orthographicSize * 2f, bw = bh * cam.aspect; var bs = bgView.sprite.bounds.size;
                bgView.transform.position = new Vector3(camX * 0.9f, camBase * 0.9f, 0);        // 살짝 느리게 — 멀리 있는 느낌
                bgView.transform.localScale = Vector3.one * Mathf.Max(bw / bs.x, bh / bs.y) * 1.12f;
            }
  }
  void ApplyBossFraming(float dt){
   var normal=new Vector3(hud!=null?-hud.CockpitDx*2f*OrthoBase/600f:0,camBase,-10);
   var shakeOffset=cam.transform.position-normal;
   if(bossFrameRun!=sim.R){bossFrameRun=sim.R;bossFrameWeight=0;bossFrameSerial=-1;}
   bool active=sim.BossFocusActive;
   if(active&&bossFrameSerial!=sim.Boss.serial){
    bossFrameSerial=sim.Boss.serial;
    // Capture one composition for the response, rather than chase the moving debris.
    bossFrameHalf=OrthoBase/(hud!=null&&hud.reduceMotion?1f:1.12f);
    var centre=PxToWorld(sim.Boss.toX,sim.Boss.toY);
    bossFrameGoal=new Vector3(centre.x,centre.y-bossFrameHalf*.04f,-10);
    if(sim.SignatureActive)sim.SetSignatureFrameView(bossFrameHalf);
    if(sim.Boss.kind==BossPatternKind.Targets){var relayCentre=WorldToPx(bossFrameGoal);sim.SetBossRelayFrameView(bossFrameHalf,relayCentre.x,relayCentre.y);}
   }
   bossFrameWeight=active?(float)sim.BossFocus:Mathf.MoveTowards(bossFrameWeight,0,Mathf.Max(0,dt)/.6f);
   if(!active&&bossFrameWeight<=0)bossFrameSerial=-1;
   cam.orthographicSize=Mathf.Lerp(OrthoBase*NarrowK,bossFrameHalf,bossFrameWeight);
   bossFramedCenter=Vector3.Lerp(normal,bossFrameGoal,bossFrameWeight);
   // Keep aiming steady while focused; the separate impact kick still shakes the cockpit.
   cam.transform.position=bossFramedCenter+shakeOffset*(1-bossFrameWeight);
   if(bossFrameWeight>0){var at=WorldToPx(bossFramedCenter);sim.SetBossCameraView(cam.orthographicSize,at.x,at.y);}
   else sim.SetBossCameraView(0,0,0);
   var rackCentre = WorldToPx(bossFramedCenter);
   sim.SetRackView(cam.orthographicSize, rackCentre.x, rackCentre.y);
  }
 }
}

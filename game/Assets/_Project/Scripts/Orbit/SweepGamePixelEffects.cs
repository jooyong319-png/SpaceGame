using UnityEngine;
using SalvageRun.Orbit.Sim;
namespace SalvageRun.Orbit {
    public partial class SweepGame {
        // World size of one pixel in the same render target used by debris and ships.
        public static float EffectPixelSize(float orthographicSize, int height) => 2f * orthographicSize / Mathf.Max(1, height);
        float EffectPixel => EffectPixelSize(cam != null ? cam.orthographicSize : OrthoBase, PixH);
        Vector3 EffectSnap(Vector3 p) {
            float u=EffectPixel;var origin=cam!=null?cam.transform.position:Vector3.zero;
            p.x=origin.x+Mathf.Round((p.x-origin.x)/u)*u;p.y=origin.y+Mathf.Round((p.y-origin.y)/u)*u;return p;
        }
        void PixelStroke(Vector3 a,Vector3 b,Color color,float life,int width=1,int order=118) {
            if(fx.Count>=820)return;
            var p=FxLine(EffectSnap(a),EffectSnap(b),EffectPixel*width,color,life,order);p.kind=14;
        }
        SpriteRenderer aimTrailView;
        void DrawAimTrail() {
            var r=sim.R;
            bool visible=r!=null&&!r.over&&sim.Lv("z0_trail")>0&&r.trailT>0;
            if(!visible){if(aimTrailView!=null)aimTrailView.enabled=false;return;}
            // One live segment follows the simulation's damage segment; never accumulates grab sprites.
            if(aimTrailView==null)aimTrailView=Make(square,Vector3.zero,EffectPixel,Color.white,56);
            var a=EffectSnap(PxToWorld(r.trailX,r.trailY));var b=EffectSnap(PxToWorld(r.ax,r.ay));var d=b-a;
            aimTrailView.enabled=d.sqrMagnitude>EffectPixel*EffectPixel;
            aimTrailView.transform.position=(a+b)*.5f;
            aimTrailView.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
            aimTrailView.transform.localScale=new Vector3(d.magnitude/square.bounds.size.x,EffectPixel/square.bounds.size.y,1);
            aimTrailView.color=new Color(.45f,.8f,1f,.5f*Mathf.Clamp01((float)r.trailT/.3f));
        }
        void PixelOutline(Vector3 at,float radius,Color color,float life,int segments=16) {
            for(int i=0;i<segments;i++) {
                float a=i*Mathf.PI*2/segments,b=(i+1)*Mathf.PI*2/segments;
                PixelStroke(at+new Vector3(Mathf.Cos(a),Mathf.Sin(a))*radius,at+new Vector3(Mathf.Cos(b),Mathf.Sin(b))*radius,color,life);
            }
        }
        void EchoFx(SwEvent e,Vector3 at) {
            float r=Mathf.Max(EffectPixel*4,(float)e.v/PxPerUnit);
            var color=e.k==1?new Color(.5f,.7f,1f,.45f):new Color(.8f,.92f,1f,.95f);
            if(e.k==1) {
                for(int i=0;i<4;i++){float a=i*Mathf.PI/2;var d=new Vector3(Mathf.Cos(a),Mathf.Sin(a));PixelStroke(at+d*r,at+d*(r+EffectPixel*3),color,.2f);}
                return;
            }
            for(int i=0;i<4;i++){
                float a=(i+.5f)*Mathf.PI/2;var d=new Vector3(Mathf.Cos(a),Mathf.Sin(a));
                PixelStroke(at+d*EffectPixel*4,at+d*Mathf.Min(r,EffectPixel*11),new Color(.4f,.7f,1f,.8f),.16f);
            }
            float arm=EffectPixel*5;
            PixelStroke(at-Vector3.right*arm,at+Vector3.right*arm,color,.14f,2);
            PixelStroke(at-Vector3.up*arm,at+Vector3.up*arm,color,.14f,2);
            OrbitSfx.PlayPitch("tick",.3f,1.35f);
        }
        float pixelVacAt=-1;
        void VacuumPixelFx(Vector3 at,float radius) {
            if(Time.time-pixelVacAt<.065f)return;pixelVacAt=Time.time;
            float phase=Mathf.Repeat(Time.time*2,1);
            for(int i=0;i<12;i++) {
                float a=i*Mathf.PI/6;var d=new Vector3(Mathf.Cos(a),Mathf.Sin(a));
                PixelStroke(at+d*radius,at+d*(radius-EffectPixel*3),new Color(.3f,.8f,.75f,.35f),.09f);
                float r=radius*(1-phase);
                PixelStroke(at+d*r,at+d*Mathf.Max(0,r-EffectPixel*4),new Color(.55f,1f,.9f,.65f),.09f);
            }
        }
        void ElectricAreaFx(Vector3 at,float radius,float emphasis=1) {
            // Area increases the reach, never the size of each source pixel.
            var c=new Color(.35f,.75f,1f,.8f*emphasis);
            for(int i=0;i<7;i++){float a=(i+.15f*Mathf.Sin(i*2.3f))*Mathf.PI*2/7;var d=new Vector3(Mathf.Cos(a),Mathf.Sin(a));Zap(at,at+d*radius*(i%2==0?1f:.72f),c,.16f,Mathf.Min(EffectPixel*10,radius*.12f),8);}
            PixelOutline(at,Mathf.Max(EffectPixel*3,radius*.12f),c,.12f,8);
        }
        void AftershockPixelFx(Vector3 at,float radius) {
            for(int i=0;i<12;i++){
                float a=i*Mathf.PI/6;var d=new Vector3(Mathf.Cos(a),Mathf.Sin(a));
                PixelStroke(at+d*radius*.65f,at+d*radius,new Color(.65f,.65f,1f,.75f),.16f);
            }
            PixelStroke(at-Vector3.right*EffectPixel*4,at+Vector3.right*EffectPixel*4,new Color(.85f,.85f,1f),.09f,2);
            OrbitSfx.Play("blast",.3f,.025f,.12f);
        }
    }
}

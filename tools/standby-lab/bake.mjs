// Standby bay. Run with node tools/standby-lab/bake.mjs, optional --proof <file.png>.
// The room, glass, suspension and overhead services move independently in Unity.
import {deflateSync} from 'node:zlib';
import {writeFileSync, existsSync, readFileSync} from 'node:fs';
import {fileURLToPath} from 'node:url';
import {randomUUID} from 'node:crypto';
const root=fileURLToPath(new URL('../../game/Assets/_Project/Resources/cast/',import.meta.url));
const H=344, pitch=120, N=7;
const {round:R,floor:F,sin,cos,abs,min,max,pow,sqrt,PI}=Math;
let seed=70425;
const rnd=n=>F((seed=seed*16807%2147483647)/2147483647*n);
const clamp=x=>min(1,max(0,x));
function mix(a,b,t){
    const f=k=>R((a>>k&255)*(1-t)+(b>>k&255)*t);
    return f(16)<<16 | f(8)<<8 | f(0);
}
function image(w,h=H){return {w,h,data:Buffer.alloc(w*h*4)}}
let target, dx=0,dy=0;
function plane(im,x=0,y=0){target=im; dx=x; dy=y}
function pix(x,y,c,a=1){
    x=R(x)+dx; y=R(y)+dy;
    const {w,h,data}=target;
    if(x<0||x>=w||y<0||y>=h||a<=0)return;
    let i=(y*w+x)*4;
    if(a>=1){data.writeUInt32BE((c*256+255)>>>0,i);return}
    const old=(1-a)*data[i+3]/255, alpha=a+old;
    for(let k=0;k<3;k++)data[i+k]=R(((c>>(16-8*k)&255)*a+data[i+k]*old)/alpha);
    data[i+3]=R(alpha*255);
}
function box(x,y,w,h,c,a){
    for(let j=0;j<h;j++)for(let i=0;i<w;i++)pix(x+i,y+j,c,a);
}
function line(x,y,X,Y,c,w=1,a){
    const n=max(1,abs(X-x),abs(Y-y)),r=F(w/2);
    for(let i=0;i<=n;i++)box(x+(X-x)*i/n-r,y+(Y-y)*i/n-r,w,w,c,a);
}
function path(points,c,w=1,a){
    for(let i=2;i<points.length;i+=2)line(...points.slice(i-2,i+2),c,w,a)
}
function poly(p,c,a){
    for(let y=min(...p.filter((_,i)=>i&1));y<=max(...p.filter((_,i)=>i&1));y++){
        const cuts=[];
        for(let i=0;i<p.length;i+=2){
            const j=(i+2)%p.length;
            if((p[i+1]>y)!=(p[j+1]>y))cuts.push(R(p[i]+(y-p[i+1])*(p[j]-p[i])/(p[j+1]-p[i+1])));
        }
        cuts.sort((a,b)=>a-b);
        for(let k=0;k<cuts.length;k+=2)box(cuts[k],y,cuts[k+1]-cuts[k],1,c,a);
    }
}
function oval(x,y,w,h,c,a){
    for(let j=-h;j<=h;j++){
        const r=R(w*sqrt(max(0,1-j*j/h/h)));
        box(x-r,y+j,2*r+1,1,c,a);
    }
}
function cable(x,y,X,Y,sag,w,ink,lit){
    let p=[];
    for(let k=0;k<=30;k++){
        const u=k/30;
        p.push(R(x+(X-x)*u), R(y+(Y-y)*u+4*sag*u*(1-u)));
    }
    path(p,ink,w);
    if(w>=3)path(p.map((v,i)=>v-(i%2?F(w/2)-1:0)),lit,1);
}
function lamp(x,y,rx,ry,c,power){
    for(let i=-rx;i<=rx;i++)for(let j=-ry;j<=ry;j++){
        const l=max(0,1-sqrt(i*i/(rx*rx)+j*j/(ry*ry)));
        if(l>0)pix(x+i,y+j,c,power*R(l*l*32)/32);
    }
}
const ink=0x060c19, joint=0x112337, steel=0x254155, ice=0x8bb7c5;
const wall=image(1280), tank=image(840), front=image(840), workers=image(840), rig=image(1440,104);
function paintWall(){
    plane(wall);
    box(0,0,1280,H,0x0b1527);
    for(let x=-55;x<1280;x+=142){
        // Wall recess, conduit, inset vent, hanging shutters and side service hatches.
        const jointY=100+rnd(72);
        box(x+4,9,130,248,0x162b41); box(x+6,10,128,239,0x101e31);
        box(x+11,48,106,185,0x0b1729);
        for(let i=0;i<2;i++){
            const u=x+15+i*11;
            box(u,5,9,239,0x1a3043);box(u+1,6,2,234,0x23394b);
            for(let y=54;y<240;y+=54){box(u-1,y,11,6,ink);box(u-1,y,11,2,0x26394c)}
        }
        box(x+39,60,69,145,0x13283a);
        for(let i=0;i<25;i++){
            box(x+44,68+5*i,57,3,0x091526);box(x+44,68+5*i,57,1,0x254254);
        }
        box(x+33,jointY,84,58,0x101e32);box(x+35,jointY+1,80,2,0x243d53);
        box(x+44,jointY+10,50,8,ink);
        for(let i=0;i<5;i++)box(x+47+8*i,jointY+12,5,3,i===1?0xb58157:0x395566);
        poly([x+120,22,x+132,22,x+132,220,x+121,243,x+109,243,x+120,212],0x233951);
        lamp(x+75,89,97,112,0x367b97,.37);
    }
    for(let y of [22,39,216,229,238]){
        box(0,y,1280,9,ink);box(0,y+1,1280,5,0x152b3e);box(0,y+1,1280,1,steel);
        for(let x=y;x<1280;x+=97)box(x,y-1,6,11,0x0c192c);
    }
    for(let x=0;x<1280;x+=71){
        box(x,0,62,15,0x172b40);box(x+3,10,53,2,0x2a4255);
        if(rnd(4)===0){box(x+7,14,34,2,0x799d9c);lamp(x+25,16,70,67,0x35778f,.32)}
    }
    for(let x=0;x<1280;x+=173)cable(x-54,5,x+120,8,24+rnd(39),3,ink,0x21364d);
    // A recessed pressure door with the station's worn 07 stencil.
    const x=1010;
    box(x-8,36,121,209,ink);box(x-5,38,115,206,0x21344a);box(x,42,105,196,0x0a1424);
    poly([x+2,44,x+101,44,x+101,210,x+90,234,x+2,234],0x18273a);
    for(let u of [x+5,x+91]){box(u,50,4,172,joint);box(u,50,1,172,steel)}
    box(x+50,55,3,180,ink);
    for(let j of [0,1,2,3])line(x+11+9*j,186,x+21+9*j,172,0x484349,5);
    box(x+17,62,65,5,ink);box(x+20,63,59,2,0xa8774e);
    lamp(x+51,64,88,64,0xb76740,.22);
    path([x+26,95,x+26,127,x+44,127,x+44,95,x+26,95],0x37485a,6);
    path([x+59,95,x+79,95,x+64,129],0x37485a,6);
    for(let s=0;s<9;s++)box(x+19+rnd(50),96+rnd(30),3+rnd(8),1,joint);
    for(let y=253;y<H;y++)box(0,y,1280,1,mix(0x192f45,0x080d1a,F(10*(y-253)/91)/10));
    for(let y of [256,264,280,301,329]){
        box(0,y,1280,2,0x070f1d);box(0,y+2,1280,1,0x23394b);
    }
    for(let x=0;x<1280;x+=82)line(x,253,x-43,H,ink,2);
    for(let i=0;i<210;i++)box(rnd(1280),258+rnd(84),4+rnd(27),1,0x3b5571,.26);
}
function ceiling(){
    plane(rig);
    for(let x=0;x<1440;x+=245){
        for(let k=0;k<3;k++)cable(x-55,0,x+113+rnd(85),-12,25+rnd(50),2+rnd(5),0x040a15,0x101d2d);
        poly([x-50,0,x+90,0,x+79,17,x+35,17,x+25,32,x-50,32],0x060d1a);
        box(x-44,28,62,2,0x152738);
        box(x-10,19,11,10,0x0d1a2b);
        box(x-8,23,5,2,0x42576b);
    }
}

// Turned steel with a broad key on the left and a narrow rim on the right.
function ring(y,r,h,light=ice){
    for(let x=-r;x<=r;x++){
        const u=x/r,v=R(3*u*u);
        const f=.12+.42*max(0,1-abs(u+.5)*1.29)+.18*(u<-.73?1:0)+.27*(u>.81?1:0);
        const steel=mix(ink,light,F(f*10)/10);
        box(x,y-v,1,h,ink);
        box(x,y-v+1,1,h-2,steel);
        pix(x,y-v+1,mix(steel,light,.4));
        if(h>5)box(x,y-v+h-3,1,2,joint);
    }
}
function housing(i){
    const empty=i===6, side=(i%2)?-1:1;
    const rim=empty?0xffbb60:0x54f2e0, hot=empty?0xfff1b4:0xcdfff2;
    const tint=empty?0xad5835:0x11999e, fill=empty?0x311f27:0x073546;
    const led=empty?0xf38a35:0x29b8be;
    plane(tank,60+pitch*i);
    oval(0,275,57,7,ink,.83);
    for(let s of [-1,1]){
        const drop=26+rnd(20);
        cable(s*54,-6,s*21,44,drop,6,ink,steel);
        cable(s*42,0,s*12,40,drop+5,2,ink,steel);
        path([s*27,47,s*42,62,s*42,220,s*32,239],ink,10);
        path([s*26,47,s*42,62,s*42,220,s*32,239],steel,6);
        box(s*42-2,70,2,152,0x446378);
        for(let y of [76,95,181,213]){
            box(42*s-5,y,11,7,ink);box(42*s-4,y,8,2,0x325066);
        }
    }
    box(-16,-1,32,49,ink);box(-14,0,27,49,joint);
    for(let x=-13;x<13;x+=5)box(x,0,2,42,steel);
    for(let y of [12,27,36]){box(-19,y,38,6,ink);box(-18,y,36,2,0x3c5365)}
    // The lid and foot hold the same extrusion. The rims face the illuminated cavity.
    box(-35,64,71,175,ink);
    for(let y=71;y<236;y++)for(let x=-32;x<=32;x++){
        let u=x/32,v=(y-71)/165;
        let intensity=(empty?.17:.5)*(1-u*u)+.33*pow(abs(u),6)+.24*pow(1-v,3);
        pix(x,y,mix(empty?0x100f1d:0x041826,empty?0x65402c:0x0d7680,F(intensity*18)/18));
    }
    for(let s of [-1,1]){
        box(s*30,77,1,157,rim,.58);
        box(s*24,77,2,157,ink,.5);
        box(s*19,77,1,157,rim,.12);
    }
    for(let y of [85,127,173,215]){
        box(-23,y,48,4,ink,.38);box(-22,y,45,1,ice,.14);
    }
    lamp(0,74,48,91,rim,empty?.17:.69);
    lamp(0,231,49,57,rim,empty?.11:.52);
    if(empty){
        // An unlatched harness and a loose quick-disconnect where the seventh body should be.
        for(let s of [-1,1]){
            path([s*14,87,s*18,95,s*18,135,s*13,147],ink,5);
            path([s*14,87,s*18,95,s*18,135,s*13,147],0x715040,1);
            box(s*13-3,145,7,6,ink);box(s*13-2,145,5,2,0xb07c51);
        }
        path([-9,74,-9,90,-6,95,0,99,4,109,4,120],ink,4);
        path([-10,74,-10,90,-7,95,-1,99,3,109,3,120],0x87705a);
        box(1,116,7,11,0x070f1e);box(2,117,5,3,0xe7aa69); box(3,123,2,5,0xbd8149);
    }
    plane(front,60+i*pitch);
    // The reflection is locked to the curved glass, independent of the fluid inside.
    for(let x=-31;x<=31;x++){
        const u=abs(x)/31;
        box(x,75,1,158,empty?0xfb9656:0x71e1d7,.032+.24*pow(u,8));
    }
    for(let y of [78,228]){
        box(-28,y,56,2,rim,.24); box(-26,y,52,1,hot,.55);
    }
    poly([-28,82,-14,82,-28,131],hot,.14);
    poly([-28,143,-12,91,-7,91,-28,162],hot,.063);
    poly([16,228,29,172,29,222],rim,.12);
    box(-28,84,2,135,hot,.28);box(-28,93,2,24,hot,.42);
    box(28,114,1,91,rim,.39);
    if(!empty)for(let k=0;k<68;k++){
        const side=rnd(2)?1:-1,x=(20+rnd(9))*side,y=80+rnd(146);
        box(x,y,1+rnd(2),1+rnd(3),hot,.09+rnd(17)/100);
    }
    for(let y of [80,211])for(let s of [-1,1]){
        box(33*s-2,y,5,15,ink);box(33*s-2,y,4,10,0x354c63);box(33*s-1,y,2,6,ice);
    }
    // Heavy cast collars, light pipes and mechanical catches.
    ring(41,25,12);ring(49,33,13);ring(59,38,12);ring(69,36,8,0x678699);
    ring(231,36,9);ring(238,38,12);ring(247,36,15);ring(261,40,10);ring(270,43,7,0x536976);
    for(let y of [69,233]){
        box(-29,y,59,5,ink);box(-27,y+1,55,3,led);box(-22,y+1,45,2,hot);
        for(let s of [-1,1]){box(s*24-1,y,2,5,ink);box(s*30-1,y-3,3,9,steel)}
        lamp(0,y,50,19,rim,.33);
    }
    for(let s of [-1,1]){
        for(let y of [53,242]){
            const x=s*31;
            box(x-5,y,11,15,ink);box(x-4,y,9,10,0x39566b);
            box(x-4,y,9,2,ice);box(x-2,y+4,4,4,joint);box(x-1,y+4,2,2,0x96a8ad);
        }
        for(let b=0;b<4;b++)box(s*(15+b*3),53,2,5,ink);
        box(s*26-5,258,10,2,ink);
    }
    box(-14,46,29,18,ink);box(-11,47,23,14,joint);box(-8,51,17,6,ink);
    box(-6,52,13,3,hot);lamp(0,53,21,13,rim,.31);
    box(-18,244,36,22,ink);box(-16,245,32,18,empty?0x543122:0x0d2b36);
    box(-16,245,32,1,led);
    if(!empty){
        for(let x=-12;x<13;x+=2)box(x,249,1,5+rnd(4),ice,.75);
        box(-12,259,16,1,rim,.65);box(9,258,4,2,rim);
    }else{
        const digits=['01010001110','11111010001','01010010101','11111010001','01010001110'];
        digits.forEach((row,y)=>[...row].forEach((v,x)=>{if(v==='1')box(-11+x*2,249+y*2,2,2,hot)}));
    }
    const p=side*43, y=140+rnd(46);
    box(p-6,y,13,30,ink);box(p-5,y+1,11,3,0x425867);
    for(let b=0;b<4;b++)box(p-3,y+7+4*b,6,2,b===0?rim:b===1?led:0x2c4150);
    // Below the deck line, distort a reflection of the lamps and raised base.
    for(let j=1;j<65;j++){
        const shift=rnd(5)-2,y=278+j,sy=275-F(j*1.83);
        if([1,21,23,49,50,51].includes(j))continue;
        for(let x=-46;x<=46;x++){
            const i4=(sy*front.w+dx+x)*4;
            const c=front.data[i4+3]>125?front.data.readUInt32BE(i4)>>>8:tank.data.readUInt32BE(i4)>>>8;
            if(c)pix(x+shift,y,c,.41*(1-j/65));
        }
    }
    lamp(0,298,55,39,tint,.20);
}

function sleeper(i){
    const dir=i%2===0?1:-1, d=[0,2,-1,-2,1,0][i];
    plane(workers,60+i*pitch,[-1,1,0,1,-2,0][i]);
    const a=0x061e2c,b=0x10384a,c=0x215965,m=0x39818a,k=0x6dbaaf,l=0x9ce8ce;
    function limb(coords,width){
        path(coords,a,width);path(coords,width>10?c:b,width-2);
        path(coords.map((v,j)=>v-(j%2?0:2)),m,2);
    }
    // Two separate knees, loose boots, hip gusset and webbing.
    for(let s of [-1,1]){
        const x=6*s, toe=8*s+d, knee=7*s+dir;
        limb([x,164,knee,186,toe,207+s*d],12);
        box(knee-5,180,11,9,a);box(knee-4,181,8,5,c);box(knee-4,181,7,1,k);
        box(knee-3,191,6,2,b);box(toe-4,199+s*d,9,3,a);
        const y=205+s*d;
        box(toe-5,y,10,10,a);box(toe-4,y,8,6,b);box(toe-4,y,8,1,m);
        limb([toe,y+6,toe+s*3,y+11],8);
        box(toe+s*3-4,y+10,9,4,a);box(toe+s*3-4,y+10,8,1,c);
    }
    poly([-14,122,-9,114,9,114,15,122,12,148,14,163,7,171,-9,171,-14,163,-11,148],a);
    poly([-12,124,-8,115,7,115,13,123,10,146,12,159,-10,159],c);
    poly([3,122,12,124,9,151,2,152],b);
    for(let s of [-1,1]){
        let x=7*s;
        path([x,118,x+s*2,132,x-s*2,145,x,158],a,4);
        path([x-1,118,x+s*2-1,132,x-s*2-1,145,x-1,158],m);
        box(x-2,133,5,4,m);box(x-1,134,3,2,b);
        box(x-3,161,7,6,c);box(x-3,161,7,2,m);
    }
    box(-2,125,4,25,a);box(-1,129,1,18,m);
    box(-12,152,25,6,a);box(-3,152,7,6,m);box(-1,153,4,3,b);
    box(-4,131,9,8,a);box(-3,132,7,4,k);box(0,133,3,2,l);
    // Breath intake with two points of attachment. Each face is the same sleeper.
    oval(0,117,13,7,a);oval(0,116,12,5,k);oval(0,115,11,5,b);
    let h=d;
    oval(h,102,11,15,a);oval(h,102,10,13,0x315965);
    poly([h-8,98,h-3,92,h+8,97,h+8,107,h+4,113,h-4,113,h-8,107],0x93a997);
    poly([h,96,h+8,98,h+8,107,h+3,113,h+1,109],0x5b8881);
    // Dark wet fringe interrupting the overhead rim.
    poly([h-11,103,h-11,94,h-8,90,h-2,87,h+6,89,h+11,94,h+10,104,h+7,98,h+5,96,h+1,101,h+1,97,h-4,100,h-4,97,h-8,100,h-8,104],a);
    path([h-10,97,h-9,93,h-6,90,h-1,89,h+5,90,h+9,94],m,2);
    path([h-8,92,h-4,89,h+1,88,h+4,89],l);
    box(h-8,94,4,1,k);box(h+6,93,2,1,k);
    for(let s of [-1,1]){
        box(h+4*s-2,103,4,1,a);
        box(h+10*s-2,100,4,9,b);box(h+10*s-1,100,2,6,k);
        path([h+9*s,104,h+4*s,108],a,2);
    }
    oval(h,111,5,5,a);box(h-3,107,7,5,m);box(h-2,107,4,1,k);box(h-2,110,5,1,a);
    const hose=-dir*21;
    path([h,113,h,117,-dir*6,123,-dir*13,123,hose,114,hose,91,hose-dir*4,83],a,3);
    path([h-1,113,h-1,117,-dir*6,122,-dir*13,122,hose-1,114,hose-1,91,hose-dir*4-1,83],m);
    for(let s of [-1,1]){
        const elbow=18*s+d,fold=[1,0,2,0,1,2][i],bent=(fold===2||fold===1&&s===dir);
        const x=bent?3*s:17*s+d, y=bent?147+s*3:165+s*2;
        limb([13*s,124,elbow,142,x,y],9);
        oval(14*s,125,6,8,a);oval(14*s,124,5,7,c);box(14*s-4,118,8,2,k);
        box(14*s-4,121,8,2,m);box(14*s-3,127,6,3,s===-1?0xc59756:k);
        box(elbow-3,140,6,3,b);
        box(x-4,y-4,8,4,a);box(x-3,y-4,6,1,k);
        oval(x,y+2,4,5,a);box(x-3,y,5,5,c);box(x-3,y,2,4,m);
    }
}
function crc(data){
    let n=-1;
    for(const v of data){
        n^=v;
        for(let i=0;i<8;i++)n=(n>>>1)^((n&1)?0xedb88320:0);
    }
    return (n^-1)>>>0;
}
function png({w,h,data},file){
    const u=n=>{const b=Buffer.alloc(4);b.writeUInt32BE(n);return b};
    function chunk(id,bytes){
        const b=Buffer.concat([Buffer.from(id),bytes]);
        return Buffer.concat([u(bytes.length),b,u(crc(b))]);
    }
    const scan=Buffer.alloc((4*w+1)*h);
    for(let y=0;y<h;y++)data.copy(scan,y*(w*4+1)+1,w*4*y,w*4*(y+1));
    writeFileSync(file,Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),
        chunk('IHDR',Buffer.concat([u(w),u(h),Buffer.from([8,6,0,0,0])])),
        chunk('IDAT',deflateSync(scan,{level:9})),chunk('IEND',Buffer.alloc(0))]));
}
paintWall();ceiling();
for(let i=0;i<N;i++){housing(i);if(i!==6)sleeper(i)}
const shade=image(256,1);
plane(shade);
for(let x=0;x<256;x++)pix(x,0,0x030916,clamp((252-x)/118)*.90);
for(const [id,data] of Object.entries({wall,tank,glass:front,sleepers:workers,rig,shade})){
    const file=root+'standby_'+id+'.png';
    png(data,file);
    if(!existsSync(file+'.meta')){
        const template=readFileSync(root+'clone_pod.png.meta','utf8');
        writeFileSync(file+'.meta',template.replace(/guid: [a-f0-9]+/,'guid: '+randomUUID().replaceAll('-',''))
            .replace(/textureType: 8/,'textureType: 0').replace(/spriteMode: 1/,'spriteMode: 0'));
    }
}
const flag=process.argv.indexOf('--proof');
if(flag>0){
    const proof=image(960);plane(proof);
    for(const [img,left] of [[wall,-160],[tank,60],[workers,60],[front,60],[rig,-240]]){
        for(let y=0;y<img.h;y++)for(let x=0;x<img.w;x++){
            const rgba=img.data.readUInt32BE((y*img.w+x)*4);
            pix(x+left,y,rgba>>>8,(rgba&255)/255);
        }
    }
    png(proof,process.argv[flag+1]);
}
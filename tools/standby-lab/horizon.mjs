// Earth at first light. Regenerate with node tools/standby-lab/horizon.mjs.
import {deflateSync} from 'node:zlib';
import {writeFileSync, existsSync, readFileSync} from 'node:fs';
import {fileURLToPath} from 'node:url';
import {randomUUID} from 'node:crypto';
const root=fileURLToPath(new URL('../../game/Assets/_Project/Resources/cast/',import.meta.url));
const H=540, W=960;
const {round:R,floor:F,sin,cos,abs,min,max,pow,sqrt,PI}=Math;
let seed=213249;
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

const field=Float32Array.from({length:65536},()=>rnd(10000)*.0002-1);
const lerp=(a,b,t)=>a+(b-a)*t;
const at=(x,y)=>field[(x&255)|((y&255)<<8)];
function noise(x,y){
    let i=F(x),j=F(y),a=x-i,b=y-j;
    a*=a*(3-2*a);b*=b*(3-2*b);
    return lerp(lerp(at(i,j),at(i+1,j),a),lerp(at(i,j+1),at(i+1,j+1),a),b);
}
function fb(x,y){
    let n=0;
    for(let i=0;i<6;i++){
        n+=noise(x,y)*pow(.57,i);
        [x,y]=[1.8*x-.93*y+20,.93*x+1.8*y+70];
    }
    return n;
}
const exp=Math.exp, step=(t,n=12)=>R(clamp(t)*n)/n;
const im=image(W);plane(im);
const surface=x=>R(1550-sqrt(1288**2-(x-480)**2));
const sun=636, rise=surface(sun);
for(let y=0;y<H;y++)for(let x=0;x<W;x++){
    let z=y-surface(x),dx=x-sun,dy=y-rise;
    const halo=exp(-abs(dx)/126),sunD=sqrt(dx*dx+dy*dy);
    const grit=(rnd(10)/10-.5)*.028;
    let c;
    if(z<0){
        let fog=fb(x/135,(y+x*.16)/59);
        c=mix(0x030619,0x163872,step(.22+fog*.15+y*.00042+grit));
        c=mix(c,0x403a75,step(fog*.11+grit));
        c=mix(c,0x1961c9,step(.8*exp(z/44)+grit,22));
        c=mix(c,0x57e8ff,step(exp(z/8),18));
        c=mix(c,0xff7f63,step(halo*exp(z/47)*.75,24));
        c=mix(c,0xffde91,step(exp(-sunD/40)+halo*exp(z/8),18));
        if(z>=-3)c=mix(0x7eefff,0xffffb9,halo);
        if(z>=-1||sunD<9)c=0xfffeed;
    }else{
        let v=sqrt(z+.01)*24,u=(x-480)*(1+v*.00048);
        const land=fb(u/148+15,v/117);
        const n=fb(u/32,v/38);
        const sunlit=clamp(exp(-z/80)*.58+halo*.5+grit);
        c=land<.02?mix(0x061840,0x1081c4,step(sunlit+n*.064)):
            mix(0x05152e,0x2b9e9c,step(sunlit+n*.14));
        if(land>-.04&&land<=.02)c=mix(c,0x28bec5,.38);
        if(land>.02 && (land<.14 || n>.48) && rnd(90)<(n+.46)*14)c=rnd(5)?0xffac61:0xfff5ae;
        // Sheared cloud bands, with a cyclone west of the terminator.
        let ax=u+168,ay=v-267,sw=2.55*exp(-(ax*ax+ay*ay)/4740);
        const px=ax*cos(sw)-ay*sin(sw),py=ax*sin(sw)+ay*cos(sw);
        let swirl=fb(px/63+10,py/30+noise(px/42,py/52)*.72);
        let cloud=swirl+.23*noise(px/10,py/4)+.21*n;
        if(cloud>.13){
            let bright=step(.20+sunlit*.80+.16*swirl,7);
            let white=mix(0x325a9f,0xf8ffff,bright);
            c=mix(c,white,step((cloud-.13)*1.55+.17,6));
        }
        c=mix(c,0x458dfa,step(.93*exp(-z/26),18));
        c=mix(c,0x97f9ff,step(exp(-z/7)));
        c=mix(c,0xffc586,step(halo*exp(-z/24)+.29*exp(-sunD/65)));
        c=mix(c,0x04091e,step((z-103)/232,19));
    }
    pix(x,y,c);
}
for(let i=0;i<1140;i++){
    let x=rnd(W),y=rnd(340);
    if(y>=surface(x)-10)continue;
    const col=[0xbbddff,0xffe8be,0x78bfff,0xe9faff][rnd(4)];
    if(i%39==0){box(x-2,y,5,1,col,.38);box(x,y-2,1,5,col,.38);}
    pix(x,y,col,i%39==0?1:rnd(8)*.1+.12);
}
for(let x=-245;x<246;x++){
    let k=exp(-abs(x)/54);
    for(let y=-8;y<=8;y++)pix(sun+x,rise-4+y,0xffddb0,k*exp(-abs(y)/3)*.68);
    pix(sun+x,rise-4,0xfffbea,clamp(k*1.8));
}
const file=root+'home_horizon.png';
png(im,file);
if(!existsSync(file+'.meta'))writeFileSync(file+'.meta',readFileSync(root+'standby_wall.png.meta','utf8')
    .replace(/guid: [a-f0-9]+/,'guid: '+randomUUID().replaceAll('-','')));

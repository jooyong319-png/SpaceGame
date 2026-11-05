# 정비고 트리 CPU 회로 배치 (11-04) — 칸은 가로줄 · 가지는 직각 · 칩 좌우로. 실행: python tools/tree_pcb.py
import re, collections, json, sys, random
# 11-04 사장님 「초반에 칸 간격이 너무 넓다」 — 씨앗마다 가지 순서 · 위아래를 섞어 보고 얕은 칸이 칩에 가까운 배치를 고른다
#   python tools/tree_pcb.py <씨앗>  (씨앗 없으면 옛 순서 그대로) · 결과 점수 = 얕은 칸일수록 무겁게 잰 칩까지 거리
SEED=int(sys.argv[1]) if len(sys.argv)>1 else None
rnd=random.Random(SEED)
QUIET='q' in sys.argv[2:]
from PIL import Image, ImageDraw
R='C:/Make_Game/SalvageRun/game/Assets/_Project/Scripts/Orbit/Sim/'
OUT='C:/Make_Game/SalvageRun/tools/tree_out/'   # 결과(pcb2.json · pcb2.png) — 커밋 안 함 · 게임 반영은 Data.cs TreeSpot 의 x y dx dy 를 이 json 으로 바꾼다
s=open(R+'SweepSim.Data.cs',encoding='utf-8').read()
lay={}
for m in re.finditer(r'\{ "(\w+)", new TreeSpot \{ par = "(\w+)", tile = (\d+), x = (-?\d+), y = (-?\d+), dx = (-?\d+), dy = (-?\d+) \} \}',s):
    lay[m.group(1)]=dict(par=m.group(2),tile=int(m.group(3)))
maxv={}; costv={}
for m in re.finditer(r'N\("(\w+)",\s*"(\w+)",[^\n]*?(?:new\[\]\s*\{[^}]*\}|new string\[0\])\s*,\s*(\d+)\s*,\s*([^,]+),\s*([^,]+),\s*(\d+)\s*,',s):
    maxv[m.group(1)]=(int(m.group(6)),m.group(2))
    costv[m.group(1)]=float(m.group(4))
T=lambda i:min(maxv.get(i,(1,''))[0],5)
br=lambda i:maxv.get(i,(0,'?'))[1]
RET={'e_quest','b_manual'}
ids=[i for i in lay if i not in RET]
kids=collections.defaultdict(list)
for i in ids: kids[lay[i]['par']].append(i)
GAP=0
PREFER_STRAIGHT=False
def layout(i, only=0):   # only = -1 위로만 · +1 아래로만 (칩 바로 옆 가지)
    """첫 칸 (0,0) · +x 로 자람. 반환: cells {(x,y):(id,j)}, rel {id:(x,y,dirflag)} 자식은 dir 'h'"""
    cells={(j,0):(i,j) for j in range(T(i))}; pos={i:(0,0)}; conn=set()
    ch=sorted(kids[i],key=lambda c:(-min(lay[c]['tile'],T(i)),-len(layout_cache(c, only)[0])) if SEED is None else (-min(lay[c]['tile'],T(i)),rnd.random()))
    for c in ch:
        sc,sp,sk=layout_cache(c, only); a=max(0,min(lay[c]['tile'],T(i))-1)
        best=None
        if PREFER_STRAIGHT and a==T(i)-1 and (T(i),0) not in conn and all((x+T(i),y) not in cells and (x+T(i),y) not in conn for (x,y) in sc) and all((x+T(i),y) not in cells for (x,y) in sk):
            best=(T(i),0,[])   # 끝 칸 뒤로 곧게 이어 붙이기
        def fits(ox,oy): return all((x+ox,y+oy) not in cells and (x+ox,y+oy) not in conn for (x,y) in sc) and all((x+ox,y+oy) not in cells for (x,y) in sk)
        def vroute(ox,oy):
            st=1 if oy>0 else -1
            return [(a,st*q) for q in range(1,abs(oy))]+([(a,oy)] if ox!=a else [])+[(a+q,oy) for q in range(1,ox-a)]
        def hroute(ox,oy):
            st=1 if oy>0 else -1
            return [(a+q,0) for q in range(1,ox-a)]+[(ox,0)]+[(ox,st*q) for q in range(1,abs(oy))]
        for k in range(1,400):
            if best: break
            sgs=(only,) if only else (-1,1) if SEED is None or rnd.random()<0.5 else (1,-1)
            for sh in ((1,2,3,4,5,6,7,8) if only else (1,2,3,4,5,0)):
                for sgn in sgs:
                    oy=sgn*k; ox=a+sh
                    if not fits(ox,oy): continue
                    v=vroute(ox,oy)
                    if not any(l in cells for l in v): best=(ox,oy,v); break
                    if sh>0:
                        h=hroute(ox,oy)
                        if not any(l in cells for l in h): best=(ox,oy,h); break
                if best: break
        if best is None and a==T(i)-1 and fits(T(i),0): best=(T(i),0,[])
        if best is None: print("FAIL",i,c,a,T(i),sorted(cells)[:20],sc and list(sc)[:6]); raise SystemExit
        ox,oy,lane=best
        for (x,y),v in sc.items(): cells[(x+ox,y+oy)]=v
        for (x,y) in sk: conn.add((x+ox,y+oy))
        for l in lane: conn.add(l)
        for k2,(x,y) in sp.items(): pos[k2]=(x+ox,y+oy)
    return cells,pos,conn
_c={}
def layout_cache(i, only=0):
    if (i,only) not in _c: _c[(i,only)]=layout(i, only)
    return _c[(i,only)]
W={i:len(layout_cache(i)[0]) for i in kids['R']}
if not QUIET: print(W)
sides={'R':['c_pow','w_hub','b_n'],'L':['e_val','d_n','p_moon','c_fuel']}
if SEED is not None:
    rl=list(kids['R']); rnd.shuffle(rl); sides={'R':[],'L':[]}
    for r in rl: sides['R' if (sum(W[x] for x in sides['R'])<=sum(W[x] for x in sides['L'])) != (rnd.random()<0.25) else 'L'].append(r)
    sides={k:[r for r in v] for k,v in sides.items()}
# 칩 바로 옆 — 쪽마다 위로만 자라는 가지(칩 가운데 줄) 하나 · 아래로만 자라는 가지(한 줄 아래) 하나
plan=[]
if SEED is not None and '--hug' in sys.argv:
    HUG=['c_pow','w_hub','e_val','d_n']   # 처음부터 보이는 뿌리 — 칩 바로 옆에 고정
    hug=HUG[:]; rnd.shuffle(hug); free=[r for r in kids['R'] if r not in HUG]; rnd.shuffle(free)
    plan=[('R',hug[0],-1),('R',hug[1],1),('L',hug[2],-1),('L',hug[3],1)]+[(rnd.choice('RL'),r,0) for r in free]
else:
    plan=[(sd,r,0) for sd,lst in sides.items() for r in lst]
# 변환: 로컬 (x 자람 방향, y 옆) → 세계
def tf(side,x,y):
    if side=='R': return (x,y)
    if side=='L': return (-x,y)
    if side=='U': return (y,-x)
    if side=='D': return (y,x)
G={}; P={}; DIR={}; conn=set()
chip={(x,y) for x in (-1,0,1) for y in (-1,0,1)}
for side,r,only in plan:
    if True:
        sc,sp,sk=layout_cache(r, only)
        best=None
        for k in range(0,400):
            for sgn in ((0,) if k==0 else (only,) if only else ((-1,1) if SEED is None or rnd.random()<0.5 else (1,-1))):
                oy=sgn*k; base=2
                pts=[tf(side,x+base,y+oy) for (x,y) in sc]; ks=[tf(side,x+base,y+oy) for (x,y) in sk]
                lane=[tf(side,1,q) for q in (range(0,oy+(1 if oy>0 else -1),1 if oy>0 else -1) if oy else [])]
                if all(p not in G and p not in chip and p not in conn for p in pts) and all(p not in G for p in ks) and all(l not in G for l in lane):
                    best=oy; [conn.add(l) for l in lane]; break
            if best is not None: break
        if best is None: print("ROOTFAIL",side,r,len(sc)); raise SystemExit
        oy=best
        for (x,y),v in sc.items(): G[tf(side,x+base,y+oy)]=v
        for (x,y) in sk: conn.add(tf(side,x+base,y+oy))
        for k2,(x,y) in sp.items():
            P[k2]=tf(side,x+base,y+oy); DIR[k2]={'R':(1,0),'L':(-1,0),'U':(0,-1),'D':(0,1)}[side]
assert len(G)==sum(T(i) for i in ids),(len(G),sum(T(i) for i in ids))
xs=[c[0] for c in G]; ys=[c[1] for c in G]
depth={}
def dep(i):
    if i in depth: return depth[i]
    pr=lay[i]['par']; depth[i]=0 if pr=='R' or pr not in lay else dep(pr)+1; return depth[i]
cost=0
for (x,y),(i,j) in G.items(): cost+=(abs(x)+abs(y))*0.55**(dep(i)+j*0.5)
early=sum((abs(P[i][0])+abs(P[i][1]))/(1+(15 if i.startswith('p_') else costv.get(i,50))/15)**0.5*(1 if dep(i)==0 else 0.6 if dep(i)==1 else 0.3) for i in ids if dep(i)<=2)   # 초반 칸 — 싼 칸 · 얕은 칸일수록 무겁게   # 초반에 보이는 칸 — 뿌리 첫 칸 + 그다음 첫 칸
def anc(i):
    pr=lay[i]['par']
    if pr=='R' or pr not in P: return (0,0)
    x,y=P[pr]; dx,dy=DIR[pr]; t=max(0,min(lay[i]['tile'],T(pr))-1); return (x+dx*t,y+dy*t)
cheap=[i for i in ids if not i.startswith('p_') and costv.get(i,1e9)<2500]
near=sum(abs(P[i][0])+abs(P[i][1]) for i in cheap)/max(1,len(cheap)); wl=sum(abs(P[i][0]-anc(i)[0])+abs(P[i][1]-anc(i)[1]) for i in cheap)/max(1,len(cheap))   # 🆕 11-05 「스킬이 너무 멀다」 — 싼 칸의 칩 거리 · 선 길이
if QUIET: print('EARLY %.1f COST %.2f NEAR %.2f WIRE %.2f seed %s box %d %d'%(early,cost,near,wl,SEED,max(xs)-min(xs),max(ys)-min(ys))); raise SystemExit
print('x',min(xs),max(xs),'y',min(ys),max(ys),'cells',len(G),'cost %.2f'%cost,'early %.1f'%early)
json.dump({i:[P[i][0],P[i][1],DIR[i][0],DIR[i][1]] for i in ids},open(OUT+'pcb2.json','w'))
col={'claw':(255,195,90),'drone':(120,220,160),'bh':(180,130,255),'eco':(255,220,110),'route':(120,190,255),'arm':(255,120,100),'hull':(170,180,195),'cross':(230,230,230),'?':(150,150,150)}
mx=max(-min(xs),max(xs))+2; my=max(-min(ys),max(ys))+2
k=min(1800/(2*mx),1000/(2*my)); Wd=int(k*2*mx)+20; H=int(k*2*my)+20
im=Image.new('RGB',(Wd,H),(9,28,24)); d=ImageDraw.Draw(im)
Q=lambda p:(Wd/2+p[0]*k,H/2+p[1]*k)
TR=(196,150,62); w=max(2,int(k*0.12))
def tile(i,j): x,y=P[i]; dx,dy=DIR[i]; return (x+dx*j,y+dy*j)
for i in ids:
    for j in range(1,T(i)): d.line([Q(tile(i,j-1)),Q(tile(i,j))],fill=TR,width=w)
    pr=lay[i]['par']
    if pr=='R':
        a=(0,0); b=P[i]; dx,dy=DIR[i]
        e=(b[0]-dx,b[1]-dy)
        pts=[a,(e[0],a[1]) if dx else (a[0],e[1]),e,b] if (dx and e[1]!=0) or (dy and e[0]!=0) else [a,b]
    else:
        a=tile(pr,max(0,min(lay[i]['tile'],T(pr))-1)); b=P[i]
        pts=[a,b] if a[0]==b[0] or a[1]==b[1] else [a,(a[0],b[1]),b]
    d.line([Q(p) for p in pts],fill=TR,width=w)
r=k*0.38
for c,(i,j) in G.items():
    x,y=Q(c); co=col.get(br(i),(150,150,150))
    d.rectangle([x-r,y-r,x+r,y+r],fill=(12,20,26),outline=co,width=max(2,int(k*0.1)))
    d.rectangle([x-r*0.4,y-r*0.4,x+r*0.4,y+r*0.4],fill=co)
cs=k*1.4; cx,cy=Wd/2,H/2
d.rectangle([cx-cs,cy-cs,cx+cs,cy+cs],fill=(24,28,34),outline=(210,215,225),width=3)
im.save(OUT+'pcb2.png'); print(im.size)

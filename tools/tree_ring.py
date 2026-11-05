# 정비고 트리 나이테 배치 (11-06 사장님 「행성마다 점점 확장되는 느낌」 A안) — 행성 구역 순서로 칩 바깥으로
#   ・싼 칸부터 칩 가까이 · 칸은 부모 칸 옆에
#   ・가지마다 칩 둘레 부채꼴 방향을 정해 그쪽으로 — 가지끼리 안 섞이게
#   ・선은 게임과 같게: 세로 먼저 꺾고, 그 길에 칸이 있으면 가로 먼저
#   ・다른 가지 칸에 옆으로 붙으면 벌점 · 막히면 선이 칸 밑을 지나가게(큰 벌점)
#   실행: python tools/tree_compact2.py [시도 수]        → tools/tree_out/compact2.png
#         python tools/tree_compact2.py [시도 수] apply  → Data.cs TreeSpot 의 x y dx dy 를 바꾼다
import re, sys, collections, math, random, os
from PIL import Image, ImageDraw
R = os.environ.get('TREE_DATA', 'C:/Make_Game/SalvageRun/game/Assets/_Project/Scripts/Orbit/Sim/')   # 실험할 땐 복사본 폴더
OUT = 'C:/Make_Game/SalvageRun/tools/tree_out/'
src = open(R + 'SweepSim.Data.cs', encoding='utf-8').read()
spot_re = re.compile(r'\{ "(\w+)", new TreeSpot \{ par = "(\w+)", tile = (\d+), x = (-?\d+), y = (-?\d+), dx = (-?\d+), dy = (-?\d+) \} \}')
lay = {m.group(1): dict(par=m.group(2), tile=int(m.group(3))) for m in spot_re.finditer(src)}
maxv, costv, brv = {}, {}, {}
for m in re.finditer(r'N\("(\w+)",\s*"(\w+)",[^\n]*?(new\[\]\s*\{[^}]*\}|new string\[0\])\s*,\s*(\d+)\s*,\s*([^,]+),\s*([^,]+),\s*(\d+)\s*,', src):
    brv[m.group(1)] = m.group(2); maxv[m.group(1)] = int(m.group(7)); costv[m.group(1)] = float(m.group(5))
T = lambda i: min(maxv.get(i, 1), 5)
RET = lambda i: i in ('e_quest', 'b_manual', 'f_perma', 'q_lazy', 'q_front') or i.startswith('w_clus')
ids = [i for i in lay if not RET(i)]
for k_, i in enumerate(lay):
    if i.startswith('p_'): costv[i] = 400 + 5 * k_   # 🛰 항로 칸은 관문을 부숴야 — 바깥쪽
isroot = lambda i: lay[i]['par'] == 'R' or lay[i]['par'] not in lay
ZONE = {l.split()[0]: int(l.split()[1]) for l in open(OUT + 'zones.txt', encoding='utf-8') if l.strip()}   # 게임에서 뽑은 칸별 구역
zoneT = collections.Counter(ZONE[i] * 1 for i in ids for _ in range(T(i))); DENS = float(os.environ.get('DENS', '2.3')); ASP = 1.5
RIN, ROUT, cum = {}, {}, 0
for z in sorted(zoneT):
    RIN[z] = math.sqrt(cum * DENS / (math.pi * ASP)) + (2.2 if cum else 0); cum += zoneT[z]; ROUT[z] = math.sqrt(cum * DENS / (math.pi * ASP)) + 2.2
RR = lambda c: math.hypot(c[0] / ASP, c[1])
def band(c, z):
    r = RR(c); return max(0.0, RIN[z] - r) * 1.6 + max(0.0, r - ROUT[z])
kidsOf = collections.defaultdict(list)
for i in ids:
    if not isroot(i): kidsOf[lay[i]['par']].append(i)
def rootOf(i):
    while not isroot(i): i = lay[i]['par']
    return i
memo = {}
def eff(i):
    if i in memo: return memo[i]
    e = costv.get(i, 1000)
    if not isroot(i): e = max(e, eff(lay[i]['par']) * 1.05)
    memo[i] = e; return e
def depth(i): return 0 if isroot(i) else depth(lay[i]['par']) + 1
D4 = [(1, 0), (-1, 0), (0, 1), (0, -1)]
CHIP = {(x, y) for x in (-1, 0, 1) for y in (-1, 0, 1)}

def run(seed, jit):
    rng = random.Random(seed)
    used = {c: 'chip' for c in CHIP}; wire = {(sx, y) for sx in (-1, 1) for y in range(-40, 41) if abs(y) > 1}; pos, dirs = {}, {}; cross = [0]   # 칩 양옆 세로줄은 뿌리 선 길
    # 부채꼴 — 뿌리(가지)마다 칸 수만큼 각도를 나눠 준다. 순서는 씨앗마다 섞는다
    roots = [i for i in ids if isroot(i)]
    size = collections.Counter(rootOf(i) for i in ids for _ in range(T(i)))
    order_r = roots[:]; rng.shuffle(order_r)
    tot = sum(size[r] for r in roots); a0 = rng.random() * 2 * math.pi; sector = {}
    for r in order_r:
        w = 2 * math.pi * size[r] / tot; sector[r] = (a0 + w / 2, w / 2); a0 += w
    def ang_pen(c, r):
        if c == (0, 0): return 0
        ca, hw = sector[r]; d = abs((math.atan2(c[1], c[0]) - ca + math.pi) % (2 * math.pi) - math.pi)
        return max(0.0, d - hw) * math.hypot(*c)
    def tc(i, j): x, y = pos[i]; dx, dy = dirs[i]; return (x + dx * (j - 1), y + dy * (j - 1))
    def is_tile(c): return c in used and used[c] != 'chip'
    def groute(a, b):
        """게임 WirePath — 중간 칸(끝 제외)과 쓴 꺾임"""
        if a[0] == b[0]:
            st = 1 if b[1] > a[1] else -1; return [(a[0], y) for y in range(a[1] + st, b[1], st)]
        if a[1] == b[1]:
            st = 1 if b[0] > a[0] else -1; return [(x, a[1]) for x in range(a[0] + st, b[0], st)]
        sy = 1 if b[1] > a[1] else -1; sx = 1 if b[0] > a[0] else -1
        v = [(a[0], y) for y in range(a[1] + sy, b[1] + sy, sy)] + [(x, b[1]) for x in range(a[0] + sx, b[0], sx)]
        if not any(is_tile(c) for c in v): return v
        return [(x, a[1]) for x in range(a[0] + sx, b[0] + sx, sx)] + [(b[0], y) for y in range(a[1] + sy, b[1], sy)]
    def rroute(b):   # 뿌리 선: (0,0) → (sx,0) → (sx,b.y) → b
        sx = 1 if b[0] >= 0 else -1; cs = []
        if b[1] != 0:
            st = 1 if b[1] > 0 else -1; cs += [(sx, y) for y in range(st, b[1] + st, st)]
        st = 1 if b[0] > sx else -1
        cs += [(x, b[1]) for x in range(sx + st, b[0], st)] if b[0] != sx else []
        return [c for c in cs if c not in CHIP and c != b]
    def place(i):
        n = T(i); r = rootOf(i); best = None
        if isroot(i):
            for side in (1, -1):
                for sy in range(-30, 31):
                    s = (2 * side, sy); d = (side, 0)
                    cells = [(s[0] + d[0] * j, s[1]) for j in range(n)]
                    if any(c in used or c in wire for c in cells): continue
                    rt = rroute(s)
                    if any(is_tile(c) for c in rt): continue
                    sc = abs(sy) * 1 + sum(ang_pen(c, r) for c in cells) * 1 + sum(band(c, ZONE[i]) for c in cells) * 12
                    if best is None or sc < best[0]: best = (sc, s, d, rt, cells, 0)
        else:
            p = lay[i]['par']; a = tc(p, max(1, min(lay[i]['tile'], T(p))))
            for rad in range(1, 45):
                for sx in range(-rad, rad + 1):
                    for sy in ((-(rad - abs(sx)), rad - abs(sx)) if rad - abs(sx) else (0,)):
                        s = (a[0] + sx, a[1] + sy)
                        for d in D4:
                            cells = [(s[0] + d[0] * j, s[1] + d[1] * j) for j in range(n)]
                            if any(c in used or c in wire for c in cells): continue
                            rt = groute(a, s)
                            cr = sum(1 for c in rt if is_tile(c) or c in cells)
                            foreign = sum(1 for c in cells for dd in D4 if is_tile((c[0] + dd[0], c[1] + dd[1])) and (c[0] + dd[0], c[1] + dd[1]) != a and rootOf(used[(c[0] + dd[0], c[1] + dd[1])]) != r)
                            need = set(max(1, min(lay[c]['tile'], n)) for c in kidsOf[i]); cs = set(cells) | set(rt)
                            blocked = sum(1 for t in need if not any((cells[t - 1][0] + dd[0], cells[t - 1][1] + dd[1]) not in used and (cells[t - 1][0] + dd[0], cells[t - 1][1] + dd[1]) not in cs for dd in D4))
                            sc = blocked * 40 + rad * 2.2 + len(rt) * 1.5 + sum(band(c, ZONE[i]) for c in cells) / n * 14 + sum(RR(c) for c in cells) / n * 0.5 + sum(ang_pen(c, r) for c in cells) / n * 1.5 + foreign * 2.5 + cr * 250 + rng.random() * jit
                            if best is None or sc < best[0]: best = (sc, s, d, rt, cells, cr)
                if best and best[5] == 0 and best[0] < (rad + 1) * 3 + 4: break
        if best is None: raise RuntimeError(i)
        _, s, d, rt, cells, cr = best
        cross[0] += cr
        pos[i] = s; dirs[i] = d
        for c in cells: used[c] = i
        for c in rt:
            if not is_tile(c): wire.add(c)
        for ti in sorted(set(max(1, min(lay[ch]['tile'], n)) for ch in kidsOf[i])):   # 자식이 붙는 칸마다 출구 한 칸 (자식들이 나눠 쓴다)
            t = cells[ti - 1]
            if any((t[0] + dd[0], t[1] + dd[1]) in wire for dd in D4): continue
            for dd in sorted(D4, key=lambda dd: -math.hypot(t[0] + dd[0], t[1] + dd[1])):
                q = (t[0] + dd[0], t[1] + dd[1]); q2 = (t[0] + 2 * dd[0], t[1] + 2 * dd[1])
                if q not in used and q not in wire:
                    wire.add(q)
                    if EXIT2 and q2 not in used and len(kidsOf[i]) >= 1: wire.add(q2)   # 출구 너머 한 칸도 (막혀서 선이 칸 밑으로 가지 않게)
                    break
    MODE = MODES[seed % len(MODES)]
    if MODE == 'dfs':   # 한 칸을 놓으면 그 자식들을 바로 — 부모 둘레를 남이 먼저 채우지 않게
        def go(i):
            place(i)
            for c in sorted(kidsOf[i], key=lambda c: eff(c) * (1 + jit * 0.05 * rng.random())): go(c)
        for r in sorted([i for i in ids if isroot(i)], key=eff): place(r)
        for r in sorted([i for i in ids if isroot(i)], key=eff):
            for c in sorted(kidsOf[r], key=lambda c: eff(c) * (1 + jit * 0.05 * rng.random())): go(c)
    else:
        order = sorted(ids, key=lambda i: (ZONE[i], 0 if isroot(i) else 1, eff(i) * (1 + jit * 0.05 * rng.random()), depth(i)))   # 구역 순서 — 지구부터 바깥으로
        done = set()
        while len(done) < len(ids):
            for i in order:
                if i in done or (not isroot(i) and lay[i]['par'] not in done): continue
                stack = [i]
                while stack:   # 자식이 셋 이상인 칸(무기고 같은 갈림길)은 자식들을 곧바로 — 둘레를 먼저 잡는다
                    j = stack.pop(0)
                    if j in done: continue
                    place(j); done.add(j)
                    if len(kidsOf[j]) >= FAN: stack += sorted([q for q in kidsOf[j] if ZONE[q] == ZONE[j]], key=eff)
                break
    near = sum(band(c, ZONE[i]) for i in ids for c in [tc(i, j) for j in range(1, T(i) + 1)]) / len(used)
    foreign = 0
    for c, i in used.items():
        if i == 'chip': continue
        for dd in D4:
            q = (c[0] + dd[0], c[1] + dd[1])
            if q in used and used[q] != 'chip' and used[q] != i and rootOf(used[q]) != rootOf(i): foreign += 1
    return dict(near=near, cross=cross[0], foreign=foreign // 2, used=used, wire=wire, pos=pos, dirs=dirs, tc=tc, seed=seed)

MODES = ['cost']
EXIT2 = 'exit2' in sys.argv
FAN = int(next((a[4:] for a in sys.argv if a.startswith('fan=')), '3'))
N = int(sys.argv[1]) if len(sys.argv) > 1 and sys.argv[1].isdigit() else 40
best = None
for seed in range(N):
    try: res = run(seed, 3.0 if seed else 0.0)
    except RuntimeError as e: print('seed', seed, 'fail', e); continue
    sc = res['near'] * 40 + res['cross'] * 3 + res['foreign'] * 0.1
    print('seed %d NEAR %.2f CROSS %d FOREIGN %d  → %.1f' % (seed, res['near'], res['cross'], res['foreign'], sc))
    if best is None or sc < best[0]: best = (sc, res)
res = best[1]; used, pos, dirs, tc = res['used'], res['pos'], res['dirs'], res['tc']
xs = [c[0] for c in used]; ys = [c[1] for c in used]
print('BEST seed %d NEAR %.2f CROSS %d FOREIGN %d box %d x %d' % (res['seed'], res['near'], res['cross'], res['foreign'], max(xs) - min(xs) + 1, max(ys) - min(ys) + 1))

cellset = {c for c, v in used.items() if v != 'chip'}
ZCOL = [(120,210,255),(150,235,170),(255,205,110),(255,140,110),(205,150,255),(255,120,190),(230,230,230)]
def wires(i):
    if isroot(i):
        b = pos[i]; sx = 1 if b[0] >= 0 else -1; return [(0, 0), (sx, 0), (sx, b[1]), b]
    p = lay[i]['par']; a = tc(p, max(1, min(lay[i]['tile'], T(p)))); b = pos[i]
    if a[0] == b[0] or a[1] == b[1]: return [a, b]
    sy = 1 if b[1] > a[1] else -1; sx = 1 if b[0] > a[0] else -1
    vb = any((a[0], y) in cellset for y in range(a[1] + sy, b[1] + sy, sy)) or any((x, b[1]) in cellset for x in range(a[0] + sx, b[0], sx))
    return [a, (b[0], a[1]), b] if vb else [a, (a[0], b[1]), b]
mx = max(-min(xs), max(xs)) + 3; my = max(-min(ys), max(ys)) + 3; k = 11
PW, PH = int(2 * mx * k), int(2 * my * k); STAGES = [0, 1, 2, 5]; names = ['지구', '달까지', '화성까지', '토성까지(거의 전부)']
sheet = Image.new('RGB', (PW * 2 + 10, PH * 2 + 10), (40, 40, 50))
for si, zmax in enumerate(STAGES):
    im = Image.new('RGB', (PW, PH), (8, 14, 24)); dr = ImageDraw.Draw(im); Q = lambda c: (PW / 2 + c[0] * k, PH / 2 + c[1] * k)
    vis = [i for i in ids if ZONE[i] <= zmax]
    vc = [tc(i, j) for i in vis for j in range(1, T(i) + 1)]
    rx = max(abs(c[0]) for c in vc) + 1.6; ry = max(abs(c[1]) for c in vc) + 1.6
    dr.rectangle([Q((-rx, -ry)), Q((rx, ry))], fill=(14, 32, 54), outline=(70, 120, 170))
    for i in vis:
        dr.line([Q(c) for c in wires(i)], fill=(150, 120, 60), width=1)
        for j in range(2, T(i) + 1): dr.line([Q(tc(i, j - 1)), Q(tc(i, j))], fill=(150, 120, 60), width=1)
    dr.rectangle([Q((-1.4, -1.4)), Q((1.4, 1.4))], fill=(90, 75, 40))
    for i in vis:
        c0 = ZCOL[min(ZONE[i], 6)]
        for j in range(1, T(i) + 1):
            c = Q(tc(i, j)); rr = k * 0.38; dr.rectangle([c[0] - rr, c[1] - rr, c[0] + rr, c[1] + rr], fill=c0)
    sheet.paste(im, ((si % 2) * (PW + 10), (si // 2) * (PH + 10)))
    print(names[si], 'tiles', len(vc), 'box %.0fx%.0f' % (rx * 2, ry * 2))
sheet.save(os.environ.get('RING_PNG', OUT + 'ring.png')); print(sheet.size)

if 'apply' in sys.argv:
    extra = {}
    for kk, i in enumerate([i for i in lay if RET(i)]): extra[i] = ((300 + kk * 6, 300), (1, 0))   # 뺀 칸 — 안 그린다 · 멀리
    def sub(m):
        i = m.group(1)
        if i in pos: (x, y), (dx, dy) = pos[i], dirs[i]
        elif i in extra: (x, y), (dx, dy) = extra[i]
        else: return m.group(0)
        return '{ "%s", new TreeSpot { par = "%s", tile = %s, x = %d, y = %d, dx = %d, dy = %d } }' % (i, m.group(2), m.group(3), x, y, dx, dy)
    open(R + 'SweepSim.Data.cs', 'w', encoding='utf-8').write(spot_re.sub(sub, src)); print('applied')

# 정비고 트리 좌우 대칭 배치 (11-06 사장님 「스킬트리 좌우 대칭」)
#   ・가운데 세로축: 위 = 연사 장치 · 무기고 · 가운데 무기 한 줄 / 아래 = 항로 (행성이 칩에서 멀어진다)
#   ・왼쪽 · 오른쪽 칸을 짝지어(같은 구역 · 비슷한 크기) 오른쪽 반만 놓고 왼쪽은 거울로
#   ・짝 없는 칸은 반대쪽 짝 없는 칸과 맞춘다 — 그 칸은 부모가 바뀐다 (Data.cs 의 par 도 함께 고침)
#   실행: python tools/tree_sym.py [시도 수]        → tools/tree_out/sym.png
#         python tools/tree_sym.py [시도 수] apply  → Data.cs 를 바꾼다
import re, sys, collections, math, random, os
from PIL import Image, ImageDraw
sys.stdout.reconfigure(encoding='utf-8')
R = os.environ.get('TREE_DATA', 'C:/Make_Game/SalvageRun/game/Assets/_Project/Scripts/Orbit/Sim/')
OUT = 'C:/Make_Game/SalvageRun/tools/tree_out/'
src = open(R + 'SweepSim.Data.cs', encoding='utf-8').read()
spot_re = re.compile(r'\{ "(\w+)", new TreeSpot \{ par = "(\w+)", tile = (\d+), x = (-?\d+), y = (-?\d+), dx = (-?\d+), dy = (-?\d+) \} \}')
lay = {m[1]: dict(par=m[2], tile=int(m[3])) for m in spot_re.finditer(src)}
node_re = re.compile(r'N\("(\w+)",\s*"(\w+)",[^\n]*?(new\[\]\s*\{[^}]*\}|new string\[0\])\s*,\s*(\d+)\s*,\s*([^,]+),\s*([^,]+),\s*(\d+)\s*,')
maxv, pars, cost = {}, {}, {}
for m in node_re.finditer(src):
    maxv[m[1]] = int(m[7]); pars[m[1]] = re.findall(r'"(\w+)"', m[3]); cost[m[1]] = float(m[5])
T = lambda i: min(maxv.get(i, 1), 5)
RET = lambda i: i in ('e_quest', 'b_manual', 'f_perma', 'q_lazy', 'q_front') or i.startswith('w_clus')
ids = [i for i in lay if not RET(i)]
ZONE = {l.split()[0]: int(l.split()[1]) for l in open(OUT + 'zones.txt', encoding='utf-8') if l.strip()}
for k_, i in enumerate(lay):
    if i.startswith('p_'): cost[i] = 400 + 5 * k_

# ── 구조 손질: 처음 고르는 두 줄 · 드론은 연료 줄 밑 · 양쪽을 가로지르던 보조 선 빼기
parent = {i: lay[i]['par'] for i in ids}; tile = {i: lay[i]['tile'] for i in ids}
parent['c_rate'] = 'R'; parent['d_n'] = 'c_fuel'; tile['d_n'] = 1
newpars = {'c_rate': [], 'c_fuel': [], 'd_n': ['c_fuel'], 'c_magnet': ['c_rad']}
LEFT_ROOT, RIGHT_ROOT = ['c_pow', 'e_val'], ['c_fuel', 'b_n']
AXIS_UP = ['c_rate', 'w_hub', 'w_rail', 'w_rail_u', 'w_rail_a', 'w_rail_e', 'w_rail_x']
AXIS_DOWN = ['p_moon', 'p_mars', 'p_jup', 'p_sat', 'p_ura', 'p_nep', 'p_kui', 'p_oort', 'p_helio', 'p_inter']
AXIS = set(AXIS_UP) | set(AXIS_DOWN)
kids = collections.defaultdict(list)
for i in ids: kids[parent[i]].append(i)
def size(i): return T(i) + sum(size(c) for c in kids[i])

# ── 짝 맞추기
class U:  # 칸 묶음 — a 왼쪽 · b 오른쪽 (없으면 한쪽만)
    def __init__(s, a, b, par): s.a, s.b, s.par, s.kids = a, b, par, []
    def T(s): return max(T(s.a) if s.a else 0, T(s.b) if s.b else 0)
    def zone(s): return min(ZONE[x] for x in (s.a, s.b) if x)
    def cost(s): return min(cost.get(x, 1000) for x in (s.a, s.b) if x)
solosL, solosR, moved = [], [], []
def align(u):
    ka = [c for c in kids[u.a] if c not in AXIS] if u.a else []
    kb = [c for c in kids[u.b] if c not in AXIS] if u.b else []
    ka.sort(key=lambda c: (ZONE[c], -size(c))); kb.sort(key=lambda c: (ZONE[c], -size(c)))
    for c in ka:
        cand = [d for d in kb if ZONE[d] == ZONE[c]]
        if not cand: solosL.append((c, u)); continue
        d = min(cand, key=lambda d: abs(size(d) - size(c)) + 3 * abs(T(d) - T(c)))
        kb.remove(d); v = U(c, d, u); u.kids.append(v); align(v)
    for d in kb: solosR.append((d, u))
def pair_axis(u, node):
    ks = sorted([c for c in kids[node] if c not in AXIS], key=lambda c: (ZONE[c], -size(c)))
    while len(ks) >= 2:
        c = ks.pop(0); d = min((x for x in ks), key=lambda d: 50 * abs(ZONE[d] - ZONE[c]) + abs(size(d) - size(c)) + 3 * abs(T(d) - T(c))); ks.remove(d)
        v = U(c, d, u); u.kids.append(v); align(v)
    for c in ks: solosR.append((c, u))
seedL, seedR = LEFT_ROOT, RIGHT_ROOT
top = U(None, None, None); roots = []
for a, b in zip(seedL, seedR):
    u = U(a, b, None); roots.append(u); align(u)
axis_units = {}
for x in AXIS_UP + AXIS_DOWN:
    u = U(x, x, None); axis_units[x] = u; pair_axis(u, x)
# 짝 없는 칸끼리 — 왼쪽 X 와 오른쪽 Y 를 맞추고, Y 를 X 부모의 짝 밑으로 옮긴다
def attach(x, ux, y, uy, other):
    # x 는 제자리 · y 를 x 부모의 짝(other) 밑으로
    if solosL.count((x, ux)): solosL.remove((x, ux))
    if solosR.count((x, ux)): solosR.remove((x, ux))
    if solosL.count((y, uy)): solosL.remove((y, uy))
    if solosR.count((y, uy)): solosR.remove((y, uy))
    moved.append(y); parent[y] = other; tile[y] = 1; newpars[y] = [other] + [p for p in pars[y] if p != lay[y]['par'] and p != other]
for tol in (0, 1, 2, 3, 99):   # 왼쪽 짝 없음 ↔ 오른쪽 짝 없음 — 구역 차이를 조금씩 풀어 준다
    changed = True
    while changed:
        changed = False
        for (x, ux) in list(solosL):
            best = None
            for (y, uy) in solosR:
                if abs(ZONE[y] - ZONE[x]) > tol or (ux.b and ZONE[ux.b] > ZONE[y]) or not ux.b: continue
                sc = abs(size(x) - size(y)) + 6 * abs(T(x) - T(y)) + 20 * abs(ZONE[x] - ZONE[y])
                if best is None or sc < best[0]: best = (sc, y, uy)
            if best is None: continue
            _, y, uy = best; attach(x, ux, y, uy, ux.b)
            v = U(x, y, ux); ux.kids.append(v); align(v); changed = True; break
    for side in (solosL, solosR):   # 같은 쪽끼리 — 하나를 건너편으로 보낸다
        changed = True
        while changed:
            changed = False
            for (x, ux) in sorted(side, key=lambda q: -size(q[0])):
                other = ux.b if side is solosL else ux.a
                if not other: continue
                cand = [(y, uy) for (y, uy) in side if y != x and abs(ZONE[y] - ZONE[x]) <= tol and ZONE[other] <= ZONE[y]]
                if not cand: continue
                y, uy = min(cand, key=lambda q: abs(size(q[0]) - size(x)) + 6 * abs(T(q[0]) - T(x)))
                attach(x, ux, y, uy, other)
                v = U(x, y, ux) if side is solosL else U(y, x, ux)
                ux.kids.append(v); align(v); changed = True; break
for (x, ux) in solosL: v = U(x, None, ux); ux.kids.append(v); align(v)
for (y, uy) in solosR: v = U(None, y, uy); uy.kids.append(v); align(v)
print('짝', 'moved', moved, 'left solo', [x for x, _ in solosL], 'right solo', [y for y, _ in solosR])

all_units = []
def walk(u):
    all_units.append(u)
    for k in u.kids: walk(k)
for u in roots: walk(u)
for x in AXIS_UP + AXIS_DOWN:
    for k in axis_units[x].kids: walk(k)
def parT(u):
    if u.par is None: return 1
    ts = [T(x) for x in (u.par.a, u.par.b) if x]; return min(ts)
def wanted_tile(u):
    t = 99
    for x in (u.a, u.b):
        if x: t = min(t, tile[x])
    return max(1, min(t, parT(u)))

# ── 구역 띠 (타원)
ASP = 1.5; DENS = float(os.environ.get('DENS', '1.5'))
zoneT = collections.Counter(u.zone() for u in all_units for _ in range(u.T() * 2))
RIN, ROUT, cum = {}, {}, 0
for z in sorted(zoneT):
    RIN[z] = math.sqrt(cum * DENS / (math.pi * ASP)) + (2.2 if cum else 0); cum += zoneT[z]; ROUT[z] = math.sqrt(cum * DENS / (math.pi * ASP)) + 2.2
for z in range(0, 13):
    if z not in RIN: RIN[z] = RIN.get(z - 1, 0); ROUT[z] = ROUT.get(z - 1, 3)
RR = lambda c: math.hypot(c[0] / ASP, c[1])
def band(c, z):
    r = RR(c); return max(0.0, RIN[z] - r) * 1.6 + max(0.0, r - ROUT[z])
D4 = [(1, 0), (-1, 0), (0, 1), (0, -1)]

def run(seed):
    rng = random.Random(seed)
    used, wire, pos, dirs = {}, set(), {}, {}; cross = [0]
    for y in range(-60, 61):
        for x in (0, 1): wire.add((x, y))   # 축 · 칩 옆 세로줄은 비운다
    def tc(u, j): s, d = pos[u], dirs[u]; return (s[0] + d[0] * (j - 1), s[1] + d[1] * (j - 1))
    def groute(a, b):
        if a[0] == b[0]:
            st = 1 if b[1] > a[1] else -1; return [(a[0], y) for y in range(a[1] + st, b[1], st)]
        if a[1] == b[1]:
            st = 1 if b[0] > a[0] else -1; return [(x, a[1]) for x in range(a[0] + st, b[0], st)]
        sy = 1 if b[1] > a[1] else -1; sx = 1 if b[0] > a[0] else -1
        v = [(a[0], y) for y in range(a[1] + sy, b[1] + sy, sy)] + [(x, b[1]) for x in range(a[0] + sx, b[0], sx)]
        if not any(c in used for c in v): return v
        return [(x, a[1]) for x in range(a[0] + sx, b[0] + sx, sx)] + [(b[0], y) for y in range(a[1] + sy, b[1], sy)]
    # 축 위치
    axis_pos = {}
    y = 2
    for x in AXIS_UP:
        axis_pos[x] = (0, y); y += T(x)
    y = -2
    for x in AXIS_DOWN:
        axis_pos[x] = (0, y); y -= T(x)
    def anchor(u):
        p = u.par
        if p.a in AXIS and p.a == p.b: return axis_pos[p.a]
        return tc(p, wanted_tile(u))
    def place(u):
        n = u.T(); best = None; z = u.zone()
        if u.par is None:
            for sy in range(-25, 26):
                s = (2, sy); cells = [(2 + j, sy) for j in range(n)]
                if any(c in used or c in wire for c in cells): continue
                sc = abs(sy) + sum(band(c, z) for c in cells) * 12
                if best is None or sc < best[0]: best = (sc, s, (1, 0), [], cells, 0)
        else:
            a = anchor(u)
            for rad in range(1, 40):
                for sx in range(-rad, rad + 1):
                    for sy in ((-(rad - abs(sx)), rad - abs(sx)) if rad - abs(sx) else (0,)):
                        s = (a[0] + sx, a[1] + sy)
                        if s[0] < 2: continue
                        for d in D4:
                            cells = [(s[0] + d[0] * j, s[1] + d[1] * j) for j in range(n)]
                            if any(c[0] < 2 or c in used or c in wire for c in cells): continue
                            rt = groute(a, s)
                            cr = sum(1 for c in rt if c in used or c in cells)
                            sc = (0 if s[0] == a[0] or s[1] == a[1] else 14) + cr * 30 + rad * 2.2 + len(rt) * 1.5 + sum(band(c, z) for c in cells) / n * 14 + sum(RR(c) for c in cells) / n * 0.5 + rng.random() * 0.6
                            if best is None or sc < best[0]: best = (sc, s, d, rt, cells, cr)
                if best and best[5] == 0 and best[0] < (rad + 1) * 3 + 4: break
        if best is None: raise RuntimeError(str(u.a or u.b))
        _, s, d, rt, cells, cr = best
        cross[0] += cr; pos[u] = s; dirs[u] = d
        for c in cells: used[c] = u
        for c in rt:
            if c not in used and c[0] >= 2: wire.add(c)
    order = sorted(all_units, key=lambda u: (u.zone(), u.cost() * (1 + 0.15 * rng.random())))
    done = set()
    while len(done) < len(order):
        for u in order:
            if u in done: continue
            if u.par is not None and u.par not in done and not (u.par.a in AXIS and u.par.a == u.par.b): continue
            place(u); done.add(u); break
    near = sum(band(c, v.zone()) for c, v in used.items()) / max(1, len(used))
    # 다 놓은 뒤 게임 규칙으로 선이 남의 칸을 지나는지 센다 (오른쪽 반)
    final = set(c for c in used)
    def over(a, b):
        if a[0] == b[0] or a[1] == b[1]: pts = [a, b]
        else:
            sy = 1 if b[1] > a[1] else -1; sx = 1 if b[0] > a[0] else -1
            blocked = any((a[0], y) in final for y in range(a[1] + sy, b[1] + sy, sy)) or any((x, b[1]) in final for x in range(a[0] + sx, b[0], sx))
            pts = [a, (b[0], a[1]) if blocked else (a[0], b[1]), b]
        n = 0
        for p, q in zip(pts, pts[1:]):
            dx = (q[0] > p[0]) - (q[0] < p[0]); dy = (q[1] > p[1]) - (q[1] < p[1]); c = p
            while c != q:
                c = (c[0] + dx, c[1] + dy)
                if c != b and c in final: n += 1
        return n
    cross[0] = sum(over(anchor(u), pos[u]) for u in all_units if u.par is not None)
    return dict(near=near, cross=cross[0], pos=pos, dirs=dirs, axis_pos=axis_pos, used=used, seed=seed)

N = int(sys.argv[1]) if len(sys.argv) > 1 and sys.argv[1].isdigit() else 12
best = None
for seed in range(N):
    try: res = run(seed)
    except RuntimeError as e: print('seed', seed, 'fail', e); continue
    sc = res['near'] * 40 + res['cross'] * 4
    pass
    if best is None or sc < best[0]: best = (sc, res)
res = best[1]; pos, dirs, axis_pos = res['pos'], res['dirs'], res['axis_pos']

# 칸별 자리
spot = {}
for x in AXIS_UP: spot[x] = (axis_pos[x], (0, 1))
for x in AXIS_DOWN: spot[x] = (axis_pos[x], (0, -1))
for u in all_units:
    s, d = pos[u], dirs[u]
    if u.b: spot[u.b] = (s, d)
    if u.a: spot[u.a] = ((-s[0], s[1]), (-d[0], d[1]))
    t = wanted_tile(u)
    for x in (u.a, u.b):
        if x and u.par is not None: tile[x] = t
missing = [i for i in ids if i not in spot]
if missing: print('MISSING', missing)
cells = collections.Counter()
for i in ids:
    (x, y), (dx, dy) = spot[i]
    for j in range(T(i)): cells[(x + dx * j, y + dy * j)] += 1
dup = [c for c, k in cells.items() if k > 1]
xs = [c[0] for c in cells]; ys = [c[1] for c in cells]
mir = sum(1 for c in cells if (-c[0], c[1]) in cells)
print('BEST seed %d near %.2f cross %d · 크기 %dx%d · 칸 %d · 겹침 %d · 거울 일치 %.0f%% · 칸 비율 %.0f%%' % (res['seed'], res['near'], res['cross'], max(xs) - min(xs) + 1, max(ys) - min(ys) + 1, len(cells), len(dup), 100 * mir / len(cells), 100 * len(cells) / ((max(xs) - min(xs) + 1) * (max(ys) - min(ys) + 1))))

# 미리보기 — 지구 · 달까지 · 화성까지 · 전부
k = 11; mx = max(abs(v) for v in xs) + 3; my = max(abs(v) for v in ys) + 3; PW, PH = 2 * mx * k, 2 * my * k
sheet = Image.new('RGB', (PW * 2 + 10, PH * 2 + 10), (40, 40, 50))
ZC = [(120, 210, 255), (150, 235, 170), (255, 205, 110), (255, 140, 110), (205, 150, 255), (255, 120, 190), (230, 230, 230)]
def tc2(i, j): (x, y), (dx, dy) = spot[i]; return (x + dx * (j - 1), y + dy * (j - 1))
for si, zm in enumerate([0, 1, 2, 12]):
    im = Image.new('RGB', (PW, PH), (10, 20, 34)); dr = ImageDraw.Draw(im); Q = lambda c: (PW / 2 + c[0] * k, PH / 2 - c[1] * k)
    vis = [i for i in ids if ZONE[i] <= zm]
    for i in vis:
        p = parent[i]
        if p != 'R' and p in spot:
            a = tc2(p, max(1, min(tile[i], T(p)))); b = spot[i][0]; dr.line([Q(a), Q((a[0], b[1])), Q(b)], fill=(150, 120, 60))
        for j in range(2, T(i) + 1): dr.line([Q(tc2(i, j - 1)), Q(tc2(i, j))], fill=(150, 120, 60))
    dr.rectangle([Q((-1.4, 1.4)), Q((1.4, -1.4))], fill=(90, 75, 40))
    for i in vis:
        for j in range(1, T(i) + 1):
            c = Q(tc2(i, j)); r0 = k * 0.38; dr.rectangle([c[0] - r0, c[1] - r0, c[0] + r0, c[1] + r0], fill=ZC[min(ZONE[i], 6)])
    sheet.paste(im, ((si % 2) * (PW + 10), (si // 2) * (PH + 10)))
sheet.save(os.environ.get('SYM_PNG', OUT + 'sym.png')); print(sheet.size)

if 'apply' in sys.argv:
    extra = {i: ((300 + kk * 6, 300), (1, 0)) for kk, i in enumerate([i for i in lay if RET(i)])}
    def sub(m):
        i = m[1]
        if i in spot: (x, y), (dx, dy) = spot[i]; return '{ "%s", new TreeSpot { par = "%s", tile = %d, x = %d, y = %d, dx = %d, dy = %d } }' % (i, parent[i], tile[i] if parent[i] != 'R' else 0, x, y, dx, dy)
        if i in extra: (x, y), (dx, dy) = extra[i]; return '{ "%s", new TreeSpot { par = "%s", tile = %s, x = %d, y = %d, dx = %d, dy = %d } }' % (i, m[2], m[3], x, y, dx, dy)
        return m[0]
    out = spot_re.sub(sub, src)
    def subn(m):
        i = m[1]
        if i not in newpars: return m[0]
        arr = 'new string[0]' if not newpars[i] else 'new[] { ' + ', '.join('"%s"' % p for p in newpars[i]) + ' }'
        return m[0].replace(m[3], arr, 1)
    out = node_re.sub(subn, out)
    open(R + 'SweepSim.Data.cs', 'w', encoding='utf-8').write(out); print('applied')

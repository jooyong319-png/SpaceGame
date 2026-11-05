# 트리 선 겹침 세기 — 게임 WirePath 와 같은 규칙으로 실제 그려지는 선이 남의 칸 위를 지나는 곳
# 사용: python tools/tree_count.py <Data.cs 경로>
import re, sys
src = open(sys.argv[1], encoding='utf-8').read()
sp = re.compile(r'\{ "(\w+)", new TreeSpot \{ par = "(\w+)", tile = (\d+), x = (-?\d+), y = (-?\d+), dx = (-?\d+), dy = (-?\d+) \} \}')
lay = {m[1]: dict(par=m[2], tile=int(m[3]), x=int(m[4]), y=int(m[5]), dx=int(m[6]), dy=int(m[7])) for m in sp.finditer(src)}
maxv, pars, cost = {}, {}, {}
for m in re.finditer(r'N\("(\w+)",\s*"(\w+)",[^\n]*?(new\[\]\s*\{[^}]*\}|new string\[0\])\s*,\s*(\d+)\s*,\s*([^,]+),\s*([^,]+),\s*(\d+)\s*,', src):
    maxv[m[1]] = int(m[7]); pars[m[1]] = re.findall(r'"(\w+)"', m[3]); cost[m[1]] = float(m[5])
T = lambda i: min(maxv.get(i, 1), 5)
RET = lambda i: i in ('e_quest', 'b_manual', 'f_perma', 'q_lazy', 'q_front') or i.startswith('w_clus')
ids = [i for i in lay if not RET(i)]
def tc(i, j): L = lay[i]; return (L['x'] + L['dx'] * (j - 1), L['y'] + L['dy'] * (j - 1))
cells = {tc(i, j): i for i in ids for j in range(1, T(i) + 1)}
def path(a, b, root):
    """꺾이는 점들 — SweepHudBay.WirePath 와 같음"""
    if root and b[0] == 0: return [a, b]
    if root:
        sx = 1 if b[0] >= 0 else -1
        return [a, (sx, 0), (sx, b[1]), b] if b[1] != 0 else [a, b]
    if a[0] == b[0] or a[1] == b[1]: return [a, b]
    sy = 1 if b[1] > a[1] else -1; sx = 1 if b[0] > a[0] else -1
    blocked = any((a[0], y) in cells for y in range(a[1] + sy, b[1] + sy, sy)) or any((x, b[1]) in cells for x in range(a[0] + sx, b[0], sx))
    return [a, (b[0], a[1]) if blocked else (a[0], b[1]), b]
def over(pts, a, b):
    n = 0; seen = set()
    for p, q in zip(pts, pts[1:]):
        dx = (q[0] > p[0]) - (q[0] < p[0]); dy = (q[1] > p[1]) - (q[1] < p[1]); c = p
        while c != q:
            c = (c[0] + dx, c[1] + dy)
            if c != a and c != b and c in cells and c not in seen: seen.add(c); n += 1
    return n
prim = sec = wl = 0; primN = secN = 0
for i in ids:
    L = lay[i]; root = L['par'] == 'R' or L['par'] not in lay; me = (L['x'], L['y'])
    a = (0, 0) if root else tc(L['par'], max(1, min(L['tile'], T(L['par']))))
    pts = path(a, me, root); k = over(pts, a, me); prim += k; primN += k > 0
    wl += sum(abs(p[0] - q[0]) + abs(p[1] - q[1]) for p, q in zip(pts, pts[1:]))
    for x in pars.get(i, []):
        if x != L['par'] and x in lay and not RET(x):
            b0 = tc(x, 1); k = over(path(b0, me, False), b0, me); sec += k; secN += k > 0
xs = [c[0] for c in cells]; ys = [c[1] for c in cells]
cheap = [i for i in ids if not i.startswith('p_') and cost.get(i, 1e9) < 2500]
print('크기 %dx%d · 주 선 겹침 %d칸(%d줄) · 보조 선 겹침 %d칸(%d줄) · 주 선 길이 합 %d · 싼 칸 거리 %.1f' % (max(xs) - min(xs) + 1, max(ys) - min(ys) + 1, prim, primN, sec, secN, wl, sum(abs(lay[i]['x']) + abs(lay[i]['y']) for i in cheap) / len(cheap)))

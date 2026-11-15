# 🌳 11-15 트리 배치 도구 — pacing.exe treedump 이 낸 칸 목록을 읽어 (1) 시험 11 과 같은 「선이 남의 칸 위를 지나는 곳」 (2) 게임 배선(SweepHudBay.WirePath)이 칸 위를 지나는 곳 을 세고 (3) 한 장 그림을 그린다
# 쓰기: python treelayout.py eval <dump.tsv> [그림.png]
import sys, math
from PIL import Image, ImageDraw, ImageFont

BRANCH_COL = {"claw": (235, 185, 60), "drone": (80, 200, 190), "bh": (170, 110, 235), "eco": (110, 205, 100), "route": (120, 160, 240),
              "arm": (235, 110, 90), "hull": (200, 200, 200), "cross": (240, 120, 200)}


def load(path):
    nodes = []
    for line in open(path, encoding="utf-8"):
        f = line.rstrip("\n").split("|")
        if len(f) < 15: continue
        nodes.append(dict(i=int(f[0]), id=f[1], n=int(f[2]), par=f[3], tile=int(f[4]), x=int(f[5]), y=int(f[6]), dx=int(f[7]), dy=int(f[8]),
                          xp=[p for p in f[9].split(",") if p], br=f[10], form=None if f[11] == "-" else f[11], z=int(f[12]), ret=f[13] == "1", isform=f[14] == "1"))
    return nodes


def cells(nd, pos=None):
    x, y, dx, dy = pos if pos else (nd["x"], nd["y"], nd["dx"], nd["dy"])
    return [(x + dx * j, y + dy * j) for j in range(nd["n"])]


def test_cross(nodes, pos=None, detail=False):
    """시험 11 (Tests.TreeLayout) 과 똑같이 센다"""
    P = pos or {}
    cellOf = {}
    for nd in nodes:
        for j, c in enumerate(cells(nd, P.get(nd["id"]))): cellOf[(nd["id"], j + 1)] = c
    seen = {}
    for nd in nodes:
        for j, c in enumerate(cells(nd, P.get(nd["id"]))):
            if c not in seen: seen[c] = nd["id"]
    grid = seen
    cross = 0; hits = []
    for nd in nodes:
        ends = []
        if nd["par"] != "R": ends.append(cellOf[(nd["par"], nd["tile"])])
        for p in nd["xp"]:
            if (p, 1) in cellOf: ends.append(cellOf[(p, 1)])
        me = cellOf[(nd["id"], 1)]
        for a0 in ends:
            ax, ay = a0; bx, by = me; L2 = (bx - ax) ** 2 + (by - ay) ** 2
            if L2 == 0: continue
            for cx in range(min(ax, bx), max(ax, bx) + 1):
                for cy in range(min(ay, by), max(ay, by) + 1):
                    c = (cx, cy)
                    if c not in grid or c == a0 or c == me: continue
                    t = ((cx - ax) * (bx - ax) + (cy - ay) * (by - ay)) / L2
                    if t <= 0 or t >= 1: continue
                    ddx = ax + t * (bx - ax) - cx; ddy = ay + t * (by - ay) - cy
                    if ddx * ddx + ddy * ddy < 0.09: cross += 1; hits.append((nd["id"], a0, me, c, grid[c]))
    return (cross, hits) if detail else cross


def drawn(nodes, form="f_harpoon", spare=True):
    out = []
    for nd in nodes:
        if nd["ret"] or nd["id"] == "t_main": continue
        if nd["form"] and nd["form"] != form: continue
        if nd["id"] == "r_spare" and not spare: continue
        out.append(nd)
    return out


def wire_path(a, b, fromRoot, cellset):
    """SweepHudBay.WirePath 와 같은 규칙"""
    pts = [a]
    if fromRoot and b[0] == 0: pts.append(b); return pts
    if fromRoot:
        sx = 1 if b[0] >= 0 else -1
        if b[1] != 0: pts += [(sx, 0), (sx, b[1])]
        pts.append(b); return pts
    if a[0] == b[0] or a[1] == b[1]: pts.append(b); return pts
    sy = 1 if b[1] > a[1] else -1; sxx = 1 if b[0] > a[0] else -1
    vb = False
    y = a[1] + sy
    while y != b[1] + sy and not vb:
        if (a[0], y) in cellset: vb = True
        y += sy
    x = a[0] + sxx
    while x != b[0] and not vb:
        if (x, b[1]) in cellset: vb = True
        x += sxx
    if vb:   # 🌳 11-15 밤 가로 먼저도 막히면 곧은 선 (붙여 놓은 칸 사이 대각선) — SweepHudBay.WirePath 와 같은 규칙
        hb = False
        x = a[0] + sxx
        while x != b[0] + sxx and not hb:
            if (x, a[1]) in cellset: hb = True
            x += sxx
        y = a[1] + sy
        while y != b[1] and not hb:
            if (b[0], y) in cellset: hb = True
            y += sy
        if hb: pts.append(b); return pts
    pts.append((b[0], a[1]) if vb else (a[0], b[1])); pts.append(b); return pts


def path_cells(pts):
    out = []
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        if x0 == x1:
            s = 1 if y1 > y0 else -1
            for y in range(y0, y1 + s, s): out.append((x0, y))
        elif y0 == y1:
            s = 1 if x1 > x0 else -1
            for x in range(x0, x1 + s, s): out.append((x, y0))
        else:
            out.append((x0, y0)); out += diag_cells((x0, y0), (x1, y1)); out.append((x1, y1))
    return out


def diag_cells(a, b):
    """곧은 대각선이 스치는 칸 (시험 11 과 같은 문턱)"""
    ax, ay = a; bx, by = b; L2 = (bx - ax) ** 2 + (by - ay) ** 2; out = []
    for cx in range(min(ax, bx), max(ax, bx) + 1):
        for cy in range(min(ay, by), max(ay, by) + 1):
            if (cx, cy) in (a, b): continue
            t = ((cx - ax) * (bx - ax) + (cy - ay) * (by - ay)) / L2
            if t <= 0 or t >= 1: continue
            dx = ax + t * (bx - ax) - cx; dy = ay + t * (by - ay) - cy
            if dx * dx + dy * dy < 0.09: out.append((cx, cy))
    return out


def game_wires(nodes, pos=None, form="f_harpoon"):
    P = pos or {}
    D = drawn(nodes, form)
    first = {}; cellset = set()
    for nd in D:
        cs = cells(nd, P.get(nd["id"]))
        first[nd["id"]] = cs; cellset.update(cs)
    if "w_hub" in first: first["t_main"] = first["w_hub"]
    wires = []   # (a, b, fromRoot, kind)
    for nd in D:
        cs = first[nd["id"]]
        for j in range(1, len(cs)): wires.append((cs[j - 1], cs[j], False, "self", nd))
        if nd["par"] == "R" or nd["par"] not in first: wires.append(((0, 0), cs[0], True, "par", nd))
        else: wires.append((first[nd["par"]][nd["tile"] - 1], cs[0], False, "par", nd))
        for p in nd["xp"]:
            if p in first: wires.append((first[p][0], cs[0], False, "x", nd))
    over = 0; detail = []
    paths = []
    for a, b, fr, kind, nd in wires:
        pts = wire_path(a, b, fr, cellset)
        paths.append((pts, kind, nd))
        for c in path_cells(pts):
            if c != a and c != b and c in cellset: over += 1; detail.append((nd["id"], c))
    return over, detail, paths, first, cellset


def wire_len(nodes, pos=None):
    _, _, paths, _, _ = game_wires(nodes, pos)
    L = 0
    for pts, kind, nd in paths:
        if kind == "self": continue
        for (x0, y0), (x1, y1) in zip(pts, pts[1:]): L += abs(x1 - x0) + abs(y1 - y0)
    return L


def render(nodes, out, pos=None, title="", form="f_harpoon"):
    over, det, paths, first, cellset = game_wires(nodes, pos, form)
    xs = [c[0] for c in cellset] + [0]; ys = [c[1] for c in cellset] + [0]
    x0, x1, y0, y1 = min(xs) - 1, max(xs) + 1, min(ys) - 1, max(ys) + 2
    S = 30
    W, H = (x1 - x0 + 1) * S, (y1 - y0 + 1) * S + 40
    im = Image.new("RGB", (W, H), (14, 20, 32)); d = ImageDraw.Draw(im)
    try: font = ImageFont.truetype("C:/Windows/Fonts/malgun.ttf", 9); tfont = ImageFont.truetype("C:/Windows/Fonts/malgun.ttf", 18)
    except Exception: font = tfont = ImageFont.load_default()
    def P(c): return ((c[0] - x0) * S + S // 2, (c[1] - y0) * S + S // 2 + 40)
    for gx in range(x0, x1 + 1):
        d.line([P((gx, y0))[0], 40, P((gx, y0))[0], H], fill=(22, 30, 46))
    for gy in range(y0, y1 + 1):
        d.line([0, P((x0, gy))[1], W, P((x0, gy))[1]], fill=(22, 30, 46))
    for pts, kind, nd in paths:
        col = BRANCH_COL.get(nd["br"], (200, 200, 200))
        if kind == "x": col = (150, 150, 150)
        dim = tuple(int(v * 0.75) for v in col)
        tot = sum(abs(b[0] - a[0]) + abs(b[1] - a[1]) if (a[0] == b[0] or a[1] == b[1]) else ((b[0] - a[0]) ** 2 + (b[1] - a[1]) ** 2) ** 0.5 for a, b in zip(pts, pts[1:]))
        if kind == "x" and tot > 6:   # 11-15 밤 게임과 같게 — 긴 둘째 선은 자식 칸 쪽 꼬리 1.1칸만 (SweepHudBay.XStub)
            b = pts[-1]; a = pts[-2]; L = ((a[0] - b[0]) ** 2 + (a[1] - b[1]) ** 2) ** 0.5; k = min(1, 1.1 / L)
            e = (b[0] + (a[0] - b[0]) * k, b[1] + (a[1] - b[1]) * k); pe = ((e[0] - x0) * S + S // 2, (e[1] - y0) * S + S // 2 + 40)
            d.line([pe, P(b)], fill=dim, width=2); d.ellipse([pe[0] - 3, pe[1] - 3, pe[0] + 3, pe[1] + 3], fill=dim)
            continue
        for a, b in zip(pts, pts[1:]): d.line([P(a), P(b)], fill=dim, width=2 if kind != "self" else 3)
    cx, cy = P((0, 0)); d.rectangle([cx - S, cy - S, cx + S, cy + S], fill=(60, 50, 20), outline=(240, 200, 80), width=2)
    for nd in drawn(nodes, form):
        cs = first[nd["id"]]; col = BRANCH_COL.get(nd["br"], (200, 200, 200))
        for j, c in enumerate(cs):
            px, py = P(c); r = S // 2 - 3
            d.rectangle([px - r, py - r, px + r, py + r], fill=tuple(v // 3 for v in col), outline=col, width=2)
        px, py = P(cs[0]); d.text((px - S // 2 + 2, py - 6), nd["id"][:8], fill=(240, 240, 240), font=font)
    tc = test_cross(nodes, pos)
    d.text((8, 8), f"{title}  시험 교차 {tc} · 게임 배선이 칸 위 {over} · 선 길이 {wire_len(nodes, pos)} · 칸 영역 {x1-x0+1}x{y1-y0+1}", fill=(255, 255, 255), font=tfont)
    im.save(out)
    return tc, over


if __name__ == "__main__":
    if sys.argv[1] == "eval":
        ns = load(sys.argv[2])
        tc = test_cross(ns); ov = game_wires(ns)[0]
        print("시험 교차", tc, "게임 배선 칸 위", ov, "선 길이", wire_len(ns))
        if len(sys.argv) > 3: render(ns, sys.argv[3], title=sys.argv[4] if len(sys.argv) > 4 else "")

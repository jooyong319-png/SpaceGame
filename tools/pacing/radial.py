# 🌳 11-15 밤 방사형 배치 — 사장님 「간격이 너무 넓어 · 가운데서 쫙 퍼져 나가게」
#    가지(덩어리)마다 방향을 정하고, 칸을 일찍 열리는 순서(행성 순위 · 깊이)대로 가운데 가까운 빈자리부터 붙여 놓는다
#    지켜야 할 것(놓을 때마다 확인): 칸 겹침 0 · 부모 → 자식 곧은 선(시험 11)이 남의 칸을 안 스침 · 게임 배선(세로 먼저 · 막히면 가로 먼저)이 남의 칸을 안 지남
# 쓰기: python radial.py <dump.tsv> <새 자리.tsv> [그림.png]
import sys, math, heapq
import treelayout as TL

TH2 = 0.09   # 시험 11 과 같은 문턱 (0.3²)
FORMS = ["f_harpoon", "f_tesla", "f_missile", "f_frost", "f_clus", "f_laser"]

# 가지 방향 (화면 좌표: 오른쪽 0° · 아래 90°) — 예전 덩어리 자리와 비슷한 둘레 순서
SECT_ORDER = ["p_moon", "b_n", "c_fuel", "e_val", "weap", "main", "z_belt", "c_pow"]
SINGLE = {"r_spare": "c_pow", "k_supply": "c_fuel", "k_after": "b_n", "k_vault": "e_val"}


def graze(a, b):
    """a → b 곧은 선이 스치는 칸 (끝 칸 빼고)"""
    ax, ay = a; bx, by = b; L2 = (bx - ax) ** 2 + (by - ay) ** 2; out = []
    if L2 == 0: return out
    for cx in range(min(ax, bx), max(ax, bx) + 1):
        for cy in range(min(ay, by), max(ay, by) + 1):
            if (cx, cy) == a or (cx, cy) == b: continue
            t = ((cx - ax) * (bx - ax) + (cy - ay) * (by - ay)) / L2
            if t <= 0 or t >= 1: continue
            dx = ax + t * (bx - ax) - cx; dy = ay + t * (by - ay) - cy
            if dx * dx + dy * dy < TH2: out.append((cx, cy))
    return out


def gpath(a, b, root, occ):
    pts = TL.wire_path(a, b, root, occ)
    cs = TL.path_cells(pts)
    return [c for c in cs if c != a and c != b]


class Radial:
    def __init__(self, ns, cfg):
        self.ns = ns; self.by = {n["id"]: n for n in ns}; self.cfg = cfg
        self.live = [n for n in ns if not n["ret"] and n["id"] != "t_main" and not (n["form"] and not n["id"].startswith("fl_"))]
        self.occ = {}; self.fbT = {}; self.fbG = set(); self.pos = {}; self.soft = False
        self.clu = {}
        for n in self.live: self.clu[n["id"]] = self.cluster(n["id"])
        size = {}
        for n in self.live: size[self.clu[n["id"]]] = size.get(self.clu[n["id"]], 0) + n["n"]
        self.size = size
        tot = sum(size.get(c, 0) for c in SECT_ORDER); a = cfg.get("start", -90 - 360 * size["p_moon"] / tot / 2)
        self.ang = {}
        for c in SECT_ORDER:
            w = 360 * size[c] / tot; self.ang[c] = (a + w / 2, w); a += w
        for k, v in cfg.get("ang", {}).items(): self.ang[k] = v
        if cfg.get("verbose"): print({k: (round(a), round(w)) for k, (a, w) in self.ang.items()})

    def cluster(self, id):
        if id in SINGLE: return SINGLE[id]
        cur = id; prev = None
        while True:
            n = self.by[cur]; p = n["par"]
            if p == "R": break
            if p == "t_main": return "main"
            if p == "w_hub": return "weap"
            prev = cur; cur = p
        if cur == "w_hub": return "weap"
        return cur

    def edges(self, n):
        """(부모 칸 자리, 뿌리인가) — 굳게 지킬 선"""
        id = n["id"]
        if n["par"] == "R": return [((0, 0), True)]
        par = "w_hub" if n["par"] == "t_main" else n["par"]
        out = [(self.cell(par, n["tile"]), False)]
        if id == "fl_a":
            for f in FORMS:
                if f != "f_laser": out.append((self.cell(f, 1), False))
        return out

    def cell(self, id, j):
        x, y, dx, dy = self.pos[id]; return (x + dx * (j - 1), y + dy * (j - 1))

    def cand(self, n, F, d):
        cells = [(F[0] + d[0] * j, F[1] + d[1] * j) for j in range(n["n"])]
        cs = set(cells); occ = self.occ; W = self.cfg
        if n["par"] == "R" and n["id"] not in SINGLE and max(abs(F[0]), abs(F[1])) != 2: return None
        pen = 0; hard = not self.soft
        for c in cells:
            if c in occ: return None
            if abs(c[0]) <= 1 and abs(c[1]) <= 1: return None
            if c in self.fbT:
                if hard: return None
                pen += W["wt"] * self.fbT[c]
            if c in self.fbG:
                if hard: return None
                pen += W["wg"]
            for e in (((1, 0), (-1, 0), (0, 1), (0, -1)) if n["par"] != "R" else ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1))):
                o = occ.get((c[0] + e[0], c[1] + e[1]))
                if o and o != n["par"] and self.clu[o] != self.clu[n["id"]]:
                    if hard: return None
                    pen += W["wn"]
        class O:
            def __contains__(_, c): return c in occ or c in cs
        occ2 = O()
        nT = {}; nG = set(); L = 0
        for A, root in self.edges(n):
            if not root:
                for c in graze(A, F):
                    if c in occ2:
                        if hard: return None
                        pen += W["wt"]
                    nT[c] = nT.get(c, 0) + 1
            for c in gpath(A, F, root, occ2):
                if c in occ2:
                    if hard: return None
                    pen += W["wg"]
                nG.add(c)
            L += abs(A[0] - F[0]) + abs(A[1] - F[1])
        for p in n["xp"]:
            if p == "t_main": p = "w_hub"
            if p not in self.pos: continue
            B = self.cell(p, 1)
            for c in graze(B, F):
                if c in occ2: pen += W["wt"]
                nT[c] = nT.get(c, 0) + 1
            for c in gpath(B, F, False, occ2):
                if c in occ2: pen += W["wg"] * 0.5
            pen += W["wx"] * (abs(B[0] - F[0]) + abs(B[1] - F[1]))
        return cells, (nT, nG), L, pen

    def score(self, n, cells, L, xpen, d):
        cfg = self.cfg; cl = self.clu[n["id"]]
        mx = sum(c[0] for c in cells) / len(cells); my = sum(c[1] for c in cells) / len(cells)
        r = math.hypot(mx, my)
        a0, w = self.ang[cl]
        ang = math.degrees(math.atan2(my, mx)); dev = (ang - a0 + 180) % 360 - 180
        out = max(0, abs(dev) - w * cfg.get("inner", 0.42))
        s = cfg["wr"] * r + cfg["wa"] * math.radians(out) * max(r, 3) + cfg["we"] * L + xpen
        if n["n"] > 1:
            F = cells[0]; fr = math.hypot(*F) or 1
            dot = (d[0] * F[0] + d[1] * F[1]) / fr
            s += cfg["wo"] * (1 - dot)
        return s

    def place_one(self, n):
        best = None
        id = n["id"]
        fix = self.cfg.get("roots", {}).get(id)
        if fix:
            x, y, dx, dy = fix; cells = [(x + dx * j, y + dy * j) for j in range(n["n"])]
            c = self.cand(n, (x, y), (dx, dy))
            if not c: print("고정 자리 안 됨", id)
            nf = c[1] if c else ({}, set())
            self.pos[id] = fix
            for q in cells: self.occ[q] = id
            for q, k in nf[0].items(): self.fbT[q] = self.fbT.get(q, 0) + k
            self.fbG |= nf[1]
            return
        if n["par"] == "R":
            A = (0, 0); R0 = 2
        else:
            A = self.edges(n)[0][0]; R0 = 1
        dirs = [(1, 0), (-1, 0), (0, 1), (0, -1)] if n["n"] > 1 else [(1, 0)]
        for soft, R in ((False, self.cfg.get("R", 4)), (False, 8), (False, 14), (True, 6), (True, 12)):
            self.soft = soft
            if soft: print("무른 자리", id)
            for fx in range(A[0] - R, A[0] + R + 1):
                for fy in range(A[1] - R, A[1] + R + 1):
                    F = (fx, fy)
                    if F == A: continue
                    for d in dirs:
                        c = self.cand(n, F, d)
                        if not c: continue
                        cells, nf, L, xpen = c
                        s = self.score(n, cells, L, xpen, d)
                        if best is None or s < best[0]: best = (s, F, d, cells, nf)
            if best: break
        if not best: print("놓을 자리 없음", id); best = (0, (500, 500 + n["i"]), (1, 0), [(500 + j, 500 + n["i"]) for j in range(n["n"])], ({}, set()))
        _, F, d, cells, nf = best
        self.pos[id] = (F[0], F[1], d[0], d[1])
        for c in cells: self.occ[c] = id
        nT, nG = nf
        for c, k in nT.items(): self.fbT[c] = self.fbT.get(c, 0) + k
        self.fbG |= nG

    def run(self):
        ids = {n["id"] for n in self.live}
        depth = {}
        def dep(id):
            if id in depth: return depth[id]
            n = self.by[id]; p = n["par"]
            depth[id] = 0 if p == "R" else 1 + dep("w_hub" if p == "t_main" else p); return depth[id]
        def need(n):
            p = n["par"]; s = set()
            if p != "R": s.add("w_hub" if p == "t_main" else p)
            if n["id"] == "fl_a": s.update(FORMS)
            return s
        done = set(); pend = list(self.live)
        pr = self.cfg.get("prio", lambda n, d: (99 if n["id"] in SINGLE else d, n["z"]))
        while pend:
            ready = [n for n in pend if need(n) <= done or not (need(n) & ids)]
            if not ready: print("막힘", [n["id"] for n in pend][:5]); break
            n = min(ready, key=lambda n: (pr(n, dep(n["id"])), n["i"]))
            self.place_one(n); done.add(n["id"]); pend.remove(n)
        return self.finish()

    def finish(self):
        P = self.pos
        P["t_main"] = P["w_hub"]
        for n in self.ns:
            if n["form"] and not n["id"].startswith("fl_"):
                P[n["id"]] = P["fl_" + n["id"].split("_", 1)[1]]
        pend = [n for n in self.ns if n["ret"]]
        while pend:
            prog = False
            for n in list(pend):
                if n["par"] != "R" and n["par"] not in P: continue
                pend.remove(n); prog = True
                if n["par"] == "R": P[n["id"]] = (300, 300 + n["i"], 1, 0); continue
                pp = P[n["par"]]; A = (pp[0] + pp[2] * (n["tile"] - 1), pp[1] + pp[3] * (n["tile"] - 1))
                pn = self.by[n["par"]]; d = (pp[2], pp[3])
                if pn["n"] - n["tile"] < n["n"] - 1: d = (-pp[2], -pp[3])
                if d == (0, 0): d = (1, 0)
                P[n["id"]] = (A[0], A[1], d[0], d[1])
            if not prog: break
        for n in self.ns:
            if n["id"] not in P: print("자리 없음", n["id"]); P[n["id"]] = (400, 300 + n["i"], 1, 0)
        return P


CFG = dict(wr=0.6, wa=2.5, we=1.5, wo=1.2, R=4, inner=0.42, wt=12, wg=5, wx=0.3, wn=1.5, verbose=1,
           roots={"p_moon": (0, -2, 0, -1), "b_n": (2, -2, 1, 0), "c_fuel": (2, 0, 1, 0), "e_val": (2, 2, 0, 1), "w_hub": (0, 2, 1, 0),
                  "z_belt": (-2, 1, -1, 0), "c_pow": (-2, -2, -1, 0)},
           ang={"p_moon": (-90, 30), "b_n": (-50, 45), "c_fuel": (-5, 45), "e_val": (40, 40), "weap": (80, 45), "main": (120, 40), "z_belt": (170, 60), "c_pow": (-135, 50)})


def report(ns, P, tag=""):
    import treedesign as TD
    bad = TD.overlaps(ns, P)
    tc = TL.test_cross(ns, P); gv = TL.game_wires(ns, P)[0]; wl = TL.wire_len(ns, P)
    cs = [c for n in TL.drawn(ns) for c in TL.cells(n, P[n["id"]])]
    xs = [c[0] for c in cs]; ys = [c[1] for c in cs]
    print(f"{tag} 겹침 {len(bad)} 시험 교차 {tc} 게임 배선 칸 위 {gv} 선 길이 {wl} 영역 {max(xs)-min(xs)+1}x{max(ys)-min(ys)+1}")
    return bad, tc, gv, wl


if __name__ == "__main__":
    ns = TL.load(sys.argv[1])
    Rd = Radial(ns, CFG); P = Rd.run()
    bad, tc, gv, wl = report(ns, P)
    for b in bad[:10]: print("겹침", b)
    with open(sys.argv[2], "w", encoding="utf-8") as f:
        for n in ns: x, y, dx, dy = P[n["id"]]; f.write(f"{n['id']}|{x}|{y}|{dx}|{dy}\n")
    if len(sys.argv) > 3: TL.render(ns, sys.argv[3], P, "후")

# 🌳 11-15 밤 방사형 배치 — 사장님 「스킬들 간격이 너무 넓어 · 가운데서 쫙 퍼져 나가게」
#    1) 가지(덩어리)마다 들여쓰기 트리를 붙여서 만든다 (treedesign.lay · ind="auto": 붙여 보고 안 되면 한 칸 띄움) — 부모 → 자식 곧은 선이 남의 칸을 안 스친다
#    2) 가지를 하나씩 칩 둘레에 끼운다: 뿌리는 칩 바로 바깥 · 8방향(회전 · 반사) 중 정해 둔 방향에 가깝고 가운데에 가까운 자리 · 다른 가지와는 한 칸 떼기
# 쓰기: python layout_radial.py <dump.tsv> <새 자리.tsv> [그림.png]
import sys, math
import treelayout as TL, treedesign as TD
from radial import graze, gpath

L, R, U, Dn = (-1, 0), (1, 0), (0, -1), (0, 1)
MAINO = TD.FORMS + ["m2_pow", "m2_lens", "mg_push", "m3_gate", "m3_heat"]
SINGLE = {"r_spare": "c_pow", "k_supply": "c_fuel", "k_after": "b_n", "k_vault": "e_val"}
TRANS = [((1, 0), (0, 1)), ((0, 1), (-1, 0)), ((-1, 0), (0, -1)), ((0, -1), (1, 0)),
         ((1, 0), (0, -1)), ((0, -1), (-1, 0)), ((-1, 0), (0, 1)), ((0, 1), (1, 0))]   # (ex, ey) 기준 틀의 +x · +y 가 갈 방향


def canon_tree(D, root, **kw):
    o = {}; D.lay(root, 0, 0, o, **kw)
    return {id: (x, y, 1, 0) for id, (x, y) in o.items()}


# 형태 묶음 (주포 틀: +x = 무기고에서 멀어지는 쪽 · +y = 아래) — 무기고 둘레 부채꼴 여섯 칸 · 그 안쪽 형태 전용 줄 (여섯 형태 모두 곧은 선이 남의 칸을 안 스침)
FORM_BLOCK = {"f_laser": (1, 0), "f_harpoon": (1, 1), "f_tesla": (2, 1), "f_frost": (3, 1), "f_missile": (1, 2), "f_clus": (1, 3),
              "fl_a": (2, 2), "fl_b": (2, 3), "fl_c": (2, 4), "fl_x": (2, 5)}
MAIN_REST = ["mg_push", "m2_pow", "m2_lens", "m3_gate", "m3_heat"]
WEAP_ORDER = ["w_orb", "w_whip", "v_volley", "w_slot2", "w_mine", "w_vac", "w_holo", "w_mag", "w_rail"]


def extra_src(D):
    ex = {}
    for n in D.ns:
        if n["ret"]: continue
        xs = ["w_hub" if p == "t_main" else p for p in n["xp"]]
        if n["id"] == "fl_a": xs += [f for f in TD.FORMS if f != "f_laser"]
        if xs: ex[n["id"]] = xs
    return ex


def canon_hub(D):
    """무기고 — 칩 바로 아래 · 아래로 줄기 · 왼쪽 주포(형태 묶음 → 특화) · 오른쪽 보조 무기 (열리는 순서대로 칩에서 멀어짐)"""
    hub = D.kids[("w_hub", 1)]; main = D.kids[("t_main", 1)]
    allk = set(hub + main) - {"t_main"}
    assert allk == set(TD.FORMS + MAIN_REST + WEAP_ORDER), allk ^ set(TD.FORMS + MAIN_REST + WEAP_ORDER)
    D.extra_src = extra_src(D)
    P = {"w_hub": (0, 0, 1, 0)}
    # 주포
    o = {"w_hub": (0, 0)}; o.update(FORM_BLOCK)
    top = max(y for _, y in FORM_BLOCK.values()) + 1
    sk = {k: i for i, k in enumerate(MAIN_REST)}
    D.lay("w_hub", 0, 0, o, nocont=("w_hub",), kids_override={1: list(MAIN_REST)}, kidsort=lambda n: (sk.get(n, 99), D.sub(n), D.by[n]["z"], D.by[n]["i"]), indent0=2, start=top)
    for id, (x, y) in o.items():
        if id != "w_hub": P[id] = (-x, y, -1, 0)
    # 보조 무기
    sk2 = {k: i for i, k in enumerate(WEAP_ORDER)}
    o = {}; D.lay("w_hub", 0, 0, o, nocont=("w_hub",), kids_override={1: list(WEAP_ORDER)}, kidsort=lambda n: (sk2.get(n, 99), D.sub(n), D.by[n]["z"], D.by[n]["i"]), indent0=2)
    for id, (x, y) in o.items():
        if id != "w_hub": P[id] = (x, y, 1, 0)
    return P


def canon_fish(D, root="z_belt"):
    """행성 정비 사슬 — z_ 칸을 세로 등뼈로 · 그 행성 칸은 등뼈 양옆에 붙여서 (오른쪽 · 왼쪽 번갈아 · 선이 스치면 한 줄 내림)"""
    P = {}; occ = set()
    def put(o, ox, oy, sx):
        for id, (x, y) in o.items():
            P[id] = (ox + sx * x, oy + y, sx, 0)
            for j in range(D.by[id]["n"]): occ.add((ox + sx * (x + j), oy + y))
    Y = 0; z = root; prev = None
    while z:
        P[z] = (0, Y, -1, 0)
        for j in range(D.by[z]["n"]): occ.add((-j, Y))
        kids = sorted(D.kids.get((z, 1), []), key=lambda k: (D.by[k]["z"], D.by[k]["i"]))
        nxt = [k for k in kids if k.startswith("z_")]; kids = [k for k in kids if not k.startswith("z_")]
        rc = Y + 1; lc = Y + 2 if D.by[z]["n"] > 1 else Y + 1   # 왼쪽은 z 칸 줄이 지나가니 한 줄 아래부터
        for i, k in enumerate(kids):
            o = {}; D.lay(k, 0, 0, o)
            h = max(y for _, y in o.values()) + 1
            side = 1 if (i % 2 == 0) else -1
            r = rc if side > 0 else lc
            while any(c in occ for c in graze((0, Y), (side, r))): r += 1
            put(o, side, r, side)
            if side > 0: rc = r + h
            else: lc = r + h
        Y = max(rc, lc)
        z = nxt[0] if nxt else None
    return P


def tf(P, F, ex, ey, by):
    out = {}; cells = []
    for id, (x, y, dx, dy) in P.items():
        X = F[0] + ex[0] * x + ey[0] * y; Y = F[1] + ex[1] * x + ey[1] * y
        DX = ex[0] * dx + ey[0] * dy; DY = ex[1] * dx + ey[1] * dy
        out[id] = (X, Y, DX, DY)
        for j in range(by[id]["n"]): cells.append((X + DX * j, Y + DY * j))
    return out, cells


def root_path(F):
    return [c for c in TL.path_cells(TL.wire_path((0, 0), F, True, set())) if c != (0, 0) and c != F]


class Packer:
    def __init__(self, ns):
        self.ns = ns; self.by = {n["id"]: n for n in ns}
        self.occ = {}; self.wire = set(); self.pos = {}; self.arm_of = {}; self.bb = []; self.cfg_w = (1.0, 1.0, 1.0, 0.5)

    def xpen(self, P):
        """다른 가지와 ✕ 선으로 이어진 칸끼리 멀면 벌점"""
        s = 0
        for id, p in P.items():
            for q in self.by[id]["xp"]:
                q = "w_hub" if q == "t_main" else q
                if q in self.pos and q not in P:
                    a = self.pos[q]; s += math.hypot(a[0] - p[0], a[1] - p[1])
            for k in self.xkids.get(id, []):
                if k in self.pos and k not in P:
                    a = self.pos[k]; s += math.hypot(a[0] - p[0], a[1] - p[1])
        return self.cfg_w[3] * s

    def free(self, cells, arm, gap=1):
        for c in cells:
            if c in self.occ or c in self.wire: return False
            if abs(c[0]) <= 1 and abs(c[1]) <= 1: return False
            if gap:
                for e in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    o = self.occ.get((c[0] + e[0], c[1] + e[1]))
                    if o is not None and self.arm_of[o] != arm: return False
        return True

    def place_arm(self, name, canon, root, want, ring=tuple(range(2, 11)), trans=TRANS, wa=6.0, fixed=None):
        best = None
        if fixed: ring = (max(abs(fixed[0][0]), abs(fixed[0][1])),); trans = [fixed[1]]
        for rr in ring:
            for fx in range(-rr, rr + 1):
                for fy in range(-rr, rr + 1):
                    if max(abs(fx), abs(fy)) != rr: continue
                    F = (fx, fy)
                    if fixed and F != fixed[0]: continue
                    rp = root_path(F)
                    if any(c in self.occ for c in rp): continue
                    for ex, ey in trans:
                        P, cells = tf(canon, F, ex, ey, self.by)
                        if any(c in rp for c in cells): continue
                        if not self.free(cells, name): continue
                        mx = sum(c[0] for c in cells) / len(cells); my = sum(c[1] for c in cells) / len(cells)
                        rs = [math.hypot(*c) for c in cells]; rbar = sum(rs) / len(rs)
                        ang = math.degrees(math.atan2(my, mx)); dev = abs((ang - want + 180) % 360 - 180)
                        bx = [c[0] for c in cells] + self.bb[0:1] + self.bb[1:2]; by_ = [c[1] for c in cells] + self.bb[2:3] + self.bb[3:4]
                        area = (max(bx) - min(bx) + 1) * (max(by_) - min(by_) + 1)
                        s = self.cfg_w[0] * rbar + self.cfg_w[1] * area / 100 + wa * math.radians(dev) + self.cfg_w[2] * len(rp) + self.xpen(P)
                        if best is None or s < best[0]: best = (s, F, ex, ey, P, cells, rp)

        if not best: raise SystemExit("가지 자리 없음 " + name)
        s, F, ex, ey, P, cells, rp = best
        print(f"  {name}: 뿌리 {F} 방향 {ex}/{ey} 점수 {s:.1f}")
        for id, p in P.items():
            self.pos[id] = p; self.arm_of[id] = name
            for j in range(self.by[id]["n"]): self.occ[(p[0] + p[2] * j, p[1] + p[3] * j)] = id
        self.wire |= set(rp)
        xs = [c[0] for c in cells] + self.bb[0:2]; ys = [c[1] for c in cells] + self.bb[2:4]; self.bb = [min(xs), max(xs), min(ys), max(ys)]
        # 가지 안 선(부모 → 자식)도 칸이 못 들어오게
        for id, p in P.items():
            n = self.by[id]; par = "w_hub" if n["par"] == "t_main" else n["par"]
            if par in P:
                pp = P[par]; A = (pp[0] + pp[2] * (n["tile"] - 1), pp[1] + pp[3] * (n["tile"] - 1)); B = (p[0], p[1])
                self.wire |= set(graze(A, B)); self.wire |= set(gpath(A, B, False, self.occ))

    def place_single(self, id, want):
        best = None
        for fx in range(-14, 15):
            for fy in range(-14, 15):
                F = (fx, fy)
                if max(abs(fx), abs(fy)) < 2: continue
                rp = root_path(F)
                if any(c in self.occ for c in rp): continue
                if not self.free([F], SINGLE[id], gap=0): continue
                ang = math.degrees(math.atan2(fy, fx)); dev = abs((ang - want + 180) % 360 - 180)
                s = math.hypot(fx, fy) + 4 * math.radians(dev) + 0.3 * len(rp)
                if best is None or s < best[0]: best = (s, F, rp)
        if not best: raise SystemExit("외톨이 자리 없음 " + id)
        s, F, rp = best
        self.pos[id] = (F[0], F[1], 1, 0); self.occ[F] = id; self.arm_of[id] = SINGLE[id]; self.wire |= set(rp)


def finish(ns, P):
    by = {n["id"]: n for n in ns}
    P["t_main"] = P["w_hub"]
    for n in ns:
        if n["form"] and not n["id"].startswith("fl_"): P[n["id"]] = P["fl_" + n["id"].split("_", 1)[1]]
    pend = [n for n in ns if n["ret"]]
    while pend:
        prog = False
        for n in list(pend):
            if n["par"] != "R" and n["par"] not in P: continue
            pend.remove(n); prog = True
            if n["par"] == "R": P[n["id"]] = (300, 300 + n["i"], 1, 0); continue
            pp = P[n["par"]]; A = (pp[0] + pp[2] * (n["tile"] - 1), pp[1] + pp[3] * (n["tile"] - 1))
            pn = by[n["par"]]; d = (pp[2], pp[3])
            if pn["n"] - n["tile"] < n["n"] - 1: d = (-pp[2], -pp[3])
            if d == (0, 0): d = (1, 0)
            P[n["id"]] = (A[0], A[1], d[0], d[1])
        if not prog: break
    for n in ns:
        if n["id"] not in P: print("자리 없음", n["id"]); P[n["id"]] = (400, 300 + n["i"], 1, 0)
    return P


# 가지 방향 (화면: 오른쪽 0° · 아래 90°) — 서로 ✕ 선으로 이어진 가지끼리 이웃
WANT = {"hub": 90, "c_fuel": 35, "e_val": -10, "b_n": -55, "p_moon": -95, "c_pow": -135, "z_belt": 165}
ORDER = ["hub", "z_belt", "c_pow", "b_n", "c_fuel", "e_val", "p_moon"]
FIXED = {"hub": ((0, 2), ((1, 0), (0, 1)))}


W = (0.5, 1.0, 1.5, 0.3)


def build(ns, want=WANT, order=ORDER, wa=8.0):
    D = TD.Design(ns); D.ind = "auto"; D.maxoff = 2
    canon = {"hub": canon_hub(D), "z_belt": canon_fish(D)}
    D.extra_src = extra_src(D)
    for r in ["c_pow", "c_fuel", "b_n", "e_val", "p_moon"]: canon[r] = canon_tree(D, r)
    for k, v in canon.items():
        cs = [(x + dx * j, y + dy * j) for id, (x, y, dx, dy) in v.items() for j in range(D.by[id]["n"])]
        print(f"  {k}: 칸 {len(cs)} 크기 {max(c[0] for c in cs) - min(c[0] for c in cs) + 1}x{max(c[1] for c in cs) - min(c[1] for c in cs) + 1}")
    Pk = Packer(ns); Pk.cfg_w = W
    Pk.xkids = {}
    for n in ns:
        for q in n["xp"]: Pk.xkids.setdefault("w_hub" if q == "t_main" else q, []).append(n["id"])
    for a in order: Pk.place_arm(a, canon[a], None, want[a], wa=wa, fixed=FIXED.get(a))
    for s, a in SINGLE.items(): Pk.place_single(s, want[a])
    return finish(ns, Pk.pos)



def search(ns, tries=40, seed=1):
    """끼우는 순서 · 무게를 바꿔 가며 — 테두리 넓이 + 교차 + 뿌리 선 길이가 가장 작은 배치"""
    import random, io, contextlib
    rnd = random.Random(seed); best = None
    arms = [a for a in ORDER if a != "hub"]
    for t in range(tries):
        order = ["hub"] + rnd.sample(arms, len(arms))
        w = (rnd.choice([0.3, 0.5, 1.0]), rnd.choice([0.5, 1.0, 2.0]), rnd.choice([1.0, 2.0, 3.0]), rnd.choice([0.3, 0.6, 1.0]))
        wa = rnd.choice([5.0, 10.0, 20.0])
        global W
        W = w
        try:
            with contextlib.redirect_stdout(io.StringIO()): P = build(ns, order=order, wa=wa)
        except SystemExit:
            continue
        cs = [c for n in TL.drawn(ns) for c in TL.cells(n, P[n["id"]])]
        xs = [c[0] for c in cs]; ys = [c[1] for c in cs]
        area = (max(xs) - min(xs) + 1) * (max(ys) - min(ys) + 1)
        tc = TL.test_cross(ns, P); gv = TL.game_wires(ns, P)[0]
        rw = sum(len(root_path(P[n["id"]][:2])) for n in ns if n["par"] == "R" and not n["ret"])
        sc = area + 30 * tc + 5 * gv + 3 * rw
        print(f"  {t}: 점수 {sc} 넓이 {area} ({max(xs)-min(xs)+1}x{max(ys)-min(ys)+1}) 교차 {tc} 게임 {gv} 뿌리선 {rw} {order[1:]} {w} {wa}", flush=True)
        if best is None or sc < best[0]: best = (sc, P, order, w, wa)
    return best


if __name__ == "__main__":
    import radial
    ns = TL.load(sys.argv[1])
    if len(sys.argv) > 4 and sys.argv[4] == "search":
        b = search(ns, int(sys.argv[5]) if len(sys.argv) > 5 else 40)
        P = b[1]; print("고른 것", b[0], b[2], b[3], b[4])
    else: P = build(ns)
    bad, tc, gv, wl = radial.report(ns, P)
    for b in bad[:10]: print("겹침", b)
    tcn, hits = TL.test_cross(ns, P, True)
    import collections
    print(collections.Counter(h[0] for h in hits).most_common(15))
    with open(sys.argv[2], "w", encoding="utf-8") as f:
        for n in ns: x, y, dx, dy = P[n["id"]]; f.write(f"{n['id']}|{x}|{y}|{dx}|{dy}\n")
    if len(sys.argv) > 3: TL.render(ns, sys.argv[3], P, "후")


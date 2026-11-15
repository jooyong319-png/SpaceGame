# 🌳 11-15 밤 방사형 배치 — 가지 자리를 손으로 정하고 바로 검사 (layout_radial 의 가지 모양 그대로)
# 쓰기: python layout_hand.py <dump.tsv> <새 자리.tsv> [그림.png]
import sys, collections
import treelayout as TL, treedesign as TD, layout_radial as LR, radial

R_, L_, U_, D_ = (1, 0), (-1, 0), (0, -1), (0, 1)
# 가지: (뿌리 칸, 기준 틀 +x 가 갈 방향, +y 가 갈 방향)
HAND = {   # 11-15 밤 국소 탐색(improve) 결과 — 무기고 아래 · 행성 사슬 왼쪽 아래 · 집게 왼쪽 위 · 항로 위 · 블랙홀 오른쪽 위 · 경제 오른쪽 · 연료/드론 오른쪽 아래
    "hub": ((0, 2), R_, D_),
    "z_belt": ((-12, 0), R_, D_),
    "c_pow": ((-6, -1), L_, U_),
    "p_moon": ((-5, -3), U_, R_),
    "b_n": ((1, -9), U_, R_),
    "e_val": ((5, -1), U_, R_),
    "c_fuel": ((11, 1), R_, D_),
}


_CANON = {}


def canons(ns):
    if not _CANON:
        D = TD.Design(ns); D.ind = "auto"; D.maxoff = 2
        _CANON["hub"] = LR.canon_hub(D); _CANON["z_belt"] = LR.canon_fish(D)
        D.extra_src = LR.extra_src(D)
        for r in ["c_pow", "c_fuel", "b_n", "e_val", "p_moon"]: _CANON[r] = LR.canon_tree(D, r)
        _CANON["_by"] = D.by
    return _CANON


def build(ns, hand=HAND, verbose=True):
    canon = canons(ns)
    by = canon["_by"]; P = {}; owner = {}; probs = []
    rootw = {}
    for a, (F, ex, ey) in hand.items():
        Q, cells = LR.tf(canon[a], F, ex, ey, by)
        rootw[a] = LR.root_path(F)
        for id, p in Q.items(): P[id] = p
        for c in cells:
            if abs(c[0]) <= 1 and abs(c[1]) <= 1: probs.append((a, "칩", c))
            if c in owner and owner[c] != a: probs.append((a, "겹침", c, owner[c]))
            owner[c] = a
    for a, cs in rootw.items():
        for c in cs:
            if c in owner: probs.append((a, "뿌리 선이 칸 위", c, owner[c]))
    for c, a in owner.items():
        for e in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            o = owner.get((c[0] + e[0], c[1] + e[1]))
            if o and o != a and a < o: probs.append((a, "붙음", c, o))
    Pk = LR.Packer(ns); Pk.occ = dict((c, a) for c, a in owner.items()); Pk.arm_of = {a: a for a in hand}
    for c in owner: Pk.occ[c] = owner[c]
    Pk.pos = P
    for a in hand:
        for c in rootw[a]: Pk.wire.add(c)
    for s, a in LR.SINGLE.items():
        Pk.arm_of[a] = a
        best = None
        for fx in range(-14, 15):
            for fy in range(-14, 15):
                F = (fx, fy)
                if max(abs(fx), abs(fy)) < 2 or F in Pk.occ or F in Pk.wire: continue
                rp = LR.root_path(F)
                if any(c in Pk.occ for c in rp): continue
                nb = [Pk.occ.get((F[0] + e[0], F[1] + e[1])) for e in ((1, 0), (-1, 0), (0, 1), (0, -1))]
                if any(o is not None and o != a for o in nb): continue
                import math
                d = min((abs(F[0] - c[0]) + abs(F[1] - c[1]) for c, o in Pk.occ.items() if o == a), default=0)
                sc = d * 2 + len(rp) + 0.2 * math.hypot(*F)
                if best is None or sc < best[0]: best = (sc, F, rp)
        if best is None: probs.append((s, "외톨이 자리 없음")); continue
        _, F, rp = best
        P[s] = (F[0], F[1], 1, 0); Pk.occ[F] = s; Pk.wire |= set(rp)
    if verbose:
        for p in probs[:30]: print("문제", p)
    return LR.finish(ns, P), probs


def score(ns, hand):
    P, probs = build(ns, hand, verbose=False)
    if probs: return None, P
    cs = [c for n in TL.drawn(ns) for c in TL.cells(n, P[n["id"]])]
    xs = [c[0] for c in cs]; ys = [c[1] for c in cs]
    area = (max(xs) - min(xs) + 1) * (max(ys) - min(ys) + 1)
    tc = TL.test_cross(ns, P)
    rw = sum(len(LR.root_path(F)) for F, _, _ in hand.values())
    return area + 40 * tc + 4 * rw, P


def improve(ns, hand, rounds=3):
    TR = [(ex, ey) for ex, ey in LR.TRANS]
    cur, _ = score(ns, hand); print("시작 점수", cur)
    for r in range(rounds):
        moved = False
        for a in list(hand):
            if a == "hub": continue
            F0, ex0, ey0 = hand[a]
            best = (cur, hand[a])
            for ex, ey in TR:
                for dx in range(-4, 5):
                    for dy in range(-4, 5):
                        h2 = dict(hand); h2[a] = ((F0[0] + dx, F0[1] + dy), ex, ey)
                        sc, _ = score(ns, h2)
                        if sc is not None and sc < best[0]: best = (sc, h2[a])
            if best[0] < cur: hand[a] = best[1]; cur = best[0]; moved = True; print(f"  {a} → {best[1]} 점수 {cur}", flush=True)
        if not moved: break
    return hand


if __name__ == "__main__":
    ns = TL.load(sys.argv[1])
    hand = dict(HAND)
    if len(sys.argv) > 4 and sys.argv[4] == "improve": hand = improve(ns, hand); print("HAND =", hand)
    P, probs = build(ns, hand)
    bad, tc, gv, wl = radial.report(ns, P, f"문제 {len(probs)}")
    tcn, hits = TL.test_cross(ns, P, True)
    print(collections.Counter(h[0] for h in hits).most_common(15))
    with open(sys.argv[2], "w", encoding="utf-8") as f:
        for n in ns: x, y, dx, dy = P[n["id"]]; f.write(f"{n['id']}|{x}|{y}|{dx}|{dy}\n")
    if len(sys.argv) > 3: TL.render(ns, sys.argv[3], P, "후")

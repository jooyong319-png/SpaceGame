# 🌳 11-15 트리 배치 설계 — 덩어리 자리 · 방향 (treedesign 의 들여쓰기 트리를 돌려 놓는다)
# 쓰기: python layout1115.py <dump.tsv> <새 자리.tsv> [그림.png]
import sys
import treelayout as TL, treedesign as TD

L, R, U, Dn = (-1, 0), (1, 0), (0, -1), (0, 1)


def build(ns, cfg):
    D = TD.Design(ns)
    def put(root, origin, ex, ey, **kw):
        o = {}; D.lay(root, 0, 0, o, **kw); D.place(o, origin, ex, ey)
    hub = D.kids[("w_hub", 1)]
    weapons = [k for k in hub if k != "t_main"]
    main = list(D.kids[("t_main", 1)])
    MAINO = FORMS_ORDER + ["m2_pow", "m2_lens", "mg_push", "m3_gate", "m3_heat"]
    mk = lambda n: (MAINO.index(n) if n in MAINO else 99, D.by[n]["i"])
    put("w_hub", cfg["w_hub"], *cfg["main_dir"], nocont=("w_hub", "f_laser"), kids_override={1: main}, kidsort=lambda k: mk(k), indent0=cfg.get("main_indent", 2))
    put("w_hub", cfg["w_hub"], *cfg["weap_dir"], nocont=("w_hub",), kids_override={1: weapons})
    for r in ["c_pow", "c_fuel", "b_n", "e_val", "p_moon", "r_spare", "k_supply", "k_after", "k_vault"]:
        put(r, cfg[r][0], cfg[r][1], cfg[r][2])
    fishbone(D, cfg["z_belt"], cfg.get("z_dir", 1))
    return D, D.finish()


FORMS_ORDER = TD.FORMS
GAPZ = 0


def fishbone(D, origin, zd=1):
    # 행성 정비 사슬 — 행성 칸(z_*)을 세로 등뼈로, 그 행성 칸들은 등뼈 양옆 (오른쪽 · 왼쪽 번갈아)
    X, Y = origin; z = "z_belt"
    while z:
        D.pos[z] = (X, Y, zd, 0)
        kids = sorted(D.kids.get((z, 1), []), key=lambda k: (D.by[k]["z"], D.by[k]["i"]))
        nxt = [k for k in kids if k.startswith("z_")]; kids = [k for k in kids if not k.startswith("z_")]
        rc = Y + 1; lc = Y + 1
        for i, k in enumerate(kids):
            o = {}
            if i % 2 == 0:
                D.lay(k, 0, 0, o); D.place(o, (X + 2, rc), R, Dn); rc += max(y for _, y in o.values()) + 1
            else:
                D.lay(k, 0, 0, o); D.place(o, (X - 2, lc), L, Dn); lc += max(y for _, y in o.values()) + 1
        Y = max(rc, lc) + GAPZ
        z = nxt[0] if nxt else None


CFG = {
    "w_hub": (0, 2), "main_dir": (L, Dn), "weap_dir": (R, Dn),
    "c_pow": ((-2, 0), L, U), "b_n": ((8, 0), R, U), "p_moon": ((0, -2), U, R),
    "e_val": ((17, 2), R, Dn), "c_fuel": ((27, 1), R, U), "main_indent": 3, "z_belt": (-22, 2), "z_dir": -1,
    "r_spare": ((-2, 1), L, U), "k_supply": ((3, -1), R, U), "k_after": ((3, -3), R, U), "k_vault": ((5, -2), R, U),
}

if __name__ == "__main__":
    ns = TL.load(sys.argv[1])
    D, P = build(ns, CFG)
    bad = TD.overlaps(ns, P)
    for b in bad[:20]: print("겹침", b)
    tc, hits = TL.test_cross(ns, P, True); gv = TL.game_wires(ns, P)[0]
    print("겹침", len(bad), "시험 교차", tc, "게임 배선 칸 위", gv, "선 길이", TL.wire_len(ns, P))
    import collections
    print(collections.Counter(h[0] for h in hits).most_common(12))
    with open(sys.argv[2], "w", encoding="utf-8") as f:
        for n in ns: x, y, dx, dy = P[n["id"]]; f.write(f"{n['id']}|{x}|{y}|{dx}|{dy}\n")
    if len(sys.argv) > 3: TL.render(ns, sys.argv[3], P, "후")

# 🌳 11-15 트리 배치 — 덩어리마다 「들여쓰기 트리」를 만들고 (자식은 붙은 칸에서 2칸 옆 · 줄마다 하나 · 마지막 칸 자식은 같은 줄로 이어짐)
#    회전 · 반사로 덩어리 방향을 정해 가운데 칩 둘레에 놓는다. 이 꼴이면 부모 → 자식 곧은 선 · 게임 배선(세로 먼저 · 막히면 가로 먼저)이 남의 칸을 안 지난다
# 쓰기: python treedesign.py <dump.tsv> <새 자리.tsv> [그림.png]
import sys
import treelayout as TL

FORMS = ["f_harpoon", "f_tesla", "f_missile", "f_frost", "f_clus", "f_laser"]


class Design:
    def __init__(self, nodes):
        self.ns = nodes; self.by = {n["id"]: n for n in nodes}
        self.kids = {}
        for n in nodes:
            if n["ret"]: continue
            if n["form"] and not n["id"].startswith("fl_"): continue      # 형태 전용 줄은 레이저 줄 하나만 놓고 나머지는 같은 자리
            par = n["par"]
            self.kids.setdefault((par, n["tile"]), []).append(n["id"])
        self.size = {}
        self.pos = {}

    def sub(self, id):
        if id in self.size: return self.size[id]
        n = self.by[id]; s = n["n"]
        for t in range(1, n["n"] + 1):
            for k in self.kids.get((id, t), []): s += self.sub(k)
        if id == "w_hub":
            for k in self.kids.get(("t_main", 1), []): s += self.sub(k)
        self.size[id] = s; return s

    # 들여쓰기 트리 (기준 틀: 줄은 +x · 자식은 +y) — (x, y) 에 놓고 다음 빈 줄을 돌려준다
    def lay(self, id, x, y, out, gap=0, nocont=(), kidsort=None, kids_override=None, indent0=2, start=None):
        n = self.by[id]; out[id] = (x, y)
        cur = y + 1 if start is None else start
        kids_t = {t: list(self.kids.get((id, t), [])) for t in range(1, n["n"] + 1)}
        if kids_override is not None: kids_t = kids_override
        cont = None
        last = kids_t.get(n["n"], [])
        if last and id not in nocont:
            cont = max(last, key=lambda k: (self.sub(k), -self.by[k]["z"]))
            last.remove(cont)
            cur = max(cur, self.lay(cont, x + n["n"], y, out, gap, nocont, kidsort))
        for t in range(n["n"], 0, -1):
            ks = kids_t.get(t, [])
            ks.sort(key=kidsort or (lambda k: (self.sub(k), self.by[k]["z"], self.by[k]["i"])))   # 작은 가지가 가까이 — 긴 줄기는 큰 가지 하나만
            for k in ks:
                ind = getattr(self, "ind", 1)
                cx = x + t + (indent0 - 1 if kids_override is not None else (0 if ind == "auto" else ind))   # 무기고 갈림 — 주포 쪽은 한 칸 더 띄움
                if ind == "auto":   # 🌳 11-15 밤 붙여 놓기 — 붙여 보고 · 안 되면 한 칸 띄우고 · 그래도 안 되면 다음 줄
                    c0 = cx; mo = getattr(self, "maxoff", 1); cur0 = cur
                    while True:
                        srcs = [(x + t - 1, y)] + ([out[f] for f in getattr(self, "extra_src", {}).get(k, []) if f in out] if cur - cur0 <= 2 else [])   # 다른 부모(✕) 선도 같이 본다 — 두 줄 넘게 밀리면 그건 포기
                        off = next((o for o in range(mo + 1) if not any(self.blocked(out, a, (c0 + o, cur), self.by[k]["n"]) for a in srcs)), None)
                        if off is not None: cx = c0 + off; break
                        cur += 1
                        if cur > y + 60: raise RuntimeError("줄이 끝없이 밀림 " + k)
                while self.blocked(out, (x + t - 1, y), (cx, cur), self.by[k]["n"]): cur += 1   # 곧은 선이 앞 형제 칸을 스치면 한 줄 띄움
                cur = self.lay(k, cx, cur, out, gap, nocont, kidsort) + gap
        return cur

    def blocked(self, out, a, b, n):
        occ = set()
        for id, (x, y) in out.items():
            for j in range(self.by[id]["n"]): occ.add((x + j, y))
        ax, ay = a; bx, by = b; L2 = (bx - ax) ** 2 + (by - ay) ** 2
        for cx in range(min(ax, bx), max(ax, bx) + 1):
            for cy in range(min(ay, by), max(ay, by) + 1):
                if (cx, cy) not in occ or (cx, cy) in (a, b): continue
                t = ((cx - ax) * (bx - ax) + (cy - ay) * (by - ay)) / L2
                if t <= 0 or t >= 1: continue
                ddx = ax + t * (bx - ax) - cx; ddy = ay + t * (by - ay) - cy
                if ddx * ddx + ddy * ddy < 0.09: return True
        return False

    def place(self, canon, origin, ex, ey):
        for id, (cx, cy) in canon.items():
            x = origin[0] + ex[0] * cx + ey[0] * cy; y = origin[1] + ex[1] * cx + ey[1] * cy
            self.pos[id] = (x, y, ex[0], ex[1])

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


def overlaps(ns, P):
    seen = {}; bad = []
    for n in ns:
        if n["ret"] or n["id"] == "t_main": continue
        x, y, dx, dy = P[n["id"]]
        for j in range(n["n"]):
            c = (x + dx * j, y + dy * j)
            if abs(c[0]) <= 1 and abs(c[1]) <= 1: bad.append((n["id"], c, "칩"))
            if c in seen and not (n["form"] and TL_form(ns, seen[c])): bad.append((n["id"], c, seen[c]))
            seen.setdefault(c, n["id"])
    return bad


def TL_form(ns, id):
    for n in ns:
        if n["id"] == id: return n["form"] is not None
    return False

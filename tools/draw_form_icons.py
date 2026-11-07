import math, sys
from PIL import Image, ImageDraw

S = 384            # 4x 로 그려서 96 으로 줄인다
W = 26             # 선 굵기 (96 에서 ≈ 6.5px — 기존 아이콘과 같게)
WHITE = (255, 255, 255, 255)

def new(): return Image.new('RGBA', (S, S), (0, 0, 0, 0))
def P(x, y): return (x * S / 96, y * S / 96)   # 96 좌표계로 쓴다

class C:
    def __init__(s): s.im = new(); s.d = ImageDraw.Draw(s.im)
    def line(s, pts, w=W):
        pts = [P(*p) for p in pts]
        s.d.line(pts, fill=WHITE, width=w, joint='curve')
        for p in (pts[0], pts[-1]): s.dot_px(p, w / 2)
    def dot_px(s, p, r): s.d.ellipse([p[0] - r, p[1] - r, p[0] + r, p[1] + r], fill=WHITE)
    def dot(s, x, y, r): s.dot_px(P(x, y), r * S / 96)
    def circ(s, x, y, r, w=W): s.d.ellipse([*P(x - r, y - r), *P(x + r, y + r)], outline=WHITE, width=w)
    def arc(s, x, y, r, a0, a1, w=W):
        s.d.arc([*P(x - r, y - r), *P(x + r, y + r)], a0, a1, fill=WHITE, width=w)
        for a in (a0, a1): s.dot(x + r * math.cos(math.radians(a)), y + r * math.sin(math.radians(a)), w / 2 * 96 / S)
    def poly(s, pts, fill=False, w=W):
        q = [P(*p) for p in pts]
        if fill: s.d.polygon(q, fill=WHITE)
        else: s.line(pts + [pts[0]], w)
    def arrow(s, x0, y0, x1, y1, head=13, w=W):
        s.line([(x0, y0), (x1, y1)], w)
        a = math.atan2(y1 - y0, x1 - x0)
        for da in (2.5, -2.5):
            s.line([(x1, y1), (x1 + head * math.cos(a + da), y1 + head * math.sin(a + da))], w)
    def bolt(s, x, y, k=1.0, fill=True):
        pts = [(x + 4 * k, y - 20 * k), (x - 10 * k, y + 3 * k), (x - 1 * k, y + 3 * k), (x - 4 * k, y + 20 * k), (x + 10 * k, y - 3 * k), (x + 1 * k, y - 3 * k)]
        s.poly(pts, fill=True)
    def star(s, x, y, r, n=8, fill=True, inner=0.45):
        pts = []
        for i in range(n * 2):
            rr = r if i % 2 == 0 else r * inner; a = math.pi * i / n - math.pi / 2
            pts.append((x + rr * math.cos(a), y + rr * math.sin(a)))
        s.poly(pts, fill=fill)
    def flake(s, x, y, r, w=W):
        for i in range(3):
            a = math.pi * i / 3
            s.line([(x - r * math.cos(a), y - r * math.sin(a)), (x + r * math.cos(a), y + r * math.sin(a))], w)
        for i in range(6):
            a = math.pi * i / 3; bx, by = x + r * 0.62 * math.cos(a), y + r * 0.62 * math.sin(a)
            for da in (0.7, -0.7): s.line([(bx, by), (bx + r * 0.3 * math.cos(a + da), by + r * 0.3 * math.sin(a + da))], int(w * 0.8))
    def out(s): return s.im.resize((96, 96), Image.LANCZOS)

def harpoon(c, x0=18, y0=78, x1=74, y1=22):
    c.line([(x0, y0), (x1, y1)])
    a = math.atan2(y1 - y0, x1 - x0); L = 18
    tip = (x1 + 6 * math.cos(a), y1 + 6 * math.sin(a))
    c.poly([tip, (x1 - L * math.cos(a) + 9 * math.cos(a + 1.57), y1 - L * math.sin(a) + 9 * math.sin(a + 1.57)), (x1 - L * math.cos(a) - 9 * math.cos(a + 1.57), y1 - L * math.sin(a) - 9 * math.sin(a + 1.57))], fill=True)

def missile(c, cx, cy, ang, L=34, w=W):
    a = math.radians(ang); dx, dy = math.cos(a), math.sin(a); nx, ny = -dy, dx
    bw = max(5, L * 0.16)
    hx, hy = cx + dx * L / 2, cy + dy * L / 2; tx, ty = cx - dx * L / 2, cy - dy * L / 2
    nose = (hx, hy); b1 = (hx - dx * L * 0.3 + nx * bw, hy - dy * L * 0.3 + ny * bw); b2 = (hx - dx * L * 0.3 - nx * bw, hy - dy * L * 0.3 - ny * bw)
    t1 = (tx + nx * bw, ty + ny * bw); t2 = (tx - nx * bw, ty - ny * bw)
    c.poly([nose, b1, t1, t2, b2], fill=True)
    for sgn in (1, -1):
        c.poly([(tx + dx * L * 0.3 + sgn * nx * bw, ty + dy * L * 0.3 + sgn * ny * bw), (tx - dx * L * 0.05 + sgn * nx * bw * 2.3, ty - dy * L * 0.05 + sgn * ny * bw * 2.3), (tx + sgn * nx * bw, ty + sgn * ny * bw)], fill=True)
    for k in (0.12, 0.24): c.dot(tx - dx * L * k, ty - dy * L * k, bw * (0.7 - k))

def burst(c, x, y, r, n=8, w=W):
    for i in range(n):
        a = 2 * math.pi * i / n
        c.line([(x + r * 0.45 * math.cos(a), y + r * 0.45 * math.sin(a)), (x + r * math.cos(a), y + r * math.sin(a))], w)

def lock(c, x, y, k=1.0):
    c.d.rectangle([*P(x - 9 * k, y - 2 * k), *P(x + 9 * k, y + 12 * k)], fill=WHITE); c.arc(x, y - 4 * k, 6 * k, 180, 360, int(W * 0.55))

ICONS = {}
def icon(name):
    def deco(f): ICONS[name] = f; return f
    return deco

# ── 형태 여섯 ──
@icon('f_harpoon')
def _(c): harpoon(c); c.arc(30, 66, 16, 100, 260, int(W * 0.7))
@icon('f_tesla')
def _(c): c.circ(48, 48, 32); c.bolt(48, 48, 1.15)
@icon('f_missile')
def _(c):
    missile(c, 48, 48, -45, 70)
@icon('f_frost')
def _(c): c.flake(48, 48, 34)
@icon('f_clus')
def _(c):
    c.circ(48, 48, 16)
    for i in range(4):
        a = math.pi / 4 + i * math.pi / 2; c.dot(48 + 32 * math.cos(a), 48 + 32 * math.sin(a), 7)
@icon('f_laser')
def _(c):
    c.d.rounded_rectangle([*P(8, 32), *P(30, 64)], radius=5 * S / 96, fill=WHITE)
    c.d.rectangle([*P(30, 42), *P(76, 54)], fill=WHITE)
    c.star(80, 48, 15, 6, inner=0.4)
@icon('fh_a')
def _(c):
    harpoon(c, 8, 48, 88, 48)
    c.line([(48, 26), (48, 70)], int(W * 0.6))
@icon('fh_b')
def _(c):
    harpoon(c, 10, 70, 56, 30)
    c.line([(66, 22), (80, 10)], int(W * 0.6)); c.line([(70, 30), (86, 30)], int(W * 0.6))
    c.arc(62, 62, 18, -40, 120, int(W * 0.7)); c.poly([(42, 74), (52, 62), (54, 80)], fill=True)
@icon('fh_c')
def _(c): c.arc(48, 46, 24, 180, 360); c.line([(24, 46), (24, 76)]); c.line([(72, 46), (72, 66)]); c.poly([(72, 80), (62, 64), (82, 64)], fill=True)
@icon('fh_x')
def _(c):
    for x in (22, 48, 74): c.line([(x, 14), (x, 56)]); c.poly([(x, 66), (x - 8, 52), (x + 8, 52)], fill=True)
    c.star(48, 80, 11, 4, inner=0.35)

# ── 전격 ──
@icon('ft_a')
def _(c):
    c.bolt(56, 48, 1.3)
    for y, L in ((34, 22), (50, 30), (66, 20)): c.line([(10, y), (10 + L, y)], int(W * 0.7))
@icon('ft_b')
def _(c): c.bolt(34, 36, 1.0); c.circ(66, 66, 16); c.dot(66, 66, 6)
@icon('ft_c')
def _(c): c.star(34, 38, 22, 8, inner=0.5); c.star(68, 64, 18, 8, inner=0.5)
@icon('ft_x')
def _(c):
    c.arc(34, 40, 16, 150, 300); c.arc(56, 32, 20, 200, 340); c.arc(70, 46, 14, 260, 90); c.line([(20, 56), (76, 56)])
    c.bolt(48, 74, 0.8)

# ── 미사일 ──
@icon('fm_a')
def _(c):
    for ang in (-130, -90, -50):
        a = math.radians(ang); c.arrow(48, 80, 48 + 50 * math.cos(a), 80 + 50 * math.sin(a), 14)
@icon('fm_b')
def _(c): missile(c, 40, 48, 0, 48); c.line([(70, 18), (70, 78)])
@icon('fm_c')
def _(c):
    missile(c, 30, 66, -45, 40)
    c.star(58, 38, 13, 8, inner=0.5); c.star(80, 16, 9, 8, inner=0.5)
@icon('fm_x')
def _(c):
    for ang in (-155, -122, -90, -58, -25):
        a = math.radians(ang); missile(c, 48 + 36 * math.cos(a), 84 + 36 * math.sin(a), ang, 30)
    c.dot(48, 84, 7)
@icon('ff_a')
def _(c): c.flake(56, 48, 26); [c.line([(8, y), (24, y)]) for y in (32, 48, 64)]
@icon('ff_b')
def _(c):
    c.poly([(48 + 34 * math.cos(math.pi / 3 * i + math.pi / 6), 48 + 34 * math.sin(math.pi / 3 * i + math.pi / 6)) for i in range(6)])
    c.line([(40, 18), (54, 40), (42, 54), (56, 78)], int(W * 0.8))
@icon('ff_c')
def _(c):
    c.poly([(48, 14), (64, 30), (58, 48), (64, 66), (48, 82), (32, 66), (38, 48), (32, 30)], fill=False, w=int(W * 0.7))
    c.line([(44, 30), (52, 48), (44, 66)], int(W * 0.5))
    for ang in (0, 180): a = math.radians(ang); c.arrow(48 + 26 * math.cos(a), 48, 48 + 44 * math.cos(a), 48, 9, int(W * 0.7))
@icon('ff_x')
def _(c):
    c.circ(48, 48, 38, int(W * 1.1)); c.flake(48, 48, 20, int(W * 0.7))
@icon('fc_a')
def _(c):
    c.line([(56, 12), (56, 84)], int(W * 0.6))
    for y in (28, 48, 68): c.dot(22, y, 6); c.line([(30, y), (82, y)], int(W * 0.6)); c.poly([(90, y), (80, y - 7), (80, y + 7)], fill=True)
@icon('fc_b')
def _(c): c.circ(48, 48, 30); c.circ(48, 48, 12); burst(c, 48, 48, 42, 4)
@icon('fc_c')
def _(c):
    c.dot(48, 16, 9); c.line([(48, 24), (28, 46)]); c.line([(48, 24), (68, 46)])
    for x in (28, 68): c.dot(x, 50, 7); c.line([(x, 56), (x - 12, 76)], int(W * 0.7)); c.line([(x, 56), (x + 12, 76)], int(W * 0.7)); c.dot(x - 12, 80, 5); c.dot(x + 12, 80, 5)
@icon('fc_x')
def _(c):
    c.dot(48, 48, 15)
    for i in range(10):
        a = 2 * math.pi * i / 10; c.dot(48 + 36 * math.cos(a), 48 + 36 * math.sin(a), 6 if i % 2 else 4)

# ── 레이저 ──
@icon('fl_a')
def _(c):
    c.d.rectangle([*P(8, 30), *P(88, 44)], fill=WHITE)
    for y, x1 in ((56, 70), (68, 52), (80, 34)): c.line([(10, y), (x1, y)], int(W * 0.6))
@icon('fl_b')
def _(c):
    c.circ(16, 48, 10)
    c.d.rectangle([*P(26, 42), *P(86, 54)], fill=WHITE)
    c.line([(26, 42), (82, 16)], int(W * 0.7)); c.line([(26, 54), (82, 80)], int(W * 0.7))
@icon('fl_c')
def _(c):
    c.d.rounded_rectangle([*P(10, 30), *P(62, 66)], radius=6 * S / 96, outline=WHITE, width=W); c.line([(70, 42), (70, 54)])
    c.d.rectangle([*P(18, 38), *P(36, 58)], fill=WHITE)
    lock(c, 78, 70, 1.0)
@icon('fl_x')
def _(c): c.d.rectangle([*P(36, 4), *P(60, 70)], fill=WHITE); c.star(48, 74, 22, 8, inner=0.4)

# ── 후기 ──
@icon('m3_gate')
def _(c):
    c.poly([(48 + 26 * math.cos(math.pi / 3 * i), 48 + 26 * math.sin(math.pi / 3 * i)) for i in range(6)], w=int(W * 0.7))
    c.circ(48, 48, 10, int(W * 0.6))
    for x0, y0, x1, y1 in ((48, 4, 48, 18), (48, 78, 48, 92), (4, 48, 18, 48), (78, 48, 92, 48)): c.line([(x0, y0), (x1, y1)], int(W * 0.7))
@icon('m3_twin')
def _(c): c.arrow(14, 34, 80, 34, 13); c.arrow(14, 62, 80, 62, 13)
@icon('m3_heat')
def _(c):
    c.poly([(26, 10), (36, 26), (38, 40), (30, 50), (16, 50), (10, 40), (14, 26), (20, 32)], fill=True)
    c.d.rounded_rectangle([*P(54, 40), *P(84, 86)], radius=6 * S / 96, outline=WHITE, width=int(W * 0.8)); c.line([(62, 32), (76, 32)], int(W * 0.7))
    c.arc(44, 54, 18, 200, 330, int(W * 0.6)); c.poly([(58, 48), (48, 44), (52, 56)], fill=True)
@icon('m3_awk')
def _(c):
    c.d.rounded_rectangle([*P(8, 34), *P(62, 62)], radius=6 * S / 96, outline=WHITE, width=W); c.line([(70, 42), (70, 54)])
    c.star(74, 26, 18, 4, inner=0.35)
@icon('m3_core')
def _(c):
    c.circ(48, 48, 18); c.dot(48, 48, 8)
    burst(c, 48, 48, 44, 8, int(W * 0.8))

# ── 11-08 주포 전용 14 ──
ICONS_MG = {}
def mg(name):
    def deco(f): ICONS_MG[name] = f; return f
    return deco
@mg('mg_push')
def _(c): c.dot(26, 48, 12); c.arrow(44, 48, 86, 48, 14); c.arc(26, 48, 22, 120, 240, int(W * 0.6))
@mg('mg_mark')
def _(c): c.circ(42, 54, 26); c.circ(42, 54, 9); c.star(74, 22, 14, 4, inner=0.35)
@mg('mg_chill')
def _(c): c.dot(30, 62, 13); c.flake(66, 34, 22, int(W * 0.75))
@mg('mg_link')
def _(c):
    c.dot(16, 70, 11); c.dot(80, 26, 11); c.line([(24, 64), (72, 32)], int(W * 0.45))
    c.bolt(48, 48, 0.75)
@mg('mg_crush')
def _(c):
    c.dot(48, 48, 9)
    for a in (45, 135, 225, 315):
        r = math.radians(a); c.arrow(48 + 40 * math.cos(r), 48 + 40 * math.sin(r), 48 + 20 * math.cos(r), 48 + 20 * math.sin(r), 9, int(W * 0.7))
@mg('mg_ember')
def _(c):
    c.poly([(66, 14), (78, 34), (80, 50), (72, 62), (58, 62), (50, 50), (52, 36), (60, 42)], fill=True)
    for x, r in ((40, 6), (26, 5), (14, 4)): c.dot(x, 70, r)
@mg('mg_gold')
def _(c): c.circ(48, 48, 32); c.circ(48, 48, 20, int(W * 0.55)); c.star(48, 48, 10, 4, inner=0.4)
@mg('mg_shard')
def _(c):
    c.poly([(48 + 22 * math.cos(math.pi / 3 * i + math.pi / 6), 52 + 22 * math.sin(math.pi / 3 * i + math.pi / 6)) for i in range(6)], w=int(W * 0.7))
    for x, y, a in ((18, 18, 30), (80, 20, -30), (84, 76, 200), (14, 80, 150)): c.poly([(x, y), (x + 10, y + 4), (x + 3, y + 11)], fill=True)
@mg('mg_arc')
def _(c): c.dot(16, 70, 10); c.dot(80, 26, 10); c.bolt(48, 48, 1.1)
@mg('mg_collapse')
def _(c):
    c.star(48, 48, 18, 8, inner=0.45)
    for a in (45, 135, 225, 315):
        r = math.radians(a); c.arrow(48 + 44 * math.cos(r), 48 + 44 * math.sin(r), 48 + 30 * math.cos(r), 48 + 30 * math.sin(r), 8, int(W * 0.6))
@mg('mg_drone')
def _(c):
    c.circ(34, 40, 12); c.line([(14, 28), (54, 28)], int(W * 0.6)); c.dot(14, 28, 5); c.dot(54, 28, 5)
    c.circ(70, 70, 14, int(W * 0.6)); c.dot(70, 70, 5)
@mg('mg_omen')
def _(c): c.dot(48, 48, 8); c.arc(48, 48, 22, 200, 340, int(W * 0.7)); c.arc(48, 48, 36, 210, 330, int(W * 0.7)); c.arc(48, 48, 22, 20, 160, int(W * 0.7)); c.arc(48, 48, 36, 30, 150, int(W * 0.7))
@mg('mg_echo')
def _(c): c.star(36, 50, 20, 8, inner=0.5); c.star(70, 30, 11, 8, inner=0.5); c.star(74, 70, 8, 8, inner=0.5)
@mg('mg_core')
def _(c):
    c.poly([(48 + 34 * math.cos(math.pi / 3 * i), 48 + 34 * math.sin(math.pi / 3 * i)) for i in range(6)], w=int(W * 0.7))
    c.dot(48, 48, 10); c.circ(48, 48, 20, int(W * 0.5))

if __name__ == '__main__':
    if len(sys.argv) > 3 and sys.argv[3] == 'mg': ICONS = ICONS_MG
    order = list(ICONS.keys())
    sheet = Image.new('RGBA', (96 * 8, 96 * ((len(order) + 7) // 8)), (0, 0, 0, 0))
    for i, k in enumerate(order):
        c = C(); ICONS[k](c); sheet.alpha_composite(c.out(), ((i % 8) * 96, (i // 8) * 96))
    sheet.save(sys.argv[1])
    prev = Image.new('RGBA', sheet.size, (20, 26, 40, 255)); prev.alpha_composite(sheet); prev.save(sys.argv[2])
    print(len(order), order)

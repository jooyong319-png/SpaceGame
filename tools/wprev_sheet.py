# 스킬 미리보기 시트 — Builds/wprev-1115/<장면>/NN.png (WprevCapture) 를 효과 쪽으로 잘라 6x3 시트로 (프레임 336x210 · 16:10)
# 사용: python tools/wprev_sheet.py [장면 ...] [--out 폴더]   (기본 출력: game/Assets/_Project/Resources/wprev)
import sys, os
from PIL import Image
B = 'C:/Make_Game/SalvageRun/Builds/wprev-1115/'
OUT = 'C:/Make_Game/SalvageRun/game/Assets/_Project/Resources/wprev/'
FW, FH = 336, 210
# 장면: (가운데 x 덧셈, y 덧셈, 자를 폭) — 가운데는 촬영 때 적은 scenes.txt 의 잔해 뭉치 자리 (화면 px)
CROP = {'w_rail':(-80,60,720),'f_clus':(-60,70,640),'f_missile':(-60,70,640),'w_orb':(0,0,380),'w_vac':(0,0,380),'w_holo':(60,40,420),'f_harpoon':(-40,60,520),'f_tesla':(-110,90,520),'f_frost':(-40,60,520),'f_laser':(-60,70,520),'k_after':(0,0,560),'o_mega':(640-938,330-266,760)}   # 장면별 (가운데 이동 x, y, 자를 폭)
def load():
    d = {}
    for ln in open(B + 'scenes.txt'):
        p = ln.split()
        if len(p) == 5: d[p[0]] = tuple(int(v) for v in p[1:])
    return d
def sheet(sid, spots):
    cx, cy, sw, sh = spots[sid]
    dx, dy, w = CROP.get(sid, (0, 0, 400))
    cx += dx; cy += dy; h = w * 10 // 16
    x0 = max(0, min(sw - w, cx - w // 2)); y0 = max(0, min(sh - h, cy - h // 2))
    o = Image.new('RGB', (FW * 6, FH * 3))
    for i in range(18):
        im = Image.open(B + '%s/%02d.png' % (sid, i)).convert('RGB').crop((x0, y0, x0 + w, y0 + h)).resize((FW, FH), Image.LANCZOS)
        o.paste(im, ((i % 6) * FW, (i // 6) * FH))
    return o
if __name__ == '__main__':
    a = [x for x in sys.argv[1:]]
    out = OUT
    if '--out' in a: i = a.index('--out'); out = a[i + 1] + '/'; del a[i:i + 2]
    os.makedirs(out, exist_ok=True)
    spots = load()
    for sid in (a or list(spots)):
        sheet(sid, spots).save(out + sid + '.png'); print(sid)

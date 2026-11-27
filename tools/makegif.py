# 연속 촬영(Builds/aspect/gif/<장면>_NN.png + <장면>.txt) → 움직이는 곳을 잘라 GIF
import sys, os, glob
import numpy as np
from PIL import Image

src, out = sys.argv[1], sys.argv[2]
ONLY = sys.argv[3].split(',') if len(sys.argv) > 3 and sys.argv[3] != 'all' else None; CROP = len(sys.argv) > 4 and sys.argv[4] == 'crop'   # 🔴 11-28 사장님: 기본은 화면 전체 원본 크기 (자르지 말 것)
os.makedirs(out, exist_ok=True)
CW, CH = 960, 540
for txt in sorted(glob.glob(os.path.join(src, '*.txt'))):
    name = os.path.basename(txt)[:-4]
    if ONLY and name not in ONLY: continue
    files = sorted(glob.glob(os.path.join(src, name + '_[0-9][0-9].png')))
    if len(files) < 3: print('skip', name, len(files)); continue
    rows = [l.split() for l in open(txt).read().splitlines() if l.strip()]
    ts = [float(r[0]) for r in rows]
    pts = [tuple(float(v) for v in q.split(',')) for r in rows for q in r[1:]]
    ims = [Image.open(f).convert('RGB') for f in files]
    W, H = ims[0].size
    lum = np.stack([np.asarray(im.convert('L').resize((W // 2, H // 2)), dtype=np.int16) for im in ims])
    diff = lum.max(0) - lum.min(0)
    m = (diff > 60).astype(np.int32)
    ii = np.pad(m.cumsum(0).cumsum(1), ((1, 0), (1, 0)))
    bw, bh = CW // 2, CH // 2
    box = ii[bh:, bw:] - ii[:-bh, bw:] - ii[bh:, :-bw] + ii[:-bh, :-bw]
    by, bx = np.unravel_index(np.argmax(box), box.shape)
    x0, y0 = int(bx * 2), int(by * 2)
    pts = [q for q in pts if 0 <= q[0] < W and 0 <= q[1] < H]
    if pts:
        cx = float(np.median([q[0] for q in pts])); cy = float(np.median([q[1] for q in pts]))
        x0 = int(min(max(cx - CW / 2, 0), W - CW)); y0 = int(min(max(cy - CH / 2, 0), H - CH))
    x1, y1 = x0 + CW, y0 + CH
    if not CROP: x0, y0, x1, y1 = 0, 0, W, H
    src_kind = 'pos' if pts else 'diff'
    fr = []
    for im in ims:
        c = im.crop((x0, y0, x1, y1))
        fr.append(c.quantize(colors=160, method=Image.Quantize.MEDIANCUT))
    n = min(len(fr), len(ts))
    dur = [max(20, int(round((ts[i + 1] - ts[i]) * 1000))) for i in range(n - 1)] + [700]
    p = os.path.join(out, name + '.gif')
    fr[0].save(p, save_all=True, append_images=fr[1:n], duration=dur, loop=0, optimize=True, disposal=1)
    print(name, src_kind, n, 'frames', (x0, y0, x1, y1), fr[0].size, os.path.getsize(p) // 1024, 'KB')

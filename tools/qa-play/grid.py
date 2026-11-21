import sys
from PIL import Image, ImageDraw
src, dst = sys.argv[1], sys.argv[2]
im = Image.open(src).convert('RGB').resize((1280, 720))
ov = Image.new('RGBA', im.size, (0, 0, 0, 0)); d = ImageDraw.Draw(ov)
for x in range(0, 1280, 80):
    d.line([(x, 0), (x, 720)], fill=(0, 255, 255, 70), width=1)
    d.rectangle([x + 1, 0, x + 30, 11], fill=(0, 0, 0, 170)); d.text((x + 2, 0), str(x), fill=(0, 255, 255, 255))
for y in range(0, 720, 80):
    d.line([(0, y), (1280, y)], fill=(0, 255, 255, 70), width=1)
    d.rectangle([0, y + 1, 26, y + 12], fill=(0, 0, 0, 170)); d.text((1, y + 1), str(y), fill=(0, 255, 255, 255))
Image.alpha_composite(im.convert('RGBA'), ov).convert('RGB').save(dst)

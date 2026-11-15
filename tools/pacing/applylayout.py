# 🌳 11-15 새 자리(id|x|y|dx|dy)를 SweepSim.Data.cs 의 Layout 줄에 쓴다 — x · y · dx · dy 만 (par · tile · 주석 그대로)
# 11-15 밤 BOM · 줄바꿈(CRLF)도 그대로 둔다 (전에는 LF 로 바뀌어 파일 전체가 바뀐 것처럼 보였다)
import sys, re
src, posf = sys.argv[1], sys.argv[2]
pos = {l.split("|")[0]: tuple(map(int, l.strip().split("|")[1:])) for l in open(posf, encoding="utf-8") if l.strip()}
raw = open(src, "rb").read()
bom = raw[:3] == b"\xef\xbb\xbf"; crlf = b"\r\n" in raw
s = raw.decode("utf-8-sig").replace("\r\n", "\n")
pat = re.compile(r'(\{ "([A-Za-z0-9_]+)", new TreeSpot \{ par = "[^"]*", tile = -?\d+, )x = -?\d+, y = -?\d+, dx = -?\d+, dy = -?\d+( \} \})')
done = set()
def rep(m):
    id = m.group(2)
    if id not in pos: return m.group(0)
    x, y, dx, dy = pos[id]; done.add(id)
    return f"{m.group(1)}x = {x}, y = {y}, dx = {dx}, dy = {dy}{m.group(3)}"
s2 = pat.sub(rep, s)
miss = set(pos) - done
print("바꾼 칸", len(done), "못 찾은 칸", sorted(miss))
if crlf: s2 = s2.replace("\n", "\r\n")
open(src, "wb").write((b"\xef\xbb\xbf" if bom else b"") + s2.encode("utf-8"))

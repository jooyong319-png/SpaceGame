# 번역(Loc.T · Loc.TC)을 거치지 않는 한국어 글자 찾기 — 영어 화면에 한국어가 새는 곳 후보.
# 나온 줄은 눈으로 본다: Loc.En ? 영어 : 한국어 로 갈라 둔 곳은 괜찮다 (10-12 다듬기 루프 · 41줄 모두 괜찮음)
import re, glob, os, sys
os.chdir(r'C:/Make_Game/SalvageRun/game/Assets/_Project/Scripts/Orbit')
BS = chr(92)
hits = []
for f in glob.glob('**/*.cs', recursive=True):
    if 'Editor' in f:
        continue
    for i, line in enumerate(open(f, encoding='utf8'), 1):
        out = ''; ins = False; j = 0
        while j < len(line):
            c = line[j]
            if c == '"' and (j == 0 or line[j-1] != BS):
                ins = not ins
            if not ins and line[j:j+2] == '//':
                break
            out += c; j += 1
        for m in re.finditer(r'"((?:[^"' + BS + BS + ']|' + BS + BS + '.)*)"', out):
            s = m.group(1)
            if not re.search('[가-힣「」]', s):
                continue
            pre = out[max(0, m.start()-12):m.start()]
            if re.search(r'Loc\.T\($|Loc\.TC\($', pre):
                continue
            hits.append((f, i, s[:50], pre.strip()[-12:]))
for h in hits:
    print(h)
print(len(hits))

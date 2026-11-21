#!/bin/bash
# 사용: loop.sh 시작차례 끝차례
Q=/c/Users/user/AppData/Local/Temp/claude/7a27e2a7e8b74727/3f3aed19-4c63-4215-8635-1b53076846a2/scratchpad/qa; D=${QA_D:-$Q/run1}; H=$D/history.md
a=$1; b=$2; touch $H
for ((t=a; t<=b; t++)); do
  p=$(printf "t%03d" $((t-1))); n=$(printf "t%03d" $t)
  [ -f $D/$p.png ] || { echo "사진 없음 $p"; exit 1; }
  python -I $Q/grid.py $D/$p.png $D/${p}_g.png || exit 1
  { cat $Q/brief.txt; echo; echo "== 지난 차례들 (네가 쓴 기록, 최근 12개)"; tail -n 90 $H | awk '/^## /{c++} {print}' ; echo; echo "== 이번은 차례 $t. 첨부 사진이 지금 화면이다."; } > $Q/prompt.txt
  codex exec --skip-git-repo-check -s read-only -m gpt-6-sol -c model_reasoning_effort=medium -C $Q -i $D/${p}_g.png -o $Q/ans.txt - < $Q/prompt.txt > $Q/codex.log 2>&1
  ans=$(cat $Q/ans.txt 2>/dev/null)
  act=$(echo "$ans" | grep -m1 '^ACTIONS:' | sed 's/^ACTIONS:[ ]*//')
  [ -z "$act" ] && { echo "행동 없음 차례 $t"; echo "$ans" | tail -5; exit 1; }
  { echo "## 차례 $t"; echo "$ans" | grep -v '^ACTIONS:'; echo "ACTIONS: $act"; } >> $H
  echo "$act" | grep -qi '^quit\|| *quit' && { echo "GPT 끝냄 차례 $t"; exit 0; }
  rm -f $D/done.txt; echo "$act" | tr '|' '\n' | sed 's/^ *//;s/ *$//' | grep -v '^$' > $D/cmd.tmp; echo "shot $n" >> $D/cmd.tmp; mv $D/cmd.tmp $D/cmd.txt
  for i in $(seq 1 700); do [ -f $D/done.txt ] && break; sleep 1; done
  [ -f $D/done.txt ] || { echo "사진 안 옴 차례 $t"; exit 1; }
  st=$(cut -f2 $D/done.txt); echo "(결과 상태: $st)" >> $D/state.log; echo "차례 $t · $act · $st"
done

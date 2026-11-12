# 11-10 성장 재배치 검증

`hand-1110.tsv`는 공유 폴더 로그에서 11월 10일의 33판만 추출한 입력이다. 이전 날짜를 섞지 않았다. 입력 좌표·모든 장비·강화 상태가 없어 완전한 플레이 재현은 아니다.

- `nodes-before.tsv`, `nodes-after.tsv`: 변경 전후 실효 가격. after에는 단계별 해금 지역과 단계 구매 비용을 추가했다. 12는 무한 궤도다.
- `tests-final.txt`: 12씨앗, 퍼징, 저장·관문·형태·성장 정책 검사 결과.
- `progression-check-final.txt`: 연료 회복 총량까지 포함한 최종 성장 검사.
- `controlled-final.tsv`: 정해진 장비에서 관문에 지속 조준한 실험. 일반 공격 피해를 보기 위해 이 실험에서만 관문을 죽지 않게 하고 최대 체력 비례 피해를 최소화했다. 경제 진행 시뮬이 아니다.
- `gate-clearance-final.tsv`: 실제 관문 체력을 사용하는 213개 조합. 3회 출동까지 확인. 주포 6형태와 보조 무기 경로, 지역별 공개된 강화로 만든 고정 장비이며 실제 구매 예산을 시뮬하지 않는다. 일부 보조 조합은 지원 장비 없이 통과하지 못하므로 모든 빌드의 동등 난이도를 보장하지 않는다.
- `unity-compile-final.txt`: Unity 프로젝트의 라이브러리 참조를 이용한 전체 런타임 C# 컴파일. 에디터 화면 QA와는 구분한다.

재실행:

```powershell
dotnet run -c Release --project tools/pacing -- progression
dotnet run -c Release --project tools/pacing -- progression-check
dotnet run -c Release --project tools/pacing -- progression-bench
dotnet run -c Release --project tools/pacing -- progression-gates
dotnet run -c Release --project tools/pacing -- test 12
```

`before-*.txt`, `after-*-v*.txt`는 기존 휴리스틱 봇 비교 기록이다. 사람 난이도·재미·클리어 시간을 판정하는 근거로 쓰지 않는다. 기존 봇은 싼 스킬을 우선 구매하고, 전체 주포 피해를 관문 피해처럼 판단하며, 표식에 반응하면서 관문 조준을 바꾼다. 벌이를 인위적으로 곱해 사람 수준으로 간주하는 방법도 이번 최종 수치의 검증 기준으로 쓰지 않았다.

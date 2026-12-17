# 스킬과 보스 동작 비교

.NET 10 SDK가 설치된 환경에서 저장소 루트인 `SalvageRun`에서 실행한다. Unity를 열거나 실제 저장 파일을 바꾸지 않는다.

```powershell
dotnet run --project tools/check-gameplay -c Release
```

인수 없이 실행하면 가격이 유효한지, 지정한 패턴에 진입해 제한 시간 안에 끝나는지 등을 확인한다. 리팩토링 전후의 결과를 비교하려면 **수정 전**에 첫 명령을 실행해 기록한 뒤 **수정 후**에 두 번째 명령을 실행한다.

```powershell
dotnet run --project tools/check-gameplay -c Release -- --record tools/check-gameplay/before.trace
dotnet run --project tools/check-gameplay -c Release -- --compare tools/check-gameplay/before.trace
```

- 기록할 때 같은 이름의 파일이 있으면 중단한다. 새 기준을 잡으려면 다른 파일명을 쓴다. 이 폴더의 `.trace` 파일은 Git에서 제외한다.
- 비교할 때 전체 행 수 또는 처음으로 달라진 행을 보고하고 실패 코드로 종료한다. 시드와 입력을 고정하고 계산 결과를 그대로 대조하므로 같은 OS와 .NET 버전에서 실행한다.
- 각 행성까지 순서대로 연 상태에서 함선 3종의 루트 순서, 슬롯 번호, 레벨별 가격, 구매 상태를 수집한다. 삭제된 가게의 환급용 가격도 기록한다.
- 보스는 기본 함선으로 각 패턴을 강제 실행한다. 개입하지 않는 경우와 표적을 따라 대응하는 경우에 대해 0.05초씩 최대 300회 진행하며 보스·표적·연료·이벤트의 변화를 SHA-256으로 요약한다. 패턴을 강제하므로 실제 배정 빈도는 평가하지 않는다.
- 이 검사는 시뮬레이션을 비교한다. 화면과 소리, 저장 파일 로딩, 조작감은 Unity에서 별도로 검증한다.

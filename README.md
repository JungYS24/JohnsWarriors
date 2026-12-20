# 존스 워리어즈 · 용병주식회사

Unity Hub에서 프로젝트 루트를 6000.3.11f1로 열고 Assets/_JonesWarriors/Scenes/Outpost.unity에서 Play를 누른다. Windows 빌드는 Builds/Windows/JohnsWarriors.exe다. [개발 관제실](Docs/HQ/README.md)

## 거점
WASD와 방향키로 이동하고 휠로 확대한다. 용병을 선택해 상태와 관계를 확인한다. S1에서 치료를 요청하거나 퇴사를 확정할 수 있다. 퇴사 시 경과한 근무일의 미지급 급여를 정산하고 기본 장비 1세트를 반환한다. 고용은 아직 지원하지 않는다. 거점에서 식량과 약품을 구매하거나 검 제작과 숙소 증축을 주문할 수 있다.

## 반복 의뢰
파견 탭에서 지역과 용병 2~3명을 고르고 다음 날 출발을 예약한다. 식량은 인원×일수에 예비 2식을 더하고 의약품 1개를 사용한다. 동시에 한 건만 진행한다. 귀환 후 다음 의뢰 준비를 누른다.

|지역|의뢰|기간|선불 / 완료|
|---|---|---|---|
|아르칸달|사무소 물자 회수|1일|30 / 70|
|라쿨러스|상단 호송|2일|90 / 210|
|헤이븐|초급 마물 조사|2일|90 / 270|

라쿨러스는 통행료 12실링과 검문을 적용한다. 헤이븐은 신뢰 40 이상이 필요하다. 첫날 S2에 전투 화면으로 전환한다. 다음 라운드 전에 방침을 바꾸거나 철수를 요청할 수 있다. 전투는 최대 12라운드다. 실패하면 선불을 회수하고 부족분은 채무가 된다.

## 저장과 이전
슬롯 1~3을 선택해 저장하거나 불러온다. Unity persistentDataPath 아래 outpost-번호.json과 직전 .bak을 사용한다. v3 파일은 불러올 때 메모리에서 v4로 변환한다. 기록 탭의 이전 버전 기록 불러오기는 PlayerPrefs의 v2, v1, 시계 전용 순으로 첫 기록을 불러온다. 현재 진행을 먼저 저장하고 이전한 뒤 빈 슬롯에 저장한다. 시계 전용 기록의 나머지 상태는 신규 기본값이다.

## 검증
에디터를 닫고 루트에서 다음 PowerShell 명령을 실행한다.

    & "C:/Program Files/Unity/Hub/Editor/6000.3.11f1/Editor/Unity.exe" -batchmode -nographics -quit -projectPath . -executeMethod SpikeBuild.Run -logFile Logs/verify.log

Windows 플레이어에 -batchmode -jwSmoke 또는 -batchmode -jwCampaign을 전달한다. 두 검사는 자동 종료한다. 한글은 Windows 맑은 고딕을 우선 사용한다. 거점과 전투는 직교 카메라와 2D SpriteRenderer를 사용한다. Art/Roster.png의 3열 2행 투명 시트와 Camp.png, Pass.png를 Play 진입 시 연결한다. 인물의 발 위치로 깊이를 정하고 거점 카메라 이동 시 배경에 시차를 준다.

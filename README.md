# 존스 워리어즈 · 용병주식회사
Unity Hub에서 이 폴더를 6000.3.11f1로 열고 Assets/_JonesWarriors/Scenes/Outpost.unity에서 Play를 누른다.

WASD 또는 방향키로 이동하고 휠로 확대한다. 용병을 클릭하면 번호와 선택 표시가 나온다. Pause와 1x~3x로 시간을 조절한다. Save와 Load는 시계, 용병 5명, 행동과 경제 상태를 로컬에 저장하고 복원한다. 구 시계 전용 저장은 불러오지 않는다. S1에서 부상자를 선택하면 치료를 요청할 수 있다.

[개발 관제실](Docs/HQ/README.md)

## 빌드
에디터를 닫고 프로젝트 루트에서 PowerShell로 실행한다.

    & "C:/Program Files/Unity/Hub/Editor/6000.3.11f1/Editor/Unity.exe" -batchmode -quit -projectPath . -executeMethod SpikeBuild.Run -logFile Logs/check.log

Assets와 .meta, Packages, ProjectSettings를 함께 추적한다. 빌드·캐시·로그·개인 저장 데이터는 제외한다.


## 거점 운영
오른쪽에서 용병을 고르면 현재 행동, 신뢰도와 해당 용병이 동료에게 갖는 호감도가 명단 순으로 표시된다. S2에는 훈련과 치료를 배정하고 S3에는 서로 대화할 수 있는 용병끼리 짝을 짓는다.

Forge sword는 철괴 3개와 10실링으로 4슬롯 뒤 검을 완성한다. Expand는 목재 15개와 250실링으로 8슬롯 뒤 숙소 정원을 10명으로 늘린다. 신규 고용은 아직 지원하지 않는다.

## 호송과 사건
Escort 탭에서 2~3명을 고르고 Safe, Balanced, Bold 중 방침을 정한다. Depart next morning으로 다음 날 출발을 예약한다. 출발 시 인당 2식과 예비 2식, 의약품 1개, 통행료 12실링이 필요하다. 검문에서 허가증 제시를 선택하면 추가 비용이 없다. 거절하면 실패한다.

첫날 S2에 최대 12라운드를 즉시 계산한다. Escort에서 전투 기록을 확인한다. Withdraw는 당일 마감에 귀환한다. 실패·철수 시 선불 90실링을 반환하고 부족액은 채무가 된다. 한 게임에 호송 한 건을 지원한다.

Log에서 사건과 미지급 급여를 확인한다. 선택창이 뜨면 시간이 멈춘다. Slot 버튼으로 1~3번을 선택한 뒤 Save 또는 Load를 누른다. Unity persistentDataPath의 outpost-번호.json을 사용한다. 주 파일 손상 시 직전 .bak으로 복구하며 기존 PlayerPrefs 저장은 별도로 유지한다.

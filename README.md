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

Queue escort는 다음 날 첫 세 명을 2일간 파견한다. 출발 전까지 취소할 수 있다. 전투 없는 단일 성공 경로이며 출발 시 8식, 의약품 1개와 통행료 12실링이 필요하다. 기존 v1 저장은 보존하며 v2에서 자동으로 읽지 않는다.

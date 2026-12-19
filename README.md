# 존스 워리어즈 · 용병주식회사
Unity Hub에서 이 폴더를 6000.3.11f1로 열고 Assets/_JonesWarriors/Scenes/Outpost.unity에서 Play를 누른다.

WASD 또는 방향키로 이동하고 휠로 확대한다. 용병을 클릭하면 번호와 선택 표시가 나온다. Pause와 1x~3x로 시간을 조절한다. Save와 Load는 시계, 용병 5명, 행동과 경제 상태를 로컬에 저장하고 복원한다. 구 시계 전용 저장은 불러오지 않는다. S1에서 부상자를 선택하면 치료를 요청할 수 있다.

[개발 관제실](Docs/HQ/README.md)

## 빌드
에디터를 닫고 프로젝트 루트에서 PowerShell로 실행한다.

    & "C:/Program Files/Unity/Hub/Editor/6000.3.11f1/Editor/Unity.exe" -batchmode -quit -projectPath . -executeMethod SpikeBuild.Run -logFile Logs/check.log

Assets와 .meta, Packages, ProjectSettings를 함께 추적한다. 빌드·캐시·로그·개인 저장 데이터는 제외한다.



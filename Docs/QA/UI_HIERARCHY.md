# 용병주식회사 UI 편집 안내

## 씬 열기

1. Unity 6000.3.11f1에서 `Assets/_JonesWarriors/Scenes/Outpost.unity`를 연다. UI가 이미 저장돼 있으므로 바로 Play할 수 있다.
2. Play를 끄고 Hierarchy의 `UI_Root > Canvas_Main`을 선택한다. Scene 뷰에서 2D를 켜고 F를 눌러 화면에 맞춘다. Game 뷰의 해상도를 바꾸면서 배치를 확인한다.
3. 디자인은 Play를 끈 상태에서 수정하고 Ctrl+S로 저장한다. 게임 배경과 캐릭터는 Play 중에 표시된다.

| 경로 | 편집 대상 |
| --- | --- |
| EventSystem | 기존 Input Manager용 StandaloneInputModule |
| UI_Root | OutpostUI의 화면별 참조 목록 |
| Canvas_Main | Screen Space Overlay, CanvasScaler 1024 × 720 Expand, GraphicRaycaster |
| HUD · 거점 | 재화, 시설 표지, 선택 용병, 카메라 안내 |
| HUD · 거점 > 관리 패널 | 탭과 01 거점, 02 파견, 03 기록, 04 데모, 05 운영 |
| Battle · 전투 | 라운드, 방침, 철수, 양측 체력과 기록 |
| Popups · 사건 | 사건 선택창, 수락과 거절 |
| System · 시간과 저장 | 시간, 배속, 저장·불러오기, 슬롯, 알림, 일시정지 창 |

## 편집 요령

- 탭을 편집할 때 현재 페이지를 끄고 원하는 페이지를 켠다. 각 페이지의 Viewport > Content에서 행을 편집한다. 목록 간격은 Vertical Layout Group, 행 높이는 Layout Element의 Min Height에서 조절한다.
- 채용 카드는 05 운영의 채용 후보 01~03이다. 게임에서는 숙소 정원이 남을 때에만 나타난다. 슬롯 번호와 배열 순서를 유지한다.
- 전투를 편집할 때 HUD · 거점을 끄고 Battle · 전투를 켠다. 사건 선택창과 일시정지 창은 각각 해당 자식의 활성 체크박스로 확인한다. 작업 후 거점과 01 페이지만 켜 두고 전투, 선택 용병, 사건 선택창, 알림, 일시정지 창은 끈다.
- 위치와 스타일은 Rect Transform, Image, Text에서 편집한다. 시설 표지의 위치는 플레이 중 카메라를 따라간다. 시간, 가격, 용병 이름 등 상태 문구는 실행 중 갱신된다. 기본 한글 글꼴은 시스템에서 읽는다. 별도 글꼴 에셋을 지정하면 해당 글꼴을 우선한다.
- Outpost 컴포넌트의 Ui가 UI_Root를 가리킨다. 버튼 리스너는 실행 시 InterfaceController, CompanyPanel, DemoPanel에서 연결한다. Inspector의 On Click 목록이 비어 있어도 정상이다. 같은 이벤트를 수동으로 추가하면 두 번 실행될 수 있다.

## 생성과 복구

`Tools > 용병주식회사 > Generate UI Hierarchy`는 Outpost가 있는 활성 씬에서 실행한다. 루트가 없으면 UI를 만들고 기존 루트가 있으면 배치를 보존하면서 연결을 검사한다. 중복 루트나 누락된 하위 참조가 있으면 콘솔에 오류를 표시한다. 개별 요소를 지웠다면 Undo 또는 씬 백업으로 복구한다. 이 메뉴는 기존 디자인을 덮어쓰지 않는다.

## 확인 항목

- [ ] Play 전 EventSystem, UI_Root, Canvas_Main이 각각 하나이고 한글이 표시된다.
- [ ] 관리 탭은 한 번에 하나씩 열린다. 목록 스크롤과 지도 줌이 서로 간섭하지 않는다.
- [ ] 일시정지와 계속하기, 저장 슬롯 변경, 의뢰 지역과 용병 편성, 상세 정보가 작동한다.
- [ ] 사건 선택과 전투 진입 및 복귀 시 패널이 전환된다. 채용 후 같은 슬롯이 중복 생성되지 않는다.

## 이전 구조와 검증

Outpost.OnGUI가 시간·저장·재화·거점·파견·기록·사건을 담당했다. CompanyPanel, DemoPanel, BattleStage, Headquarters가 나머지 화면을 IMGUI로 그렸고 GuildArt가 GUI 스킨을 복제했다. 기존 씬에는 Canvas와 EventSystem이 없었다. 적과 그림자, 마력 효과는 월드 스프라이트로 유지한다.

Windows 플레이어 검사 옵션은 `-batchmode -jwSmoke`, `-batchmode -jwCampaign`, `-jwLayout -screen-fullscreen 0`이다. 화면 검사는 1920 × 1080 이상 모니터에서 실행한다. 실제 버튼 중앙의 UI 레이캐스트와 클릭 이벤트를 검사한다.

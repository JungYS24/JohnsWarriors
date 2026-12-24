# 캐릭터 Spine 리소스

용병은 무작위로 생성할 예정이다. 고정 주인공 레일라의 Spine Editor 4.3 내보내기 파일은 Leila 폴더에 보관한다.
Leila 폴더에는 Leila.skel.bytes 또는 Leila.json 중 하나와 Leila.atlas.txt, 아틀라스가 참조하는 PNG를 함께 넣는다.
Unity가 만든 SkeletonDataAsset을 별도 테스트 씬에 드래그하고 SkeletonAnimation으로 동작을 미리 본다.
오른쪽을 보는 자세, 발밑 원점, 100픽셀당 1 Unity 단위를 초기 기준으로 권장한다.
기본 동작 이름 제안은 idle, walk, attack, hit이다. 기존 데모는 계속 스프라이트를 사용한다.

Unity 메뉴 Johns Warriors > Spine > 런타임 재생 검사로 임시 뼈의 이동을 검증한다.
콘솔에 JW SPINE PASS가 표시되면 통과다. 이 검사는 캐릭터 텍스처나 아틀라스를 사용하지 않는다.

공식 설치 안내 https://esotericsoftware.com/spine-unity-download

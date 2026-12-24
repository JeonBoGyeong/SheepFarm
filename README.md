# 솜사탕 양 목장 (MVP)

Unity 6로 만든 양 목장 게임의 1단계 시제품입니다.

![목장](Docs/preview-farm.png)

![건설](Docs/preview-build.png)

![작물 고르기](Docs/preview-crops.png)

![양 뽑기](Docs/preview-gacha.png)

## 처음 실행하기

1. **내려받기** — 이 페이지 위쪽의 초록색 `Code` 버튼 → `Download ZIP` → 압축 풀기.
2. **Unity Hub에 추가** — `Projects` → `Add` → `Add project from disk` → 압축을 푼 폴더 선택. (`Assets` 폴더가 바로 보이는 폴더여야 합니다.)
3. **버전 선택** — 프로젝트를 클릭했을 때 "버전이 없다"고 나오면 Unity `6000.3.21f1`을 설치하세요. 팀원 모두 같은 버전을 써야 합니다. 처음 열 때는 몇 분 걸립니다.
4. **씬 열기** — 아래쪽 Project 창에서 `Assets > Scenes > Main` 더블클릭.
5. **재생** — 위쪽 가운데 ▶ 버튼. 다시 누르면 멈춥니다.

재생 전에는 화면이 비어 있는 것이 정상입니다. 목장은 ▶를 누르는 순간 만들어집니다.

`Game` 탭 위쪽의 비율 메뉴는 `Free Aspect` 또는 `16:9`로 두세요.

## 조작법

처음에는 양 한 마리만 있는 빈 땅에서 시작합니다. (테스트용으로 10,000골드를 가지고 시작)

- **경작지 설치:** 왼쪽 아래 `건설` → `경작지` 카드 → 미리보기를 끌거나 원하는 칸을 눌러 옮기기 → 초록색이면 체크 버튼. 이어서 계속 지을 수 있고 `X`를 누르면 끝남
- **작물 심기:** 빈 밭 누르기 → 반원으로 펼쳐진 작물을 누른 채 밭 위를 쓱 훑기 (톡 누르면 그 밭 한 칸만)
- **작물 변경:** 자라는 밭 누르기 → `작물 변경`
- **수확:** 반짝이는 밭 위를 누른 채로 쓱 훑기 → 작물이 양의 입으로 날아감
- **양 데려오기:** `뽑기` → `양 데려오기`. 상단에 마릿수(예: 2/5)가 표시됨
- **카메라 이동:** 빈 땅을 누른 채로 끌기
- **퀘스트 보상:** 오른쪽 위 퀘스트가 초록색으로 반짝이면 누르기 (진행 중에 누르면 할 일을 안내)
- **보너스:** 20~30초마다 지나가는 열기구 누르기

## 양의 동작 보기

![양 동작](Docs/sheep-motions.gif)

1. Project 창에서 `Assets > Scenes > SheepMotion` 더블클릭 → ▶
2. 아래쪽 버튼으로 동작을 고르고, 왼쪽 위 `-` `+`로 재생 속도와 털의 느낌을 바꿔 봅니다. (여기서 바꾼 값은 저장되지 않습니다. 마음에 드는 숫자를 Claude에게 알려 주세요.)
3. 게임으로 돌아가려면 `Assets > Scenes > Main` 더블클릭.

**동작을 직접 고치려면:** ▶를 끈 상태에서 `Assets > Resources > Sheep` 프리팹을 더블클릭 → 메뉴 `Window > Animation > Animation` → Hierarchy에서 맨 위 `Sheep` 선택 → Animation 창 왼쪽 위에서 동작 선택(Idle, Walk, Run, Jump, Shake, Eat).

**재생 속도와 털의 느낌을 고치려면:** 같은 프리팹에서 맨 위 `Sheep`을 선택하고 Inspector의 `Sheep Rig`에서 `Base Speed`(재생 속도), `Wool Float`(둥실거림), `Wool Bounce`(출렁임)를 조절합니다. SheepMotion 화면에 보이는 숫자와 같습니다.

## 직접 바꿔 보기

- **숫자(작물별 시간·해금 레벨, 경작지 가격, 시작 골드, 뽑기 가격, 최대 마릿수 등):** Project 창에서 `Assets > Resources > GameConfig`를 클릭하면 오른쪽 Inspector에서 고칠 수 있습니다. 작물은 `Crops` 목록에 있고, 줄을 추가하면 새 작물이 됩니다. 이름 위에 마우스를 올리면 설명이 나옵니다.
- **그림:** `Assets/Resources/Art`의 PNG를 **같은 이름, 같은 크기**의 파일로 덮어쓰면 됩니다. 원본 벡터 그림은 `ArtSource`에 있습니다. 양의 파츠 그림은 `Assets/Sheep/Parts`에 있습니다.
- **수확 후 자동 다시 심기:** `GameConfig`의 `Auto Replant`를 끄면 매번 직접 심어야 합니다.
- **건설할 수 있는 땅 크기:** `Assets/Scripts/World/IsoGrid.cs`의 `Radius`.

## 새 화면을 만들 때의 규칙

모든 창은 `Assets/Scripts/UI/Window.cs`를 상속합니다. 팝업은 오른쪽 위에 X 버튼, 전체 화면은 오른쪽 위에 뒤로가기 버튼이 자동으로 붙습니다.

## 문제가 생기면

아래쪽 `Console` 창의 **빨간색 메시지**를 복사해서 Claude에게 붙여넣어 주세요.

## 아직 없는 것

저장(껐다 켜면 처음부터), 구조물 설치, 설치한 경작지 옮기기·철거, 도감·상점, 뽑기 연출, 공장·납품.

글꼴: Jua (SIL Open Font License, `Assets/Resources/Fonts/Jua-OFL.txt`)

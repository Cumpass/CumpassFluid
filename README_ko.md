<p align="center"><img src="docs/images/header.png" alt="FLUID 글자 위로 여러 색의 액체가 흘러내리는 표지와 Cumpass Fluid 제목" width="100%"></p>

<p align="center">
  <b>코이카츠 CharaStudio용 실시간 액체 플러그인</b><br>
  캐릭터에 붓고, 그릇에 담고, 구멍을 뚫어 흘려보내고, Timeline으로 움직여 보세요.
</p>

<p align="center">
  <a href="../../releases"><img alt="Download" src="https://img.shields.io/badge/download-releases-ff4fa3?style=for-the-badge"></a>
  <a href="../../issues"><img alt="Report a bug" src="https://img.shields.io/badge/report-a%20bug-7c5cff?style=for-the-badge"></a>
  <img alt="BepInEx 5" src="https://img.shields.io/badge/BepInEx-5-35c5e0?style=for-the-badge">
  <a href="LICENSE"><img alt="License: MIT" src="https://img.shields.io/badge/license-MIT-3a3f4b?style=for-the-badge"></a>
</p>

<p align="center"><a href="#features"><b>기능</b></a> &nbsp;·&nbsp; <a href="#install"><b>설치</b></a> &nbsp;·&nbsp; <a href="#start"><b>사용법</b></a> &nbsp;·&nbsp; <a href="#faq"><b>문제 해결</b></a></p>
<p align="center"><a href="README.md">English</a> &nbsp;|&nbsp; <b>한국어</b></p>

<p align="center">
  <img src="docs/images/character.gif" alt="캐릭터 위로 흐르는 액체의 색과 질감이 바뀌는 장면" width="620"><br>
  <sub>액체 하나의 색과 질감을 Timeline으로 네 단계에 걸쳐 바꾼 장면입니다.</sub>
</p>

기존 CharaStudio에는 액체를 표현할 방법이 물줄기 아이템 정도밖에 없어서 만들었습니다. 액체를 실시간으로 계산하므로, 포즈나 물체의 위치가 달라지면 고이고 흐르는 모습도 달라집니다.

<a name="features"></a>

## <img src="docs/images/drop_pink.svg" height="26" align="top" alt=""> 기능

### 담고, 넘치고, 쏟기

<table>
  <tr>
    <td width="50%"><img src="docs/images/bowl.gif" alt="그릇이 차오르고 넘친 뒤 기울어져 쏟아지는 장면"></td>
    <td width="50%"><img src="docs/images/hole.gif" alt="그릇 바닥에 구멍 도형을 넣어 물이 새는 장면"></td>
  </tr>
  <tr>
    <td align="center">차오르고, 넘치고, 기울이면 쏟아집니다.</td>
    <td align="center">Hole 도형을 밀어 넣으면 새어 나옵니다.</td>
  </tr>
</table>

### 여섯 가지 질감

<table>
  <tr>
    <td width="58%"><img src="docs/images/textures.gif" alt="보이지 않는 구 위에 부은 여섯 가지 질감: Water, Syrup, Honey, Slime, Jelly, Firm"></td>
    <td>가장 가까운 것을 고른 뒤 원하는 대로 조절하세요.<br><br><b>Viscosity</b> (점성)<br>높을수록 되직하게 흐릅니다.<br><br><b>Bounciness</b> (탄성)<br>높을수록 모양을 오래 유지합니다.<br><br><b>Stickiness</b> (접착력)<br>높을수록 표면에 잘 달라붙습니다.</td>
  </tr>
</table>

### 색과 빛

<table>
  <tr>
    <td>물처럼 맑게, 물감처럼 불투명하게, 어둠 속에서 빛나게도 만들 수 있습니다.<br><br><b>Opacity</b>: 불투명도<br><b>Translucent</b>: 얇은 부분과 두꺼운 부분의 색을 따로 지정<br><b>Refraction</b>: 액체 뒤가 휘어 보이는 정도<br><b>Gloss</b>: 하이라이트의 밝기<br><b>Reflection</b>: 하늘이 비치는 정도<br><b>Glow</b>: 스스로 빛나는 정도</td>
    <td width="55%"><img src="docs/images/light.gif" alt="액체 하나의 색과 빛 설정을 차례로 바꾼 장면"></td>
  </tr>
</table>

### 로프

<table>
  <tr>
    <td width="58%"><img src="docs/images/rope.gif" alt="흔들리다가 물체에 걸리는 로프"></td>
    <td>한쪽 끝이 고정된 채 매달립니다. 고정된 끝을 움직이면 흔들리며 따라오고, 물체에 닿으면 걸립니다.<br><br>길이, 굵기, 늘어나는 정도, 뻣뻣함, 마찰을 조절할 수 있습니다.<br><br><sub>로프끼리, 또는 로프와 액체는 서로 부딪히지 않습니다.</sub></td>
  </tr>
</table>

### 전용 도형과 구멍

<p align="center"><img src="docs/images/items.png" alt="주황색 Fluid 도형과 파란색 Hole 도형" width="720"></p>

- **Fluid (주황색)**: 액체를 막거나 담습니다. 숨겨도 계속 작동해서 보이지 않는 벽으로 쓸 수 있습니다.
- **Hole (파란색)**: Fluid 도형과 겹친 부분에 구멍을 뚫습니다. 숨겨도 유지되며, 일반 아이템은 뚫지 못합니다.

둘 다 아이템 목록의 **CUMPASS > Fluid**에 있습니다.

### Timeline

Global Settings를 제외한 액체와 로프의 모든 설정에 키를 줄 수 있습니다. 붓고 멈추는 시점을 맞추거나, 흐르는 도중에 색과 점성을 바꾸거나, 원하는 순간에 액체를 전부 지울 수 있습니다.

<a name="install"></a>

## <img src="docs/images/drop_amber.svg" height="26" align="top" alt=""> 설치

CharaStudio가 포함된 **코이카츠 본편**, **BepInEx 5**, **KKAPI**, **Sideloader**가 필요합니다. BetterRepack에는 모두 포함되어 있습니다. Timeline은 애니메이션을 만들 때만 필요합니다.

1. [Releases](../../releases)에서 최신 버전을 받습니다.
2. 파일 두 개를 게임 폴더에 넣습니다.

   | 파일 | 넣을 곳 | 내용 |
   | --- | --- | --- |
   | `CumpassFluid.dll` | `BepInEx\plugins` | 플러그인 |
   | `cumpass_fluid.zipmod` | `mods` | Fluid와 Hole 도형 |

3. CharaStudio를 켜고 **Ctrl + J**를 누릅니다.

**업데이트할 때**는 스튜디오를 끄고 두 파일을 새것으로 바꾸고, **제거할 때**는 두 파일을 지우면 됩니다.

<a name="start"></a>

## <img src="docs/images/drop_blue.svg" height="26" align="top" alt=""> 사용법

<p align="center"><img src="docs/images/studio.png" alt="CharaStudio에서 플러그인 창을 열고 그릇에 물을 붓는 모습" width="100%"></p>

1. **Ctrl + J** 또는 왼쪽 툴바의 Fluid 버튼으로 창을 엽니다.
2. **New fluid**나 **New rope**를 누릅니다.
3. 작업 목록(Workspace)에 생긴 폴더를 옮기고 돌려서 액체가 나오는 위치와 방향을 정합니다.
4. 캐릭터나 아이템을 따라 움직이게 하려면 폴더를 그 대상의 하위에 넣습니다.

> [!IMPORTANT]
> **캐릭터에 부으려면** 설정을 하나 바꿔야 합니다. 기본 설정에서는 액체가 바닥과 전용 도형에만 부딪힙니다. 창 오른쪽 위의 톱니바퀴를 눌러 Global Settings를 열고 **Collision**을 **Characters**나 **All**로 바꾸세요.

<details>
<summary><b>플러그인 창과 전체 설정 설명</b></summary>
<br>
<p align="center"><img src="docs/images/window.png" alt="플러그인 창" width="760"></p>
<p align="center"><img src="docs/images/settings_ko.png" alt="플러그인 창과 전체 설정 설명" width="760"></p>
</details>

<a name="faq"></a>

## <img src="docs/images/drop_violet.svg" height="26" align="top" alt=""> 문제 해결

<details>
<summary><b>액체가 캐릭터나 아이템을 그냥 통과해요</b></summary>
<br>

Global Settings에서 **Collision**을 바꾸세요.

| Collision | 액체가 부딪히는 대상 |
| --- | --- |
| Floor | 바닥 |
| Shapes (기본) | 바닥, 전용 도형 |
| Characters | 바닥, 전용 도형, 캐릭터 |
| All | 바닥, 전용 도형, 캐릭터, 일반 아이템, 맵 |

</details>

<details>
<summary><b>너무 느려요</b></summary>
<br>

**Particle Size**를 키우거나 **Quality**를 낮추세요. 대신 세부 표현은 줄어듭니다.

</details>

<details>
<summary><b>씬을 불러오니 액체가 사라졌어요</b></summary>
<br>

씬에는 설정만 저장됩니다. 이미 쏟아진 액체는 다시 부어야 합니다.

</details>

<details>
<summary><b>스크린샷이나 영상이 화면보다 어두워요</b></summary>
<br>

반투명 액체에서 생길 수 있습니다. 스크린샷 설정 창(Shift + F11)의 **Transparency**를 **No**로 바꿔 보세요.

</details>

<details>
<summary><b>Sunshine이나 VR에서도 되나요?</b></summary>
<br>

두 환경 모두 테스트하지 않았습니다.

</details>

<details>
<summary><b>여기 있는 그림과 색이 달라요</b></summary>
<br>

다른 그래픽 플러그인을 함께 쓰면 액체의 색이나 밝기가 달라 보일 수 있습니다.

</details>

**버그를 찾았다면** [이슈](../../issues)에 무엇을 했고 어떤 일이 생겼는지 적어 주세요. 가능하면 `BepInEx\LogOutput.log`도 첨부해 주시고, 스크린샷에는 성인용 장면이 나오지 않게 해 주세요.

## 직접 빌드하기

.NET SDK를 설치한 뒤 Git Bash에서 실행하면 `out/CumpassFluid.dll`이 만들어집니다.

```sh
bash build.sh "D:/Games/Koikatsu"
```

게임 파일은 저장소에 들어 있지 않으며, 스크립트가 각자의 게임 폴더에서 읽습니다.

| 폴더 | 내용 |
| --- | --- |
| `src` | 플러그인: 시뮬레이션, 스튜디오 연동, 창 |
| `unity` | 셰이더와, Unity 5.6.2f1로 빌드한 번들 |
| `items` | Fluid와 Hole 도형: Unity 프로젝트와 zipmod 내용물 |

액체는 그래픽카드의 컴퓨트 셰이더에서 계산하는 입자 시뮬레이션(MLS-MPM)입니다.

## 라이선스

[MIT](LICENSE). 코이카츠와 CharaStudio의 권리는 ILLUSION에 있으며, 이 플러그인은 비공식 팬 제작물입니다.

<p align="center"><img src="docs/images/header.png" alt="FLUIDの文字に色とりどりの液体が流れ落ちるカバー画像とCumpass Fluidのタイトル" width="100%"></p>

<p align="center">
  <b>コイカツ！CharaStudio用リアルタイム液体プラグイン</b><br>
  キャラにかける、器にためる、穴から流す。動きはすべてTimelineで制御できます。
</p>

<p align="center">
  <a href="../../releases"><img alt="Download" src="https://img.shields.io/badge/download-releases-ff4fa3?style=for-the-badge"></a>
  <a href="../../issues"><img alt="Report a bug" src="https://img.shields.io/badge/report-a%20bug-7c5cff?style=for-the-badge"></a>
  <a href="LICENSE"><img alt="License: MIT" src="https://img.shields.io/badge/license-MIT-3a3f4b?style=for-the-badge"></a>
</p>

<p align="center"><a href="#features"><b>機能</b></a> &nbsp;·&nbsp; <a href="#install"><b>インストール</b></a> &nbsp;·&nbsp; <a href="#start"><b>使い方</b></a> &nbsp;·&nbsp; <a href="#faq"><b>トラブルシューティング</b></a></p>
<p align="center"><a href="README.md">English</a> &nbsp;|&nbsp; <a href="README_ko.md">한국어</a> &nbsp;|&nbsp; <b>日本語</b> &nbsp;|&nbsp; <a href="README_zh.md">简体中文</a></p>

<p align="center">
  <img src="docs/images/character.gif" alt="キャラに流れる液体の色と質感が変わっていく様子" width="620"><br>
  <sub>ひとつの液体の色と質感を、Timelineで4段階に変化させています。</sub>
</p>

CharaStudioで液体を表現する手段は水流アイテムくらいしかなかったので、このプラグインを作りました。液体はリアルタイムで計算されるため、ポーズや物の位置を変えると、たまり方や流れ方も変わります。

<a name="features"></a>

## <img src="docs/images/drop_pink.svg" height="26" align="top" alt=""> 機能

### ためる・あふれる・こぼす

<table>
  <tr>
    <td width="50%"><img src="docs/images/bowl.gif" alt="器が満ちてあふれ、傾けるとこぼれる様子"></td>
    <td width="50%"><img src="docs/images/hole.gif" alt="器の底に穴の図形を差し込み、水が抜けていく様子"></td>
  </tr>
  <tr>
    <td align="center">たまって、あふれて、傾けるとこぼれます。</td>
    <td align="center">Hole図形を差し込むと、そこから流れ出ます。</td>
  </tr>
</table>

### 6種類の質感

<table>
  <tr>
    <td width="58%"><img src="docs/images/textures.gif" alt="見えない球にかけた6種類の質感：Water、Syrup、Honey、Slime、Jelly、Firm"></td>
    <td>近いものを選んで、好みに調整してください。<br><br><b>Viscosity</b>（粘度）<br>高いほどとろみが強く、ゆっくり流れます。<br><br><b>Bounciness</b>（弾力）<br>高いほど形を長く保ちます。<br><br><b>Stickiness</b>（粘着力）<br>高いほど表面にくっつきます。</td>
  </tr>
</table>

### 色と光

<table>
  <tr>
    <td>水のような透明感も、絵の具のような不透明さも、暗闇で光る液体も作れます。<br><br><b>Opacity</b>：不透明度<br><b>Translucent</b>：薄い部分と厚い部分の色を別々に指定<br><b>Refraction</b>：向こう側がゆがんで見える度合い<br><b>Gloss</b>：ハイライトの明るさ<br><b>Reflection</b>：空の映り込みの強さ<br><b>Glow</b>：自ら光る強さ</td>
    <td width="55%"><img src="docs/images/light.gif" alt="ひとつの液体の色と光の設定を順番に変えていく様子"></td>
  </tr>
</table>

### ロープ

<table>
  <tr>
    <td width="58%"><img src="docs/images/rope.gif" alt="揺れてキャラに引っかかるロープ"></td>
    <td>片方の端を固定して垂らします。固定した端を動かすと揺れながらついてきて、物に当たると引っかかります。<br><br>長さ、太さ、伸び、硬さ、摩擦を調整できます。<br><br><sub>ロープ同士、ロープと液体は衝突しません。</sub></td>
  </tr>
</table>

### 専用の図形と穴

<p align="center"><img src="docs/images/items.png" alt="オレンジ色のFluid図形と青色のHole図形" width="720"></p>

- **Fluid（オレンジ）**：液体をせき止めたり、ためたりします。非表示にしても働くので、見えない壁としても使えます。
- **Hole（青）**：Fluid図形と重なった部分に穴を開けます。非表示にしても有効です。通常のアイテムには穴を開けられません。

どちらもアイテム一覧の **CUMPASS > Fluid** にあります。

### Timeline

Global Settingsを除く、液体とロープのすべての設定にキーを打てます。出し始めと止めるタイミングを合わせたり、流れている途中で色や粘度を変えたり、好きな瞬間に液体をすべて消したりできます。

<a name="install"></a>

## <img src="docs/images/drop_amber.svg" height="26" align="top" alt=""> インストール

CharaStudioを含む**コイカツ！本編**、**BepInEx 5**、**KKAPI**、**Sideloader** が必要です。BetterRepackにはすべて含まれています。Timelineはアニメーションを作るときだけ必要です。

1. [Releases](../../releases) から最新版をダウンロードします。
2. 2つのファイルをゲームフォルダーに入れます。

   | ファイル | 入れる場所 | 内容 |
   | --- | --- | --- |
   | `CumpassFluid.dll` | `BepInEx\plugins` | プラグイン本体 |
   | `cumpass_fluid.zipmod` | `mods` | FluidとHoleの図形 |

3. CharaStudioを起動して **Ctrl + J** を押します。

**更新するとき**は、スタジオを終了してから両方のファイルを置き換えます。**削除するとき**は、2つのファイルを消すだけです。

<a name="start"></a>

## <img src="docs/images/drop_blue.svg" height="26" align="top" alt=""> 使い方

<p align="center"><img src="docs/images/studio.png" alt="CharaStudioでプラグインのウィンドウを開き、器に水を注いでいる様子" width="100%"></p>

1. **Ctrl + J**、または左側ツールバーのFluidボタンでウィンドウを開きます。
2. **New fluid** か **New rope** を押します。
3. ワークスペースにフォルダーが追加されます。これを移動・回転させて、液体が出る位置と向きを決めます。
4. キャラやアイテムに追従させたいときは、フォルダーをその対象の子にします。

> [!IMPORTANT]
> **キャラにかけるには**、設定をひとつ変える必要があります。初期設定では、液体は床と専用の図形にしか当たりません。ウィンドウ右上の歯車からGlobal Settingsを開き、**Collision** を **Characters** か **All** に変えてください。

<details>
<summary><b>ウィンドウと全設定の説明</b></summary>
<br>
<p align="center"><img src="docs/images/window.png" alt="プラグインのウィンドウ" width="760"></p>
<p align="center"><img src="docs/images/settings_ja.png" alt="ウィンドウと全設定の説明" width="760"></p>
</details>

<a name="faq"></a>

## <img src="docs/images/drop_violet.svg" height="26" align="top" alt=""> トラブルシューティング

<details>
<summary><b>液体がキャラやアイテムをすり抜ける</b></summary>
<br>

Global Settingsの **Collision** を変えてください。

| Collision | 液体が当たる対象 |
| --- | --- |
| Floor | 床 |
| Shapes（初期設定） | 床、専用の図形 |
| Characters | 床、専用の図形、キャラ |
| All | 床、専用の図形、キャラ、通常のアイテム、マップ |

</details>

<details>
<summary><b>動作が重い</b></summary>
<br>

**Particle Size** を大きくするか、**Quality** を下げてください。その分、細かい表現は減ります。

</details>

<details>
<summary><b>シーンを読み込んだら液体が消えていた</b></summary>
<br>

シーンに保存されるのは設定だけです。すでに流れた液体は、もう一度流す必要があります。

</details>

<details>
<summary><b>スクリーンショットや動画が画面より暗い</b></summary>
<br>

半透明の液体で起こることがあります。スクリーンショット設定（Shift + F11）の **Transparency** を **No** にしてみてください。

</details>

<details>
<summary><b>Sunshine（サンシャイン）やVRでも使える？</b></summary>
<br>

どちらも動作確認していません。

</details>

<details>
<summary><b>ここにある画像と色が違う</b></summary>
<br>

ほかのグラフィック系プラグインを併用すると、液体の色や明るさが変わることがあります。

</details>

**バグを見つけたら**、[Issues](../../issues) に何をしてどうなったかを書いてください。できれば `BepInEx\LogOutput.log` も添付してください。

## ライセンス

[MIT](LICENSE)。コイカツ！とCharaStudioの権利はILLUSIONに帰属します。本プラグインは非公式のファンメイド作品です。

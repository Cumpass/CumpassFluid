<p align="center"><img src="docs/images/header.png" alt="FLUID字样上流下多种颜色的液体，下方是标题Cumpass Fluid" width="100%"></p>

<p align="center">
  <b>恋活 CharaStudio 实时液体插件</b><br>
  淋在角色身上、装进碗里、开个洞让它流走，还能用 Timeline 控制全过程。
</p>

<p align="center">
  <a href="../../releases"><img alt="Download" src="https://img.shields.io/badge/download-releases-ff4fa3?style=for-the-badge"></a>
  <a href="../../issues"><img alt="Report a bug" src="https://img.shields.io/badge/report-a%20bug-7c5cff?style=for-the-badge"></a>
  <a href="LICENSE"><img alt="License: MIT" src="https://img.shields.io/badge/license-MIT-3a3f4b?style=for-the-badge"></a>
</p>

<p align="center"><a href="#features"><b>功能</b></a> &nbsp;·&nbsp; <a href="#install"><b>安装</b></a> &nbsp;·&nbsp; <a href="#start"><b>使用方法</b></a> &nbsp;·&nbsp; <a href="#faq"><b>疑难解答</b></a></p>
<p align="center"><a href="README.md">English</a> &nbsp;|&nbsp; <a href="README_ko.md">한국어</a> &nbsp;|&nbsp; <a href="README_ja.md">日本語</a> &nbsp;|&nbsp; <b>简体中文</b></p>

<p align="center">
  <img src="docs/images/character.gif" alt="液体流过角色，颜色和质感不断变化" width="620"><br>
  <sub>同一个液体，用 Timeline 依次切换四种颜色和质感。</sub>
</p>

CharaStudio 里能表现液体的基本只有水流物品，所以我做了这个插件。液体是实时计算的，姿势或物体位置一变，积聚和流动的样子也会跟着变。

<a name="features"></a>

## <img src="docs/images/drop_pink.svg" height="26" align="top" alt=""> 功能

### 盛满、溢出、倒出

<table>
  <tr>
    <td width="50%"><img src="docs/images/bowl.gif" alt="碗被装满后溢出，再倾斜倒出"></td>
    <td width="50%"><img src="docs/images/hole.gif" alt="把孔洞形状插入碗底，水从那里流走"></td>
  </tr>
  <tr>
    <td align="center">会装满、会溢出，倾斜就会倒出来。</td>
    <td align="center">插入 Hole 形状，液体就从那里流走。</td>
  </tr>
</table>

### 六种质感

<table>
  <tr>
    <td width="58%"><img src="docs/images/textures.gif" alt="倒在隐形球体上的六种质感：Water、Syrup、Honey、Slime、Jelly、Firm"></td>
    <td>先选最接近的一种，再按喜好调整。<br><br><b>Viscosity</b>（粘度）<br>越高越浓稠，流得越慢。<br><br><b>Bounciness</b>（弹性）<br>越高越能保持形状。<br><br><b>Stickiness</b>（附着力）<br>越高越容易粘在表面上。</td>
  </tr>
</table>

### 颜色与光

<table>
  <tr>
    <td>可以像水一样清澈，像颜料一样不透明，也可以在黑暗中发光。<br><br><b>Opacity</b>：不透明度<br><b>Translucent</b>：分别设置薄处和厚处的颜色<br><b>Refraction</b>：液体后方景物的扭曲程度<br><b>Gloss</b>：高光亮度<br><b>Reflection</b>：天空倒影的强度<br><b>Glow</b>：自发光强度</td>
    <td width="55%"><img src="docs/images/light.gif" alt="依次改变同一个液体的颜色和光照设置"></td>
  </tr>
</table>

### 绳子

<table>
  <tr>
    <td width="58%"><img src="docs/images/rope.gif" alt="绳子摆动并挂在角色身上"></td>
    <td>一端固定，自然垂下。移动固定端，其余部分会摆动着跟上，碰到物体会挂住。<br><br>长度、粗细、伸缩、硬度和摩擦力都可以调整。<br><br><sub>绳子之间、绳子与液体之间不会碰撞。</sub></td>
  </tr>
</table>

### 专用形状与孔洞

<p align="center"><img src="docs/images/items.png" alt="橙色的 Fluid 形状和蓝色的 Hole 形状" width="720"></p>

- **Fluid（橙色）**：阻挡或盛装液体。隐藏后依然有效，可以当作隐形墙。
- **Hole（蓝色）**：在与 Fluid 形状重叠的地方开洞，隐藏后依然有效。不能给普通物品开洞。

两者都在物品列表的 **CUMPASS > Fluid** 中。

### Timeline

除 Global Settings 外，液体和绳子的所有设置都可以打关键帧。可以控制开始和停止的时机，在流动途中改变颜色或粘度，也可以在指定时刻清除全部液体。

<a name="install"></a>

## <img src="docs/images/drop_amber.svg" height="26" align="top" alt=""> 安装

需要包含 CharaStudio 的**恋活本体**、**BepInEx 5**、**KKAPI** 和 **Sideloader**。BetterRepack 已全部包含。只有制作动画时才需要 Timeline。

1. 从 [Releases](../../releases) 下载最新版本。
2. 把两个文件放进游戏文件夹。

   | 文件 | 放到 | 内容 |
   | --- | --- | --- |
   | `CumpassFluid.dll` | `BepInEx\plugins` | 插件本体 |
   | `cumpass_fluid.zipmod` | `mods` | Fluid 和 Hole 形状 |

3. 启动 CharaStudio，按 **Ctrl + J**。

**更新时**，先关闭工作室，再替换这两个文件。**卸载时**，删除这两个文件即可。

<a name="start"></a>

## <img src="docs/images/drop_blue.svg" height="26" align="top" alt=""> 使用方法

<p align="center"><img src="docs/images/studio.png" alt="在 CharaStudio 中打开插件窗口，往碗里倒水" width="100%"></p>

1. 按 **Ctrl + J**，或点击左侧工具栏的 Fluid 按钮打开窗口。
2. 点击 **New fluid** 或 **New rope**。
3. 工作区（Workspace）里会出现一个文件夹。移动和旋转它，决定液体流出的位置和方向。
4. 想让它跟随角色或物品，就把文件夹设为该对象的子级。

> [!IMPORTANT]
> **要淋在角色身上**，需要改一项设置。默认情况下，液体只会碰到地面和专用形状。点击窗口右上角的齿轮打开 Global Settings，把 **Collision** 改为 **Characters** 或 **All**。

<details>
<summary><b>插件窗口与全部设置说明</b></summary>
<br>
<p align="center"><img src="docs/images/window.png" alt="插件窗口" width="760"></p>
<p align="center"><img src="docs/images/settings_zh.png" alt="插件窗口与全部设置说明" width="760"></p>
</details>

<a name="faq"></a>

## <img src="docs/images/drop_violet.svg" height="26" align="top" alt=""> 疑难解答

<details>
<summary><b>液体直接穿过角色或物品</b></summary>
<br>

在 Global Settings 中更改 **Collision**。

| Collision | 液体会碰到 |
| --- | --- |
| Floor | 地面 |
| Shapes（默认） | 地面、专用形状 |
| Characters | 地面、专用形状、角色 |
| All | 地面、专用形状、角色、普通物品、地图 |

</details>

<details>
<summary><b>运行太卡</b></summary>
<br>

调大 **Particle Size** 或调低 **Quality**，代价是细节会减少。

</details>

<details>
<summary><b>读取场景后液体不见了</b></summary>
<br>

场景只保存设置。已经流出的液体需要重新倒一次。

</details>

<details>
<summary><b>截图或视频比画面暗</b></summary>
<br>

半透明液体可能会出现这种情况。请在截图设置（Shift + F11）中把 **Transparency** 改为 **No** 试试。

</details>

<details>
<summary><b>支持 Sunshine 或 VR 吗？</b></summary>
<br>

两者都没有测试过。

</details>

<details>
<summary><b>颜色和这里的图片不一样</b></summary>
<br>

同时使用其他画面插件时，液体的颜色或亮度可能会不同。

</details>

**发现 bug？** 请在 [Issues](../../issues) 中说明你做了什么、出现了什么情况。方便的话请附上 `BepInEx\LogOutput.log`。

## 许可证

[MIT](LICENSE)。恋活与 CharaStudio 的权利归 ILLUSION 所有。本插件是非官方的同人作品。

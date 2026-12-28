<p align="center"><img src="docs/images/header.png" alt="The word FLUID with yellow, red, pink, purple and blue liquid pouring over its letters, above the title Cumpass Fluid" width="100%"></p>

<p align="center">
  <b>Real-time liquid for Koikatsu CharaStudio</b><br>
  Pour it over characters, fill bowls, drill a hole and let it drain, then animate it all with Timeline.
</p>

<p align="center">
  <a href="../../releases"><img alt="Download" src="https://img.shields.io/badge/download-releases-ff4fa3?style=for-the-badge"></a>
  <a href="../../issues"><img alt="Report a bug" src="https://img.shields.io/badge/report-a%20bug-7c5cff?style=for-the-badge"></a>
  <img alt="BepInEx 5" src="https://img.shields.io/badge/BepInEx-5-35c5e0?style=for-the-badge">
  <a href="LICENSE"><img alt="License: MIT" src="https://img.shields.io/badge/license-MIT-3a3f4b?style=for-the-badge"></a>
</p>

<p align="center"><a href="#features"><b>Features</b></a> &nbsp;·&nbsp; <a href="#install"><b>Install</b></a> &nbsp;·&nbsp; <a href="#start"><b>Get started</b></a> &nbsp;·&nbsp; <a href="#faq"><b>Troubleshooting</b></a></p>
<p align="center"><b>English</b> &nbsp;|&nbsp; <a href="README_ko.md">한국어</a></p>

<p align="center">
  <img src="docs/images/character.gif" alt="Liquid pouring over a character while its color and texture change" width="620"><br>
  <sub>One fluid, taken through four colors and textures with Timeline.</sub>
</p>

CharaStudio has little for liquid beyond basic water stream items, so I made this. The liquid is simulated live,
so a different pose or object position changes how it pools and flows.

<a name="features"></a>

## <img src="docs/images/drop_pink.svg" height="26" align="top" alt=""> Features

### Pour, fill and spill

<table>
  <tr>
    <td width="50%"><img src="docs/images/bowl.gif" alt="A bowl fills, runs over and is tipped out"></td>
    <td width="50%"><img src="docs/images/hole.gif" alt="A hole shape slides into the bottom of a bowl and the water drains out"></td>
  </tr>
  <tr>
    <td align="center">Fills up, runs over, pours out when you tip it.</td>
    <td align="center">Slide in a Hole shape and it drains.</td>
  </tr>
</table>

### Six textures to start from

<table>
  <tr>
    <td width="58%"><img src="docs/images/textures.gif" alt="Six textures poured over an invisible ball: Water, Syrup, Honey, Slime, Jelly and Firm"></td>
    <td>Pick the closest one, then make it yours.<br><br><b>Viscosity</b><br>Higher is thicker and slower.<br><br><b>Bounciness</b><br>Higher holds its shape longer.<br><br><b>Stickiness</b><br>Higher clings to surfaces more.</td>
  </tr>
</table>

### Color and light

<table>
  <tr>
    <td>Clear as water, solid as paint, or glowing in the dark.<br><br><b>Opacity</b>: how solid it looks<br><b>Translucent</b>: separate colors for thin and thick areas<br><b>Refraction</b>: how much things behind it bend<br><b>Gloss</b>: brightness of highlights<br><b>Reflection</b>: how much of the sky it reflects<br><b>Glow</b>: light of its own</td>
    <td width="55%"><img src="docs/images/light.gif" alt="One liquid with its color and light settings changed one after another"></td>
  </tr>
</table>

### Ropes

<table>
  <tr>
    <td width="58%"><img src="docs/images/rope.gif" alt="A rope swinging and catching on an object"></td>
    <td>Hangs from one fixed end. Move that end and the rest swings after it, catching on objects in the way.<br><br>Length, width, stretch, stiffness and friction are adjustable.<br><br><sub>Ropes don't collide with other ropes or with fluid.</sub></td>
  </tr>
</table>

### Shapes and holes

<p align="center"><img src="docs/images/items.png" alt="The included shapes: orange Fluid shapes and blue Hole shapes" width="720"></p>

- **Fluid (orange)** blocks or holds liquid. Hide it and it still works, as an invisible wall.
- **Hole (blue)** cuts an opening where it overlaps a Fluid shape, hidden or not. It doesn't cut regular items.

Both are in the item list under **CUMPASS > Fluid**.

### Timeline

Every fluid and rope setting outside Global Settings can be keyframed. Start and stop the flow on cue, change the color
or viscosity while it runs, or clear all liquid at a chosen moment.

<a name="install"></a>

## <img src="docs/images/drop_amber.svg" height="26" align="top" alt=""> Install

**You need** the original Koikatsu with CharaStudio, BepInEx 5, KKAPI and Sideloader. BetterRepack includes them all.
Timeline is only needed for animation.

1. Download the latest version from [Releases](../../releases).
2. Put the two files in your game folder:

   | File | Goes in | What it is |
   | --- | --- | --- |
   | `CumpassFluid.dll` | `BepInEx\plugins` | The plugin |
   | `cumpass_fluid.zipmod` | `mods` | The Fluid and Hole shapes |

3. Start CharaStudio and press **Ctrl + J**.

**To update**, close the studio and replace both files. **To remove it**, delete them.

<a name="start"></a>

## <img src="docs/images/drop_blue.svg" height="26" align="top" alt=""> Get started

<p align="center"><img src="docs/images/studio.png" alt="The plugin window open in CharaStudio, with water filling a bowl" width="100%"></p>

1. Press **Ctrl + J**, or the Fluid button in the left toolbar, to open the window.
2. Press **New fluid** or **New rope**.
3. A folder appears in the workspace. Move and rotate it to set where the liquid comes out and in which direction.
4. Parent the folder to a character or item to make it follow.

> [!IMPORTANT]
> **Pouring on a character?** By default, liquid collides only with the floor and the included shapes. Open Global Settings (the gear at the top right of the window) and set **Collision** to **Characters** or **All**.

<details>
<summary><b>The window and every setting</b></summary>
<br>
<p align="center"><img src="docs/images/window.png" alt="The plugin window" width="760"></p>
<p align="center"><img src="docs/images/settings_en.png" alt="The window and every setting" width="760"></p>
</details>

<a name="faq"></a>

## <img src="docs/images/drop_violet.svg" height="26" align="top" alt=""> Troubleshooting

<details>
<summary><b>Liquid goes straight through my character or item</b></summary>
<br>

Open Global Settings and change **Collision**.

| Collision | Liquid hits |
| --- | --- |
| Floor | floor |
| Shapes (default) | floor, included shapes |
| Characters | floor, included shapes, characters |
| All | floor, included shapes, characters, regular items, maps |

</details>

<details>
<summary><b>It runs slowly</b></summary>
<br>

Raise **Particle Size** or lower **Quality**. You lose some fine detail in return.

</details>

<details>
<summary><b>The liquid is gone after loading my scene</b></summary>
<br>

Scenes store only the settings. Liquid that was already poured has to be poured again.

</details>

<details>
<summary><b>It looks darker in screenshots or videos</b></summary>
<br>

This can happen with translucent liquid. Set **Transparency** to **No** in the screenshot settings (Shift + F11).

</details>

<details>
<summary><b>Does it work in Sunshine or VR?</b></summary>
<br>

Neither has been tested.

</details>

<details>
<summary><b>The color looks different from the pictures here</b></summary>
<br>

Other graphics plugins may change the color or brightness of the liquid.

</details>

**Found a bug?** [Open an issue](../../issues) and say what you did and what happened. Attach `BepInEx\LogOutput.log` if you can,
and please keep screenshots safe for work.

## Building from source

With the .NET SDK installed, run this in Git Bash. It makes `out/CumpassFluid.dll`.

```sh
bash build.sh "D:/Games/Koikatsu"
```

No game files are included here, so the script reads them from your own game folder.

| Folder | What's inside |
| --- | --- |
| `src` | The plugin: simulation, studio side and window |
| `unity` | Shaders, and the bundle built from them with Unity 5.6.2f1 |
| `items` | The Fluid and Hole shapes: Unity project and zipmod contents |

The liquid is a particle simulation (MLS-MPM) that runs on the graphics card in compute shaders.

## License

[MIT](LICENSE). Koikatsu and CharaStudio belong to ILLUSION. This is an unofficial fan-made plugin.

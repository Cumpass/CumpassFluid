<p align="center">
  <img src="docs/images/cover.png" alt="The word FLUID with yellow, red, pink, purple and blue liquid pouring over its letters" width="860">
</p>

<p align="center">
  <b>Real-time liquid for Koikatsu CharaStudio</b><br>
  It runs down bodies, fills bowls, spills over the rim, and can be animated with Timeline.
</p>

<p align="center">
  <a href="../../releases"><img alt="Download" src="https://img.shields.io/badge/download-releases-ff4fa3?style=for-the-badge"></a>
  <a href="../../issues"><img alt="Report a bug" src="https://img.shields.io/badge/report-a%20bug-7c5cff?style=for-the-badge"></a>
  <img alt="BepInEx 5" src="https://img.shields.io/badge/BepInEx-5-35c5e0?style=for-the-badge">
  <a href="LICENSE"><img alt="License: MIT" src="https://img.shields.io/badge/license-MIT-3a3f4b?style=for-the-badge"></a>
</p>

<p align="center"><b>English</b> · <a href="README_ko.md">한국어</a></p>

<p align="center">
  <img src="docs/images/character.gif" alt="Liquid pouring over a character while its color and texture change" width="560"><br>
  <sub>One fluid, taken through four colors and textures with Timeline.</sub>
</p>

CharaStudio has little for liquid beyond basic water stream items, so I made this. The liquid is simulated live,
so a different pose or object position changes how it pools and flows.

> [!IMPORTANT]
> By default, liquid collides **only with the floor and the included shapes**. To pour it on a character, open
> Global Settings (the gear at the top right of the window) and set **Collision** to **Characters** or **All**.

## Features

### Pour, fill and spill

<table>
  <tr>
    <td width="50%"><img src="docs/images/bowl.gif" alt="A bowl fills, runs over and is tipped out"></td>
    <td width="50%"><img src="docs/images/hole.gif" alt="A hole shape slides into the bottom of a bowl and the water drains out"></td>
  </tr>
  <tr>
    <td>Liquid fills a bowl, runs over the rim once it's full, and pours out when you tip it.</td>
    <td>Slide a Hole shape into the bottom of the bowl and it drains out.</td>
  </tr>
</table>

### Six textures to start from

<table>
  <tr>
    <td width="58%"><img src="docs/images/textures.gif" alt="Six textures poured over an invisible ball"></td>
    <td>
      Pick the closest one in the Texture tab, then adjust it.
      <br><br>
      <b>Viscosity</b>: higher is thicker and slower<br>
      <b>Bounciness</b>: higher holds its shape longer<br>
      <b>Stickiness</b>: higher clings to surfaces more
    </td>
  </tr>
</table>

### Color and light

<table>
  <tr>
    <td>
      <b>Opacity</b>: how solid it looks<br>
      <b>Translucent</b>: separate colors for thin and thick areas<br>
      <b>Refraction</b>: how much things behind it bend<br>
      <b>Gloss</b>: the brightness of highlights<br>
      <b>Reflection</b>: how much of the sky it reflects<br>
      <b>Glow</b>: how much it shines on its own, even in the dark
    </td>
    <td width="55%"><img src="docs/images/light.gif" alt="One liquid with its color and light settings changed one after another"></td>
  </tr>
</table>

### Shapes and holes

<p align="center"><img src="docs/images/items.png" alt="The included shapes: orange Fluid shapes and blue Hole shapes" width="760"></p>

You can find them in the item list under **CUMPASS > Fluid**. Both kinds keep working while hidden.

- **Fluid (orange)** blocks or holds liquid. Hide it and you have an invisible wall.
- **Hole (blue)** cuts an opening where it overlaps a Fluid shape. It doesn't cut regular items.

### Ropes

<table>
  <tr>
    <td width="55%"><img src="docs/images/rope.gif" alt="A rope swinging and catching on an object"></td>
    <td>
      A rope hangs from one fixed end. Move that end and the rest swings after it, catching on objects in the way.
      <br><br>
      Length, width, stretch, stiffness and friction are adjustable. Ropes don't collide with other ropes or with fluid.
    </td>
  </tr>
</table>

### Timeline

Every fluid and rope setting outside Global Settings can be keyframed. Start and stop the flow on cue, change the color
or viscosity while it runs, or clear all liquid at a chosen moment.

## Install

**You need:** the original Koikatsu with CharaStudio, BepInEx 5, KKAPI and Sideloader. BetterRepack includes them all.
Timeline is only needed for animation.

1. Download the latest version from [Releases](../../releases).
2. Put `CumpassFluid.dll` in `BepInEx\plugins`.
3. Put `cumpass_fluid.zipmod` in `mods`.

## Get started

<p align="center"><img src="docs/images/studio.png" alt="The plugin window open in CharaStudio" width="860"></p>

1. Press **Ctrl + J**, or the Fluid button in the left toolbar, to open the window.
2. Press **New fluid** or **New rope**.
3. A folder appears in the workspace. Move and rotate it to set where the liquid comes out and in which direction.
4. Parent the folder to a character or item to make it follow.
5. To pour on a character, set **Collision** in Global Settings to **Characters** or **All**.

<details>
<summary><b>The window and every setting</b></summary>
<br>
<p align="center"><img src="docs/images/window.png" alt="The plugin window" width="760"></p>
<p align="center"><img src="docs/images/settings_en.png" alt="A sheet explaining every setting" width="760"></p>
</details>

## Good to know

- **Saving:** scenes store only the settings. Liquid that was already poured has to be poured again after loading.
- **Low frame rate:** raise Particle Size or lower Quality. You lose some fine detail in return.
- **Dark screenshots or videos:** if translucent liquid comes out darker than on screen, set Transparency to No in the
  screenshot settings (Shift + F11).
- **Compatibility:** not tested in Sunshine or VR. Other graphics plugins may change the color or brightness of the liquid.

## Reporting bugs

[Open an issue](../../issues) and say what you did and what happened. Attach `BepInEx\LogOutput.log` if you can,
and please keep screenshots safe for work.

## Building

With the .NET SDK installed, run this in Git Bash:

```sh
bash build.sh "D:/Games/Koikatsu"
```

The result is `out/CumpassFluid.dll`. No game files are included here, so the script reads them from your own game folder.

| Folder | What's inside |
| --- | --- |
| `src` | The plugin: simulation, studio side and window |
| `unity` | Shaders, and the bundle built from them with Unity 5.6.2f1 |
| `items` | The Fluid and Hole shapes: Unity project and zipmod contents |

The liquid is a particle simulation (MLS-MPM) that runs on the graphics card in compute shaders.

## License

[MIT](LICENSE). Koikatsu and CharaStudio belong to ILLUSION. This is an unofficial fan-made plugin.

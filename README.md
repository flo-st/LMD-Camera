# LMD-Camera

A camera mod for Lonely Mountains: Downhill that adds first- and third-person views.

## Features

- First-person view
- Third-person view
- Customizable settings

_Optional, enable in config:_

- Immersive ragdoll mode
- Hide rider
- Trick camera for third person
- In-game camera adjustments

## Installation

1. Download `MelonLoader.x64.zip` from the latest [MelonLoader release](https://github.com/LavaGang/MelonLoader/releases) and extract it into your game folder, so `version.dll` and the `MelonLoader` folder sit next to `LMD_Win_x64.exe`

> [!NOTE]
>
> There's also a [MelonLoader installer](https://github.com/LavaGang/MelonLoader) that does this for you, but it may not work. If it fails, use the zip.

2. Download the latest [LMD-Camera release](https://github.com/flo-st/LMD-Camera/releases)
3. Place the `.dll` in your game's `Mods` folder
4. Launch the game

## Usage

| Action                         | Default Key |
| ------------------------------ | ----------- |
| First-Person View              | `1`         |
| Default View (original camera) | `2`         |
| Third-Person View              | `3`         |
| Hide/Show HUD                  | `H`         |

The last used view is restored on the next launch.

### In-Game Camera Adjustments

> [!NOTE]
>
> Disabled by default. Set `AllowKeyAdjustments = true` in the config to enable.

When enabled, use these keys in first- or third-person view:

| Action                   | Default Key   |
| ------------------------ | ------------- |
| Move camera up/down      | `↑/↓ Arrow`   |
| Move camera forward/back | `←/→ Arrow`   |
| Tilt camera down         | `Right Shift` |
| Tilt camera up           | `Right Ctrl`  |

Adjustments are saved automatically.

## Configuration

- Settings are in `UserData/LMD-Camera.cfg`
- Higher smoothing values follow faster, `0` disables smoothing completely
- Hotkeys use Unity [KeyCode](https://docs.unity3d.com/ScriptReference/KeyCode.html) names

## Building

1. Install the [.NET SDK](https://dotnet.microsoft.com/download) (6.0 or newer)
2. Set up MelonLoader and launch the game once to generate its assemblies
3. Run `dotnet build` in the project folder

The built `.dll` is copied to your game's `Mods` folder automatically.

> [!NOTE]
>
> Expected game location: `..\..\SteamLibrary\steamapps\common\Lonely Mountains - Downhill`\
> Installed elsewhere? Build with `dotnet build -p:GameDir="<game folder path>"`

---

Unofficial mod, not affiliated with or endorsed by Megagon Industries.

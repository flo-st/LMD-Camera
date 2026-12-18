# LMD-Camera

A camera mod for Lonely Mountains: Downhill that adds first- and third-person views.

<p>
  <img src="docs/first-person.jpg" alt="First-person view" width="49%">
  <img src="docs/third-person.jpg" alt="Third-person view" width="49%">
</p>

## Features

- First-person view
- Third-person view
- HUD hiding
- Customizable settings

_Optional, enable in config:_

- First-person crashes
- First-person rider hiding
- Third-person trick camera
- Camera adjustments

## Installation

1. Extract the contents of `MelonLoader.x64.zip` from the latest [MelonLoader release](https://github.com/LavaGang/MelonLoader/releases) into your game folder
2. On Linux, add `WINEDLLOVERRIDES="winhttp=n,b" %command%` to the game's Steam launch options
3. Download the latest [LMD-Camera release](https://github.com/flo-st/LMD-Camera/releases)
4. Place `LMD-Camera.dll` in your game's `Mods` folder
5. Launch the game

## Usage

### Views

The last used view is restored on the next launch.

| Action                         | Key |
| ------------------------------ | --- |
| First-person view              | `1` |
| Default view (original camera) | `2` |
| Third-person view              | `3` |
| Hide / show HUD                | `H` |

### Camera Adjustments

Enable `CameraAdjustments` in the config. Changes are saved automatically.

| Action                     | Key                          |
| -------------------------- | ---------------------------- |
| Move camera up / down      | `↑` / `↓`                    |
| Move camera forward / back | `←` / `→`                    |
| Tilt camera up / down      | `Right Ctrl` / `Right Shift` |

## Configuration

- Settings are in `UserData/LMD-Camera.cfg`
- Higher smoothing values make the camera follow faster, `0` turns smoothing off
- Hotkeys use Unity [KeyCode](https://docs.unity3d.com/ScriptReference/KeyCode.html#fields) names

## Building

1. Install the [.NET SDK](https://dotnet.microsoft.com/download) (6.0 or newer)
2. Set up MelonLoader and launch the game once
3. Run `dotnet build -c Release` to build the mod into your `Mods` folder

If the game isn't in `..\..\SteamLibrary\steamapps\common\Lonely Mountains - Downhill`, add `-p:GameDir="<game folder>"`.

---

Unofficial mod, not affiliated with or endorsed by Megagon Industries.

# KeyOverlay

**A tiny, zero-install keyboard, mouse and gamepad input overlay for Windows. Built for gameplay recording and streaming.**

One ~80 KB `.exe` with no installer, no .NET download and no admin rights. It shows the keys, mouse buttons and controller buttons you press, live on screen, so viewers can see exactly how you play.

🇻🇳 [Đọc bằng tiếng Việt](README.vi.md)

![KeyOverlay showing pressed keys, hold time, mouse direction and live stats](docs/overlay.png)

## Features

- **Keyboard layouts**: full 104-key with numpad, TKL, 60%, compact, WASD-only, arrows + Z/X/C, or **your own layout** from a simple text file.
- **Mouse panel**: left, right, middle and side buttons, scroll wheel, plus a ring that shows **mouse movement direction**.
- **Gamepads**: Xbox / XInput, **PS4, PS5 DualSense, Switch Pro** and generic DirectInput pads. The controller type is detected automatically (by VID:PID) and button labels switch to the matching style: A B X Y, × ○ □ △, or B A Y X.
- **Hold time**: keys held longer than 0.3 s show a live timer (`W 1.4s`).
- **Heatmap**: colors keys by how often you press them, and can be exported as a PNG.
- **Live stats**: WPM, APM, KPS, peak KPS, total presses and a session timer. Counts can be exported to CSV.
- **Key history**: a strip showing recent presses and combos (`Ctrl+C`, `Alt+Tab`…).
- **OBS mode**: one hotkey switches to a solid green, blue, magenta or black background for **Window Capture + Chroma Key**.
- **Combined or split**: show everything in one frame, or split the keyboard, mouse, gamepad, stats and history into separate frames you can move and resize independently.
- **Drag to move, drag the corner to resize.** Lock with a hotkey to make it click-through.
- **Ghost mode**: only the keys you are pressing are shown.
- **Auto-hide** after a few seconds without input.
- Dark, light and outline themes, 5 accent colors, adjustable opacity and a press ripple effect.
- Start with Windows. Settings are saved in an `.ini` file next to the exe (portable).

| Heatmap | PlayStation controller | Green screen for OBS |
|---|---|---|
| ![heatmap](docs/heatmap.png) | ![PS controller](docs/gamepad-ps.png) | ![OBS green](docs/obs-green.png) |

The interface is available in **English and Vietnamese**. It follows your Windows language, and you can switch it under *Ngôn ngữ / Language* in the menu.

## Download

Grab `KeyOverlay.exe` from the [**Releases**](../../releases) page and run it. That is all.

Requires Windows 10 or 11 (the .NET Framework 4 it uses is built into Windows).

> Windows SmartScreen may warn about an unsigned app the first time you run it. Click *More info → Run anyway*, or build it yourself from source (see below).

## Usage

- The app lives in the **system tray**. Right-click the overlay or the tray icon to open the menu.

  <img src="docs/menu.png" alt="Right-click menu" width="300">

- Drag the top bar or any key to move a frame. Drag the bottom-right corner to resize it.

| Hotkey | Action |
|---|---|
| `Ctrl+Alt+K` | Lock / unlock (locked = click-through) |
| `Ctrl+Alt+H` | Hide / show |
| `Ctrl+Alt+G` | Toggle the OBS background |
| `Ctrl+Alt+R` | New session (reset stats and timer) |

### With OBS

1. In the menu, choose **OBS background** → **Green**.
2. In OBS, add a **Window Capture** source and pick the `Key Overlay - ...` window. Use the capture method *Windows 10 (1903 and up)* so it keeps working when the window is behind your game.
3. Add a **Chroma Key** filter to that source and set it to Green.
4. Don't minimize the KeyOverlay window.

Without OBS, the overlay is a transparent, always-on-top window, so any screen recorder that captures the whole display picks it up as is.

### Custom layout

Choose **Keyboard → Open custom layout file…** to open `custom_layout.txt`. Each line is one key:

```
Label | Key | X | Y | Width | Height | round
Q     | Q   | 0 | 0
Space | Space | 0 | 2 | 4 | 0.9
Shoot | LMB | 4 | 2 | 1.4 | 0.9
A     | PadA  | 6 | 2 | 0.9 | 0.9 | round
```

Keyboard keys, mouse buttons and gamepad buttons can be mixed, so you can build one layout per game.

## Build from source

No SDK or IDE is needed. It compiles with the C# compiler that ships with Windows:

```powershell
.\build.ps1
```

This produces `KeyOverlay.exe` from the single source file `KeyOverlay.cs` (C# 5, WinForms). It uses low-level keyboard and mouse hooks, XInput and WinMM.

## Privacy

KeyOverlay reads your input only to draw it on screen. It has **no network code**: nothing is logged, uploaded or sent anywhere. The only files it writes are its settings file and any heatmap or CSV you export yourself.

## Contributing

Issues and pull requests are welcome, especially:
- translations into more languages
- button mappings for more controllers
- new layouts and themes

## License

[MIT](LICENSE)

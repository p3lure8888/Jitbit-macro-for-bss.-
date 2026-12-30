# CocoCombo VistaPlus

A Jitbit macro for coconut catching in Bee Swarm Simulator on Windows. It looks for landing markers in the visible Roblox window and sends keyboard and mouse input. When targets compete, it prefers **Combo Coconut → ordinary coconut → Haste**.

**[Download VistaPlus](https://raw.githubusercontent.com/p3lure8888/Jitbit-macro-for-bss.-/main/CocoCombo-VistaPlus.mcr)** · [Open tasks and live checks](https://github.com/p3lure8888/Jitbit-macro-for-bss.-/issues/1) · [Bug and TODO history](docs/HISTORY.md) · [Test results](docs/TESTS.md) · [Previous builds](archive/README.md)

> **Status — live testing needed.** In a short Strawberry Field replay, VistaPlus recognized a rotating Haste token in 11 of 25 frames and kept moving toward it through the gaps. A replay cannot confirm a pickup, a bounce or a full 100× chain.

## Start a run

1. Open [CocoCombo-VistaPlus.mcr](CocoCombo-VistaPlus.mcr) in Jitbit Macro Recorder. It contains one embedded C# action. If the download opens as text, save it with the original `.mcr` extension.
2. Stand on the field with the gathering tool equipped. Put the sprinkler in slot **1** and close the in-game menus.
3. Press **Play**, bring Roblox to the foreground within 30 seconds and release WASD and the mouse buttons. Keep the game visible and the window size unchanged.
4. Watch the top-right status indicator. Press **F7** to inspect the detected target with the cursor, then press it again to resume. **F10** or **Esc** stops the macro.

The macro starts with an overhead view. It tries to zoom out and, if the field still looks clipped, compares up to seven horizontal camera positions. It pauses at the view with the best estimated field coverage. A target can interrupt this scan. Zoom limits, nearby fields and mouse sensitivity can still affect the result.

VistaPlus places the sprinkler once, repeats Auto Dig and waits inside a coconut marker while it remains near the player. There is no fixed route back to the middle. It estimates the bounce from changes on screen. It does not read the combo counter, confirm an Inspired Coconut separately or stop automatically at 100×.

## Controls

| Key | VistaPlus behavior |
| --- | --- |
| **F10** or **Esc** | Stop and release the controls. Switching away from Roblox also ends the run. |
| **F7** | Toggle cursor preview. The pointer returns to the middle if no target is found. Entering preview clears the optional timer. |
| **F1** | Hold over the green landing area and release to sample its color. |
| **F3** | Hold over the runner on a Haste token and release to sample it. |
| **F2** | Toggle Auto Dig. |
| **F4** | Toggle Combo-only mode. Haste and ordinary coconuts are ignored in that mode. |
| **F5** | Clear samples and foot calibration, and restore all target types. |
| **F6** | Point at the avatar’s feet and press to set the aiming point. |
| **F8** | Arm a 57.5-second limit starting with a confirmed Combo target. |
| **F9** | Switch between overhead and angled views and restart framing. This resets foot calibration. |
| **Home** | Toggle automatic camera scanning. |

## If a pickup is missed

The original build uses Polish status labels. Read the field, target and movement indicators together.

| Display | Meaning | What to check |
| --- | --- | --- |
| `BRAK OBRAZU` / `BRAK POLA` | No usable capture / field uncertain | Keep Roblox unobstructed. Try windowed mode and restart after resizing. |
| `POLE` + `SZUKAM` | Field visible, searching | Check F7 while the token faces the camera. Use F5 to clear old samples or Combo-only mode. |
| `HASTE` / `KOKOS` / `COMBO` | Current candidate | Use F7 to distinguish a missed target from an aiming error. |
| `BIEG` / `CZEKAM` | Moving / waiting in a marker | If the avatar stops outside the ring, check the foot position with F6. |
| `OBROT` / `BLOKADA` / `WOLNO` | Panning / stalled movement / slow frame | Record the action, the displayed time in ms and whether the target stayed visible. |

## Source and verification

[Program.cs](src/Program.cs) contains the screen classifier, movement controller, camera logic and Windows input code. The macro uses the foreground process name to identify the game. It reads visible pixels and does not require game files, a separate executable or a network service.

With Python 3.9 or later, run these commands from the repository root.

```sh
python tools/build.py --check
python tests/check.py
python tools/build.py
```

The first command compares the build byte for byte. The second verifies [all macro checksums](SHA256SUMS) and recounts the saved replay decisions. The last writes a separate copy to `build/CocoCombo-VistaPlus.mcr`. These commands do not start Jitbit or send inputs.

For a new report, add the build name, field, zoom, Haste stack, status text, expected action and observed action to [the tracker](https://github.com/p3lure8888/Jitbit-macro-for-bss.-/issues/1). Leave account names and private chat out of screenshots.

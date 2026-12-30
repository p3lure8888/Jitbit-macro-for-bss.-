# CocoCombo for Bee Swarm Simulator

CocoCombo is a Jitbit macro for Windows. It scans the visible Roblox window and moves toward landing markers. When several targets appear, it prioritizes **Combo Coconut → ordinary coconut → Haste**.

## Downloads

| Build | Status | Camera behavior |
| --- | --- | --- |
| **[Download Panorama](https://raw.githubusercontent.com/p3lure8888/Jitbit-macro-for-bss.-/main/CocoCombo-Panorama.mcr)** | **Recommended** | Starts overhead, adjusts the angle and zoom, then holds the view that shows the most of your field. |
| [Download Orbit360](https://raw.githubusercontent.com/p3lure8888/Jitbit-macro-for-bss.-/main/CocoCombo-Orbit360.mcr) | **In Progress** | Tilts the camera and rotates in one direction while searching. It pauses for a target and resumes after the catch area clears. |

Start with **Panorama**. Choose **Orbit360** to try a faster camera sweep. Its speed and angle depend on mouse sensitivity and frame rate. Both builds passed [offline checks](docs/TESTS.md#camera-builds). Live pickup and bounce rates remain unverified.

[VistaPlus fallback](CocoCombo-VistaPlus.mcr) · [Earlier builds](archive/README.md) · [Open checks](https://github.com/p3lure8888/Jitbit-macro-for-bss.-/issues/1) · [Bug and TODO history](docs/HISTORY.md)

## Start a run

1. Open the downloaded file in Jitbit Macro Recorder. Run one build at a time. If the download opens as text, save it with the original `.mcr` extension.
2. Stand on the field with the gathering tool equipped. Put the sprinkler in slot **1** and close the in-game menus.
3. Press **Play**, bring Roblox to the foreground within 30 seconds and release WASD and the mouse buttons. Keep the game visible and the window size unchanged.
4. Watch the top-right status indicator. Press **F7** to inspect the detected target with the cursor, then press it again to resume. **F10** or **Esc** stops the macro.

Both builds place the sprinkler once, repeat Auto Dig and wait inside a coconut marker while it stays near the player. They estimate bounces from changes on screen and stay near the last catch until another target appears. They do not read the combo counter, identify Inspired Coconut separately or stop at 100×.

## Controls

| Key | Action |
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
| **F9** | Switch camera modes and clear foot calibration. Press again to restore the default camera for the selected build. |
| **Home** | Toggle automatic camera scanning. |

## If a pickup is missed

The status labels are in Polish. Read the field, target and movement indicators together.

| Display | Meaning | What to check |
| --- | --- | --- |
| `BRAK OBRAZU` / `BRAK POLA` | No usable capture / field uncertain | Keep Roblox unobstructed. Try windowed mode and restart after resizing. |
| `POLE` + `SZUKAM` | Field visible, searching | Check F7 while the token faces the camera. Use F5 to clear old samples or Combo-only mode. |
| `HASTE` / `KOKOS` / `COMBO` | Current candidate | Use F7 to distinguish a missed target from an aiming error. |
| `BIEG` / `CZEKAM` | Moving / waiting in a marker | If the avatar stops outside the ring, check the foot position with F6. |
| `KADR` / `360` | Panorama has framed the field / Orbit360 is scanning | Press Home to pause or resume the camera. |
| `OBROT` / `BLOKADA` / `WOLNO` | Panning / stalled movement / slow frame | Record the action, the displayed time in ms and whether the target stayed visible. |

## Source and verification

Each download contains one embedded C# action. Inspect the source for [Panorama](src/Panorama/Program.cs), [Orbit360](src/Orbit360/Program.cs) or [VistaPlus](src/Program.cs). The macro identifies Roblox by the foreground process name and reads visible pixels. It needs no game files or network service.

With Python 3.9 or later, run these commands from the repository root.

```sh
python tools/build.py --check
python tests/check.py
python tools/build.py --variant Panorama
```

The first command rebuilds all three files in memory and compares them byte for byte with the downloads. The second verifies [all macro checksums](SHA256SUMS) and recounts the saved replay decisions. The last writes `build/CocoCombo-Panorama.mcr`. Use `--variant Orbit360` for the experimental build. These checks do not start Jitbit or send inputs.

For a new report, add the build name, field, zoom, Haste stack, status text, expected action and observed action to [the tracker](https://github.com/p3lure8888/Jitbit-macro-for-bss.-/issues/1). Leave account names and private chat out of screenshots.

# What changed in the field tests

[Current build](../README.md) · [Bug history](HISTORY.md) · [Decision table](../tests/decisions.csv) · [Live checks](https://github.com/p3lure8888/Jitbit-macro-for-bss.-/issues/1)

The replay tests ran a translated version of the macro logic with recorded images and simulated input. The original video always follows the original player’s path. These tests can show which target and direction the controller selected. Only a live run can establish whether a token was collected or a coconut bounced.

## Camera builds

| Build | Status | Offline checks |
| --- | --- | --- |
| [Panorama](../CocoCombo-Panorama.mcr) | **Recommended** | In seven simulated camera layouts, Panorama selected the expected view in all seven. A new coconut interrupted the hold in each case. |
| [Orbit360](../CocoCombo-Orbit360.mcr) | **In Progress** | In 12 trials with a marker added to a field screenshot, the scan stopped and the simulated input pointed toward the marker on the first detection. The trials varied direction, marker type and frame timing. |

On a separate 919-frame replay, both builds chose the same targets, movement keys and wait states on every frame. This checks how they handled the same images. The replay cannot show what a moving camera would reveal in a live game.

For a live comparison, use the same field, starting position and mouse sensitivity. Check whether Panorama holds a useful view near the edge. For Orbit360, check whether the camera stops before the avatar moves and stays still until the bounce. Record pickups separately from detections.

## Clip A

**Strawberry Field · Radar → Vista → VistaPlus · 909 frames at 30 fps**

A large strawberry partly covered the left-hand landing marker at 11.33–13.43 seconds. Later, effects split a circle into bright fragments at 24–26 seconds. Around 27 seconds, the camera dropped. The recording does not establish what caused that change.

| Frames 340–403, inclusive | Radar | Vista | VistaPlus |
| --- | ---: | ---: | ---: |
| Leftward input, including diagonals | 44/64 | 63/64 | 63/64 |

Vista grouped visible pieces of a disk and checked the area around a possible Combo icon. VistaPlus retained the same leftward count on this segment. An input count alone cannot show whether the avatar arrived in time.

## Clip B

**Strawberry Field · Vista → VistaPlus · 1,205 frames at 30 fps**

The source recording measured 1918 × 1078. The replay sampled the game client at 960 × 504. At 22.70–23.50 seconds, a rotating Haste token appeared to the left of the player over a bright tile. At 27.87–28.33 seconds, illuminated flower tiles below the player produced false Combo candidates in Vista.

| Measurement | Vista | VistaPlus |
| --- | ---: | ---: |
| Haste detections in frames 681–705 | 0/25 | 11/25 |
| Leftward input in the same interval | 0/25 | 25/25 |
| Selected target at frame 706 | Ordinary coconut | Ordinary coconut |
| Frames with camera drag active, entire clip | 533/1,205 | 402/1,205 |

**Why 11 detections can produce 25 movement frames.** A spinning token briefly presents its narrow edge. VistaPlus can keep a previously confirmed direction for up to 205 ms in overhead mode. Distance, movement pace and field boundaries can end that hold sooner. A coconut can take priority immediately.

The Vista field estimate never met its full-view test in this clip. The VistaPlus camera routine compares coverage across a bounded sweep and pauses at its best position for 1.35 seconds. If the estimate already fits, it skips the sweep. The real angle depends on camera sensitivity.

Some frames in this recording supplied token patterns during development. Test on a new recording before estimating performance on unseen tokens.

## VistaPlus controller checks

These are separate development simulations. They use synthetic inputs or small target crops and are not live Roblox results.

| Scenario | Observed result |
| --- | --- |
| Seven possible best camera positions | Chose the expected position in 7/7 cases. A new coconut interrupted the hold in 7/7 cases. |
| Spinning Haste crops with direction, frame time, speed and visibility varied | Started moving in 24/24 cases and reached within 12 analysis pixels in 24/24. Released input after disappearance. |
| Strawberry landing disk, including partial cover | Started pursuit in 24/24 cases and stopped within half the radius in 24/24. |
| Ring during a sweep | Interrupted the sweep and moved in the expected direction on the first detection in 12/12 cases. |
| Synthetic runner and other icons | Detected 144/144 runner variants. Flagged 0/1,008 comparison icons. |
| Stopping with delayed movement feedback | The controller settled in 981/1,080 and 978/1,080 cases for two marker shapes. Delayed braking still needs work. |
| Keyboard, sprinkler and digging | Simulated focus changes, button release, slot 1 placement and repeated digging on both 32-bit and 64-bit input layouts. |

## Field reference

Approximate X and Z spans in studs from the supplied model’s field parts. The part dimensions do not determine the playable boundary on every server. VistaPlus estimates the visible field from pixels.

| Field | X | Z | Main live check |
| --- | ---: | ---: | --- |
| Coconut Field | 120.31 | 84.33 | Stop before the edge with high Haste. |
| Spider Field | 112.31 | 106.02 | Separate markers from the light background. |
| Strawberry Field | 89.65 | 106.29 | Track through the strawberry, tile highlights and nearby effects. |
| Pepper Patch | 82.39 | 110.55 | Check the narrow axis and the far corners. |

## Recount the decisions

Run `python tests/check.py` from the repository root. The script rebuilds all three root macros and checks file hashes. It verifies frame order, action counts and separation of camera drags from movement for clips A and B. The camera trials above are separate development results. It reads the saved [decision table](../tests/decisions.csv). It does not reprocess video or start the game.

Frame numbers start at zero. In the key columns, `A` is left, `D` right, `W` forward and `S` backward. Two letters indicate a diagonal. A dash means no movement or no target. An empty Radar column means that build was absent from the comparison. A pan value of `1` means the simulated right-button drag was active.

The public data contains decisions only. Raw recordings, player details and game files are excluded.

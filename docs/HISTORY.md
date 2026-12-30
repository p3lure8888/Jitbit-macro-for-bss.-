# CocoCombo bug and TODO history

[Current build](../README.md) · [Open checklist](https://github.com/p3lure8888/Jitbit-macro-for-bss.-/issues/1) · [Replay evidence](TESTS.md) · [Build archive](../archive/README.md)

This log follows the order of the field reports and development work. A **Bug** records observed behavior. A **TODO** records a requested change. A **Test** records an offline finding. “Implemented” describes a code path. Live collection still needs verification.

Reports of the same symptom in quick succession share one entry. A recurrence gets a new entry after at least five other items. The **Earlier** column links the observations by ID. A change in the requested behavior stays in the history even if a later decision replaced it.

## 1. First target and Jitbit setup

| ID | Type | Report or request | Outcome | Earlier |
| --- | --- | --- | --- | --- |
| 01 | TODO | Find the Coconut Belt Combo marker on Coconut Field and Spider Field. | Detect a ring in the visible game window. Verify each field separately. | — |
| 02 | TODO | Aim at the middle of the marker quickly enough to keep the chain going. | Aim from the estimated feet position. Check landing accuracy under Haste. | — |
| 03 | TODO | Follow the full sequence from 0× through 100×, including changes in digit width. | Ring tracking is independent of the displayed count. A live 100× chain remains unverified. | — |
| 04 | TODO | Deliver a single downloadable macro that opens directly in Jitbit. | The current file embeds C# and needs no external template file. | — |
| 05 | Bug | The original image-detection sample was a placeholder. | Replace fixed-image dependence with ring shape, color and icon checks. | — |
| 06 | TODO | Use available game data and reference footage to understand how the target looks and moves. | Use screen observations and test cases. The macro needs no game assets at runtime. | — |
| 07 | TODO | Search the whole visible field while collecting ordinary coconuts and Haste between Combo targets. | Implemented priority order is Combo, ordinary coconut, Haste. | 01 |

## 2. Startup and the first patrol

| ID | Type | Report or request | Outcome | Earlier |
| --- | --- | --- | --- | --- |
| 08 | Bug | The avatar did not approach a visible Combo marker. It was unclear whether detection or movement failed. | Separate target preview from movement and show the selected target. | 02 |
| 09 | Bug | Pressing Play appeared to do nothing. | The Test build added prompts. Check foreground focus, released keys and the startup timeout. | — |
| 10 | TODO | Remove the setup menu and start automatically. | VistaPlus waits up to 30 seconds for Roblox and starts without a menu. | 04 |
| 11 | TODO | Move around the field while looking for the next coconut. | Auto added a patrol. Later requests replaced idle walking with camera search. | — |
| 12 | TODO | Keep digging automatically while looking for targets. | Auto Dig repeats mouse presses. F2 toggles gathering. | — |
| 13 | Bug | Haste tokens were not being collected between coconuts. | Added runner matching and a manual F3 sample. Field collection remains open. | 07 |
| 14 | Bug | Ordinary coconut markers were also skipped. | Added a separate landing-disk detector and F1 color sampling. | 07 |
| 15 | Bug | The avatar followed a route but walked past all targets. | A route alone could move the avatar without a valid target. Test detection and pursuit independently. | 08 |

## 3. Speed, field edges and corner positioning

| ID | Type | Report or request | Outcome | Earlier |
| --- | --- | --- | --- | --- |
| 16 | Bug | Picking up speed with a high Haste stack could carry the avatar outside the field. | Limit outward movement near the estimated boundary and shorten final corrections. Retest at all edges. | — |
| 17 | TODO | Place a sprinkler with slot 1. | Send a single press after field setup. Reframing must not repeat placement. | — |
| 18 | TODO | Measure Coconut Field and use its size to guide positioning. | Recorded reference dimensions. Current steering uses visible boundaries. | — |
| 19 | TODO | Stay near a corner between pickups and leave only for targets. | Tested as an alternative to patrol. Later replaced by staying at the last landing position. | 11 |
| 20 | TODO | Pick up Inspired Coconuts as well as ordinary and Combo coconuts. | Open. A dedicated Inspired classifier has not been verified. | — |
| 21 | TODO | Choose the starting corner and measure the field automatically. | AutoCorner tried this. Current setup frames the field without walking to a corner. | — |
| 22 | Bug | The avatar reached a corner and stopped pursuing targets. Two consecutive reports described the same failure. | Do not require a completed corner route before tracking a marker. | 15 |
| 23 | Bug | Movement broke into short, jerky steps. | Keep compatible movement keys held and release them when the target or game focus is lost. | — |

## 4. Camera sweeps and the Wide / Focus reports

| ID | Type | Report or request | Outcome | Earlier |
| --- | --- | --- | --- | --- |
| 24 | Bug | Haste was still missed while movement was stuttering. | Check tilted, side-on and partially obscured tokens as separate cases. | 13 |
| 25 | TODO | Search much faster with the camera, stop to catch a coconut and resume after the bounce. | Added interruptible camera sweeps. The requested speed increase has no measured multiplier. | — |
| 26 | TODO | Show as much of the field as possible in a single view. | Try overhead framing and zoom before sweeping. The game can limit coverage. | — |
| 27 | TODO | Use the runner icon as a reference even though it looks different on the ground. | Match the runner silhouette at several widths and orientations. | — |
| 28 | Bug | With a wider view the avatar sometimes stopped approaching coconuts entirely. | Check recognition at smaller apparent marker sizes and near the edge of the frame. | 22 |
| 29 | Bug | Another run looked almost idle and movement remained slow. | Show search, movement, waiting and blocked states separately. | 23 |
| 30 | Bug | Focus placed the sprinkler, dug once and ran briefly, then stopped making progress. | Test repeated digging independently of startup, camera drags and movement. | 12 |
| 31 | Bug | A coconut could be visible against green grass without triggering a run. | Check the marker rim against the surrounding grass and inspect F7 before adjusting the aim. | 14 |

## 5. Landing, waiting and changing the idle behavior

| ID | Type | Report or request | Outcome | Earlier |
| --- | --- | --- | --- | --- |
| 32 | Bug | A field report estimated that about four out of five catches worked. The remaining misses still broke chains. | Treat the estimate as feedback. No controlled pickup-rate measurement was available. | 08 |
| 33 | Bug | On approach, the avatar sometimes stopped short of the center. | Check the estimated feet position, residual movement and stopping distance. | 02 |
| 34 | TODO | Raise the camera automatically to look down on the landing marker. | The overhead view is now the default. F9 toggles the alternate view. | 26 |
| 35 | TODO | Measure Strawberry Field and Pepper Patch for field-aware testing. | Added their dimensions to the [field reference](TESTS.md#field-reference). | 18 |
| 36 | TODO | Return to the field center after each catch for a wider view. | Rebound, Glide and Scout explored this behavior. It was later retired. | 19 |
| 37 | TODO | Once inside the ring, stop moving until the bounce, even through a short obstruction. | Hold near the marker and use a stable new target or disappearance to release the wait. | 25 |
| 38 | Bug | Returning to the center did not work reliably. | Keep the failure in the record. Returning to center is no longer an acceptance criterion. | — |
| 39 | Bug | Haste tokens were still being skipped during recovery between catches. | Check that an expired coconut hold allows a token pursuit to start. | 24 |
| 40 | Bug | Movement sometimes slowed to a stutter again. | Compare key continuity and short braking corrections across frame delays. | 29 |
| 41 | Bug | Repeated reports described missed coconuts alongside missed Haste and failed recentering. | The back-to-back reports are grouped here. Test the transition between targets in one run. | 31 |

## 6. Radar, Vista and VistaPlus

| ID | Type | Report or request | Outcome | Earlier |
| --- | --- | --- | --- | --- |
| 42 | TODO | Replace the return trip with a rapid left/right camera search from the current position. | Current behavior. Do not send idle WASD to reach a preset point. | 36 |
| 43 | TODO | Get close enough to catch the coconut without repeatedly correcting to the exact center. | Stop in a usable area and verify the actual bounce before judging a catch. | 33 |
| 44 | Bug | In the Radar recording the avatar still approached slowly or failed to enter a visible marker. | A partially covered circle and false Combo candidates interrupted the approach. See [clip A](TESTS.md#clip-a). | 28 |
| 45 | Test | The camera dropped to a low angle around 27 seconds in clip A. | The trigger is unknown. Check recovery when sky enters the image. | 34 |
| 46 | Test | Separate green fragments could pull the aim away from the real landing area. | Vista groups bright fragments and checks the surrounding marker before accepting a candidate. | — |
| 47 | Bug | Vista improved coconut pursuit, but a rotating Haste token was still missed on a bright tile. | Added tilted runner patterns and a bounded hold through gaps in detection. See [clip B](TESTS.md#clip-b). | 39 |
| 48 | TODO | Automatically choose the view that covers the most of the field without delaying a coconut run. | VistaPlus compares up to seven positions, briefly holds the best view and interrupts a scan for a target. | 34 |
| 49 | Test | A small illuminated flower tile sometimes looked like a Combo marker and interrupted pursuit. | Filter weak, small green candidates in the overhead view. Keep checking distant genuine markers. | — |
| 50 | Test | The first camera-selection test stopped one step before the far endpoint. | Track both sweep endpoints. All seven simulated best-view positions passed after the change. | — |
| 51 | TODO | Preserve the working build and document the outstanding problems in English. | Vista remains downloadable. [Issue #1](https://github.com/p3lure8888/Jitbit-macro-for-bss.-/issues/1) tracks live checks. | — |

The current rule is to stay near the last catch until a useful target appears. Patrol, corner parking and forced recentering explain older reports. They are intentionally absent from the current checklist.

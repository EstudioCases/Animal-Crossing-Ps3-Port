# R94.1: comparing the two R94 profiles

The [Windows kit](https://github.com/EstudioCases/Animal-Crossing-Ps3-Port/releases/tag/R94.1) builds one PKG at a time from the [same two disc images](../README.md#disc-requirements). R94.1 is the **launcher** revision. Both outputs are R94, include the [inventory cursor correction](r94-inventory-hand.md) and use title ID `ACGC00001`. Use separate emulator installations for comparisons. On one system, installing the other package can replace the existing game.

## What changed

- **CFW / RPCS3** remains the default. All 29 original kit files in `R94/` are unmodified. The generated PKG was compared byte for byte with the original R94.
- **HEN R94** selects a separate development build with 72 precompiled RSX material programs. It does not substitute an R93 executable. A previous 62-program build logged a missing material (`080beaf5`) and 14 CPU fallback messages on the opening route. The new cache includes that material and other variants seen in the CFW runs.
- The launcher checks the selected builder, resources, disc contents and final package. Missing or substituted HEN components fail validation instead of silently producing CFW. The original CFW generator does not require the HEN add-on.

## Reproduction

1. Follow the [build instructions](../README.md#quick-start) in a new directory. Generate each profile, compare the [package digests](../README.md#generated-packages) and retain both outputs. The two PKGs are **not** supposed to match one another.
2. Install each PKG in its own empty RPCS3 profile with the same firmware, configuration and controls. This comparison used RPCS3 0.0.40-19261-e05d3597, Vulkan, Spanish and 1920 × 1080 captures. Each run starts from the installed game without an EBOOT replacement.
3. Allow the title to loop once. Select START. Check the first dialogue, train, both name keyboards, station, walk to the houses, enter a house and return outside. Finish the introduction and open the inventory.
4. With the hand on slot 1, move right twice and down once to slot 8. Repeat for slot 15. Compare the selected slot, not the exact phase of the animated hand. Scenery and characters can also differ between new towns.
5. In the game's TTY output, check the scene order, audio submissions, reported RSX fallback events and 300-frame performance windows. For HEN, check `profile=R94_OFFLINE entries=72` and `[PS3/RSX/SHADER] hash=080beaf5`. Do not equate the cache policy string `fallback=cpu` with an actual `[PS3/RSX/FALLBACK]` event.

## Results from the installed packages

| Observation | CFW / RPCS3 | HEN R94 |
| --- | ---: | ---: |
| Last frame in complete reporting windows | 73,501 | 54,301 |
| 300-frame reporting windows | 245 | 181 |
| Median reported frame submission rate | 60.001/s | 60.001/s |
| Frames over 50 ms | 10 | 6 |
| Recorded RSX material IDs | 67 | 67 |
| Game-side shader compilations at runtime | 17 | 0 |
| Missing material / CPU fallback messages | 0 / 0 | 0 / 0 |
| Nonzero audio reports / sampled output reports | 77 / 81 | 57 / 61 |
| Reports with underruns, rejected or clipped samples, or resampling errors | 0 | 0 |
| Fatal emulator errors detected | 0 | 0 |

Both installations followed scene IDs `33 → 33 → 19 → 15 → 7 → 20 → 7`. All 67 recorded material IDs, stage counts and program sizes matched in order. The HEN cache includes 72 programs in total; this run did **not** exercise every possible material. The two installations had 1,451 byte-identical files out of 1,454. The differences were the executable, its checksum file and build provenance. These counts describe the installed directories, including emulator metadata, not just the input asset list.

The name and town keyboard letter regions matched pixel for pixel in the 1080p captures (rectangle x=552–1251, y=605–876). All three inventory checks selected the expected slots: **1, 8, 15**. The first dialogue name label matched, and 99.52% of pixels in the sampled text region matched exactly. These checks do not imply that moving backgrounds or entire frames are identical.

The runs had different durations and included pauses for inspection. Timing is based on game-side frame submissions, not measured display refresh. Occasional long frames occurred in both profiles. Audio checks cover the sampled game output, not perceived sound quality.

## Scope

RPCS3 runs the game; it does not reproduce the physical HEN launch environment. The HEN profile is an SDK development package, not a signed retail release. Physical HEN startup and resolution of [issue #2 (80010009)](https://github.com/EstudioCases/Animal-Crossing-Ps3-Port/issues/2) are unconfirmed. This check is not a full playthrough, a save/restore test or a hardware performance guarantee.

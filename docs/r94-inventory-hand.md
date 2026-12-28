# R94: inventory hand alignment

On a 16:9 screen the pointing hand could appear over the pencil, an adjacent item or the mail area, even though the game had selected the correct pocket. The displacement changed across the row. A constant offset would fix only one column.

## Change

The icon grid used the aspect-correct projection, but the centers of the hand and shadow subviews still moved across the full display width. At 1920 × 1080 the grid advanced 108 pixels per column and the cursor viewport advanced 144.

The [source diff against R93](r94-inventory-hand.patch) changes only `src/game/m_hand_ovl.c`. The PS3 overlay caches the existing renderer's horizontal correction when constructed. Both subviews use that factor on the offset from screen center, leaving the half-width of the viewport unchanged. There is no adjustment to hit testing, input, cursor animation, items, vertical placement or the global renderer.

This is a review diff for the **retail PS3 branch**. It requires the retail `gx_widescreen.h` and `ps3_gx_widescreen_cull_x()`, which the older platform snapshot in this repository predates. The [R94 kit](https://github.com/EstudioCases/Animal-Crossing-Ps3-Port/releases/tag/R94) already includes the compiled fix; users do not need to apply this diff.

## Checks

- In isolated RPCS3 runs at 1920 × 1080, the test fixture opened a populated inventory and supplied identical direction inputs to R93 and R94. It visited all 15 pockets, reversing direction in the middle row. Selected slot and hand state agreed in each pair.
- The measured horizontal shift of the hand between matched frames was **+99, +63, +27, −9, −45 pixels**, left to right, in each row. Vertical shift was zero. These are capture measurements, not constants in the game.
- A separate run picked up an item, moved across columns and rows, put it back, entered the mail grid and returned. The hand object used for these tests matched the release object byte for byte. Test inputs, inventory setup and frame capture code are not in the release.
- The link inputs changed only for the hand object. The PPU draw routine retained its call targets, number of indirect calls and division count. No extra drawing pass or per-frame aspect calculation was added. This is not a physical-console FPS benchmark.
- All 1,450 package files other than the executable and its two verification files matched R93. The Windows launcher rebuilt the complete [expected PKG](../README.md#disc-requirements) from the two discs in a clean directory, with a byte-for-byte match.

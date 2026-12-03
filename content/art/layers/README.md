# Layers

Paintings that stand by themselves in a side-view place, shown by `world/look/PaintedLayer` with their see-through pixels cut away (see "Side view" in `CLAUDE.md`). All are straight-on flat elevations with a transparent background and a straight bottom edge, evenly lit with no cast shadows; the game lights and tints them.

| Layer | Pixels | `Width` in the arcade | Notes |
|---|---|---|---|
| `arcade_roofs_summer` | 1577×724 | 5.4 m | Tiled roof band (the bottom 35%) with an antenna, water tank, air conditioner, chimney and laundry rack above it. Repeats left to right. Sits on top of the 4 m shop fronts. |
| `arcade_skyline_summer` | 2020×724 | 36 m | Hazy apartment blocks, houses, poles and trees. Repeats left to right. Stands far behind the street. |
| `arcade_fg_lamp` | 382×2163 | 0.6 m | Street lamp post with a hanging basket and a blank pennant, cut off at the bottom. Foreground. |
| `arcade_fg_planter` | 1683×783 | 3.0 m | Timber planter with shrubs and a parked bicycle, cut off at the bottom. Foreground. |

How they were made (Codex, one image each, with `art/style/parts/mood_day.png` and `content/art/fronts/kissa_mori_summer.png` as style references, all five right on the first try):

- Repeating strips were painted on a 3:1 canvas (2172×724) with the brief asking for a plain stretch at both ends. The skyline's last 7% was cross-faded into its first and dropped. The roof tiles did not line up at the full width, so the strip was cut to the distance at which the eave tiles match (1577 px from x 288) and the seam cross-faded over 56 px.
- Foreground pieces were asked for in slightly darker, cooler tones and are darkened further in the scene with `Tint`. Tell Codex the piece is cut off by the bottom edge; the planter still came with a 35 px gap below it, which was cropped.
- Clean-up on every cut-out: alpha under 24 set to 0 and over 240 to 255 (the image tool leaves near-zero haze and 252 where it should be solid), then cropped to the painted area.

Import with mipmaps on, as for the other paintings. A snow version of a layer is an edit of the summer one ("change nothing else"), as for the fronts.

## Day: shrine, apartment and university layers

The other three day places, painted in the same way. Sizes are the width each is meant to be shown at.

| Layer | Pixels | Shown at | Notes |
|---|---|---|---|
| `shrine_hall_roof_summer` | 2161×704 | 7 m | The shrine hall's sweeping roof with deep eaves, to sit on the 5 × 2.6 m `shrine_hall_summer` front. Shares its canvas with `shrine_hall_roof_snow`. |
| `shrine_grove_summer` | 2020×717 | 24 m per repeat | Far row of tall cedars in summer green with a clearing between repeats; the shrub line along the bottom runs through. Shares its canvas with `shrine_grove_snow`. |
| `apartment_entry` | 410×768 | 1.6 m | The front door facing us with an umbrella on a hook and a shoe shelf, continuing `apartment_room_wall`. |
| `university_entry` | 614×1024 | 2.4 m | A double door with glass panes and a transom, continuing `university_library_wall`. |
| `apartment_room_edge` | 102×768 | 0.4 m | Cut end of the room's wall: a timber post with plaster either side. |
| `university_room_edge` | 102×1024 | 0.4 m | Timber end post, floor to ceiling, with a capital and a base, for both ends of the 16 m back wall (it is symmetric, so flipping changes nothing). It has no wall beside it: the library and gym walls have their rails at different heights and different colours, so any wainscot on the post would step against one of them. |
| `university_pillar` | 154×1024 | 0.6 m | Floor-to-ceiling timber pillar with a stepped capital and base, to hide the join between the library and gym walls. |
| `shrine_fg_branch_summer` | 1748×865 | 3 m | Foreground: leafy maple branch hanging from the top edge. |
| `apartment_fg` | 1463×772 | 2 m | Foreground: floor cushion with a stack of books, cut off at the bottom edge. |
| `university_fg` | 1378×1094 | 1.5 m | Foreground: library book trolley standing on the bottom edge (its wheels touch it; nothing is cropped). |

How the day pieces were made (Codex, one image each, `art/style/parts/mood_day.png` plus the wall painting each piece sits next to as the style references):

- The entries and room pieces were painted with the wall they continue as a reference, so the plaster, wainscot, rail and cornice heights match. The entries were cropped and scaled to 256 px per metre.
- The room edges and the pillar are narrower than the tool allows, so they were painted on a 1:3 canvas with flat grey around them. The grey was removed (for the pillar, wherever it touches the canvas border, so the stepped capital and base keep their width), the room edges were cut to their ratio around the post and everything was scaled to 256 px per metre. `university_room_edge` was first painted that way as a post with wainscot and plaster, but its rail sat 0.57 m above the library wall's and did not match the gym's, so after review it is the pillar squeezed to 0.4 m wide.
- The maple branch came back on a white background on the second try (the first was a tall tuft that did not fill the canvas); the white was keyed out and the leaf colour recovered from it.
- The hall roof and grove were painted first and the snow versions are edits of them, so the pairs swap on the same canvas.
- Clean-up on the day pieces as on the arcade ones: alpha under 24 to 0 and over 240 to 255 as the last step, after any scaling (scaling brought the haze back on the pillar). The pillar's right edge came with a dithered dark rim, so its alpha was set to 0 or 255 around 100.

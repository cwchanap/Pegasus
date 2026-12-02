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

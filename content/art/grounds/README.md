# Grounds

Ground paintings for the side-view places: seen from straight above, tileable in both directions. A scene shows one on a flat `PlaneMesh` with the toon shader, repeated with `uv_scale` (see "Side view" in `CLAUDE.md`).

| Ground | One tile covers | Pixels | Used in |
|---|---|---|---|
| `arcade_paving_summer` | 3.2 × 3.2 m (8 × 8 pavers of 0.4 m) | 1024×1024 | day arcade |

How `arcade_paving_summer` was made (Codex, one image, with `art/style/parts/mood_day.png` and a shop front as style references):

- The brief asked for an orthographic top-down patch filled edge to edge with square pavers on an exact grid, the image edges falling on joints, evenly lit, no shadows or objects. It came back 1254×1254 with 8 pavers across (10 were asked for), so one tile is mapped to 3.2 m.
- Both edges carried a joint line, so 1 px was trimmed all round before scaling; it then repeats with no seam work.
- As painted it read as a pink checkerboard under the characters, so each paver's tone was pulled 45% toward the average and the saturation cut to 80%. Ask for less contrast between pavers next time.

Import with mipmaps on (`mipmaps/generate=true`, `detect_3d/compress_to=0`): the ground is seen at a flat angle and shimmers without them.

# Grounds

Ground paintings for the side-view places: seen from straight above, tileable in both directions. A scene shows one on a flat `PlaneMesh` with the toon shader, repeated with `uv_scale` (see "Side view" in `CLAUDE.md`).

| Ground | One tile covers | Pixels | Used in |
|---|---|---|---|
| `arcade_paving_summer` | 3.2 × 3.2 m (8 × 8 pavers of 0.4 m) | 1024×1024 | day arcade |

## Night (snow) grounds

| Ground | One tile covers | Pixels | Used in |
|---|---|---|---|
| `street_snow` | 4 × 4 m | 1024×1024 | night main street: trodden snow with tyre ruts and footprints running left to right |
| `arcade_paving_snow` | 3.2 × 3.2 m (8 × 8 pavers) | 1024×1024 | night arcade: edit of `arcade_paving_summer`, same pavers under a thin trodden layer of snow |
| `shrine_ground_snow` | 4 × 4 m | 1024×1024 | shrine grounds: deep untrodden snow |
| `shrine_path_snow` | 5.4 m long × 1.8 m wide | 2172×724 | shrine slab path under a thin trodden layer of snow. Repeats along its length only |

The squares were painted at about 1254 px, tiled with a 7% cross-fade in both directions and scaled to 1024; `arcade_paving_snow` is the summer paving edited, so it was only trimmed by 1 px (the joint at each edge) and scaled. `shrine_path_snow` is the painting as it came, three slabs with a joint at each end, so it repeats as it is. The edits were kept very pale because people stand on them; a second paving try came back darker and was not used.

How `arcade_paving_summer` was made (Codex, one image, with `art/style/parts/mood_day.png` and a shop front as style references):

- The brief asked for an orthographic top-down patch filled edge to edge with square pavers on an exact grid, the image edges falling on joints, evenly lit, no shadows or objects. It came back 1254×1254 with 8 pavers across (10 were asked for), so one tile is mapped to 3.2 m.
- Both edges carried a joint line, so 1 px was trimmed all round before scaling; it then repeats with no seam work.
- As painted it read as a pink checkerboard under the characters, so each paver's tone was pulled 45% toward the average and the saturation cut to 80%. Ask for less contrast between pavers next time.

Import with mipmaps on (`mipmaps/generate=true`, `detect_3d/compress_to=0`): the ground is seen at a flat angle and shimmers without them.

## Day: shrine, apartment and university grounds

| Ground | One tile covers | Pixels | Used in |
|---|---|---|---|
| `shrine_ground_summer` | 4 × 4 m | 1024×1024 | shrine grounds: raked gravel and packed earth |
| `shrine_path_summer` | 5.4 m long × 1.8 m wide | 2172×724 | shrine stone slab path, lying on top of the ground. Repeats along its length only |
| `apartment_floor` | 4 × 4 m | 1024×1024 | his room: worn wood boards running left to right |
| `library_floor` | 4 × 4 m | 1024×1024 | university library: polished dark boards |
| `gym_floor` | 4 × 4 m | 1024×1024 | university gym: pale sprung wood, no court lines (they would repeat) |

Painted at about 1254 px and tiled with a 7% cross-fade in both directions, then scaled to 1024. `shrine_ground_summer` took three tries: the first two came back with polka-dot patches that read as a repeat, so the third asked for no isolated features. `shrine_path_summer` is the painting as it came, three slabs with a joint at each end, so it repeats as it is.

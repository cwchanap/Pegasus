# Building fronts

Flat, straight-on paintings of the south face of the building boxes, which is the only face the camera sees. A `world/look/PaintedFront` on each box shows them (see "Look" in `CLAUDE.md`). 256 px per metre. Each exterior has a `{name}_summer.png` and a `{name}_snow.png` (3 AM under heavy snow, same layout); the interiors are summer only. Skies are in `content/art/skies/`.

| Front | Size (m) | Pixels | Box it covers |
|---|---|---|---|
| `apartment_block` | 12 × 7 | 3072×1792 | night `Home/Apartment` |
| `university_hall` | 20 × 8 | 5120×2048 | night `University/Hall` |
| `university_gate_pillar` | 0.8 × 3 | 205×768 | night `University/GateL` and `GateR` |
| `drugstore` | 4 × 4 | 1024×1024 | night `Arcade/ShopsN` 0–4 m from the west end; day `Geometry/Drugstore` |
| `kissa_mori` | 4 × 4 | 1024×1024 | `ShopsN` 4–8 m; day `Geometry/KissaMori` |
| `books` | 4 × 4 | 1024×1024 | `ShopsN` 8–12 m; day `Geometry/Books` |
| `winter_gear` | 4 × 4 | 1024×1024 | `ShopsN` 12–16 m; day `Geometry/WinterGear` |
| `shrine_hall` | 5 × 2.6 | 1280×666 | `Shrine/ShrineHall` (night), `Geometry/Hall` (day) |
| `house_row_low` | 8 × 3, tiles | 2048×768 | night `Blocks/HousesSW` (18 m), `MiddleS` (16 m) |
| `house_row_tall` | 8 × 6, tiles | 2048×1536 | night `Blocks/CornerNE` (10 m), `HousesNW` (8 × 6) |
| `apartment_room_wall` | 8 × 3 | 2048×768 | day apartment `Room/BackWall` |
| `university_library_wall` | 8 × 4 | 2048×1024 | day university `Room/LibraryWall` |
| `university_gym_wall` | 8 × 4 | 2048×1024 | day university `Room/GymWall` |

The shop boxes are 4 × 4 m, one box per shopfront, by day and at night.

## Where the openings are

Metres from the left edge of the face, and up from the street or floor.

- `apartment_block`: door 5.3–6.7, 0–2.2 (the `HomeDoor` area is in front of it). Windows 1.8–3.2 and 8.8–10.2, both 3.65–4.75; they replaced the grey-box `Home/Door`, `Window0` and `Window1`. The left window and the door lamp are lit in the snow version.
- `university_hall`: entrance 8.4–11.6, 0–2.8. The UNIVERSITY plate is 7–13, 3.0–3.8, so the scene has no `University/Sign` label.
- `kissa_mori`: door 0.1–1.5, 0–2.2; window 1.55–3.95, 1.0–2.2. In the night scene that puts the door centre at x 38.8 and the window centre at x 40.75. The painted door and window replaced the grey-box `KissaDoor`, `KissaWindow` and `KissaSign`; the café's entry, the `KissaSpot` area, sits at (38.8, 0, -9.1) so its prompt is over the painted door, and `KissaLight` at x 40.75 lights the street from the window. The day version has a hiring notice in the window; in the snow version the window glows warm from inside, since the night route ends here.
- `shrine_hall`: doors 1.7–3.3, 0–2.0 (in front of them, the `HallSpot` area and, until the lanterns are lit, the `HallSnow` drift).
- `apartment_room_wall`: window frame 2.7–4.85, 1.15–2.45 (it replaced the grey-box `Room/Window`).
- `university_library_wall`: windows 0.35–1.43, 1.72–2.78, 4.71–5.82 and 6.08–7.11, from 1.65 up; map 2.98–4.56, 1.8–3.0 (the two shelves stand under it, the desks under the window pairs). The wainscot is plain, up to about 1.5 m in the library and 1.9 m in the gym.

## Tiling

The house rows and skies repeat left to right. The seam was blended across a plain strip of wall (or sky) at both edges. HousesSW (18 m) and CornerNE (10 m) are not multiples of 8 m, so each stretches its repeat a little (`PaintedFront.Repeat` 2 on HousesSW and MiddleS, 1 on CornerNE and HousesNW) rather than ending mid-house.

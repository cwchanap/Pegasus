// The toon shader drawn see-through, for scenery the camera has to look through (world/Cutaway
// swaps it in over the bridge while he walks under it). Alpha-blended and never written to the
// depth buffer, which is the point: a fade through GeometryInstance3D.Transparency still writes
// depth, so whatever stands behind the faded mesh (him) is cut away from the picture.
shader_type spatial;
render_mode specular_disabled, depth_draw_never;

#define FADE
#include "res://world/look/toon.gdshaderinc"

// The toon shader for a painting with its own outline (world/look/PaintedLayer: a roof line,
// a far skyline, a foreground piece): the painting's see-through pixels are cut away. Drawn
// from both sides, so a layer can be flipped. Same shading as toon.gdshader.
shader_type spatial;
render_mode specular_disabled, cull_disabled;

#define CUTOUT
#include "res://world/look/toon.gdshaderinc"

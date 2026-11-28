// The toon shader for a model drawn from both sides (a prop whose imported material is
// double-sided, like the cedar's open foliage). Same shading as toon.gdshader.
shader_type spatial;
render_mode specular_disabled, cull_disabled;

#include "res://world/look/toon.gdshaderinc"

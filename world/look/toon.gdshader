// The one shading model for every 3D surface: two light bands (lit and shade), a soft rim
// and snow on upward faces. The shade band is the scene's ambient light, so each scene's
// WorldEnvironment and key light set the day or night palette. The dark outline is a
// separate screen pass (outline.gdshader). The shading itself is in toon.gdshaderinc, shared
// with toon_double_sided.gdshader. See "Look" in CLAUDE.md.
shader_type spatial;
render_mode specular_disabled;

#include "res://world/look/toon.gdshaderinc"

// A sky painting on a far plane (Backdrop.cs): as painted, no lighting and no fog,
// repeated left to right.
shader_type spatial;
render_mode unshaded, fog_disabled, shadows_disabled;

uniform sampler2D sky : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform float tiles = 1.0;
// Multiplies the painting: white as painted, warmer toward dusk (Look.SetDusk).
uniform vec3 tint : source_color = vec3(1.0);

void fragment() {
	ALBEDO = texture(sky, vec2(UV.x * tiles, clamp(UV.y, 0.002, 0.998))).rgb * tint;
}

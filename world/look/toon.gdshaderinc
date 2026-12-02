// The toon shading shared by toon.gdshader, toon_double_sided.gdshader, toon_fade.gdshader
// (which defines FADE) and toon_cutout.gdshader (which defines CUTOUT). See "Look" in CLAUDE.md.

// 0 by day, 1 at night; set per scene by the scene root (SnowArea), see Look.cs.
global uniform float snow_amount;

#ifdef FADE
// Opacity of a surface the camera looks through (see world/Cutaway). Only the fade variant
// writes ALPHA: any use of it moves a shader to the transparent pass.
uniform float fade_alpha : hint_range(0.0, 1.0) = 1.0;
#endif

uniform vec4 albedo : source_color = vec4(1.0);
uniform sampler2D albedo_texture : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform bool use_texture = false;
uniform vec2 uv_scale = vec2(1.0);
// How much of snow_amount this surface takes: 1 for open ground and roofs, less for a
// trodden street, 0 for a painting that already has its snow.
uniform float snow_cover : hint_range(0.0, 1.0) = 1.0;
uniform vec4 snow_color : source_color = vec4(0.74, 0.83, 1.0, 1.0);
// At night, colours painted for summer (props, boxes) shift to the cold night palette by
// snow_amount. 0 for a painting already made for the night (the snow fronts).
uniform float night_grade : hint_range(0.0, 1.0) = 1.0;
uniform vec4 night_tint : source_color = vec4(0.62, 0.7, 1.0, 1.0);
// Share of the colour shown as painted whatever the light: a painting (a front, a wall)
// keeps its look in a dim scene and still takes the lamps and shadows.
uniform float self_lit : hint_range(0.0, 1.0) = 0.0;
// Width of the soft edge between the lit and shade bands.
uniform float band_softness : hint_range(0.0, 0.5) = 0.06;
uniform float rim_strength : hint_range(0.0, 1.0) = 0.25;
// Glows by itself (lantern flames, lit windows): adds albedo * emission_energy.
uniform float emission_energy : hint_range(0.0, 8.0) = 0.0;

varying vec3 world_pos;

// Cheap value noise, so snow on sloped faces has a ragged edge.
float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	vec2 u = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), u.x),
		mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), u.x), u.y);
}

void vertex() {
	world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	UV *= uv_scale;
}

void fragment() {
	vec4 base = albedo;
	if (use_texture) base *= texture(albedo_texture, UV);
	EMISSION = base.rgb * emission_energy; // light keeps its own colour at night
	// Night grade: keep a third of the saturation, then cool it toward ice blue.
	float luma = dot(base.rgb, vec3(0.3, 0.59, 0.11));
	vec3 night = mix(vec3(luma), base.rgb, 0.35) * night_tint.rgb;
	base.rgb = mix(base.rgb, night, snow_amount * night_grade);
	// The view normal is already flipped on a double-sided back face, so snow follows the side we see.
	float up = normalize(mat3(INV_VIEW_MATRIX) * NORMAL).y;
	float ragged = (noise(world_pos.xz * 4.0) - 0.5) * 0.3;
	float snow = smoothstep(0.45, 0.7, up + ragged) * snow_amount * snow_cover;
	vec3 colour = mix(base.rgb, snow_color.rgb, snow);
	ALBEDO = colour * (1.0 - self_lit);
	EMISSION += colour * self_lit;
#ifdef FADE
	ALPHA = fade_alpha;
#endif
#ifdef CUTOUT
	// The painting's own outline: cut where it is see-through, solid (and in the depth
	// buffer, so the outline pass draws its edge) everywhere else.
	ALPHA = base.a;
	ALPHA_SCISSOR_THRESHOLD = 0.5;
#endif
}

void light() {
	float ndl = dot(NORMAL, LIGHT);
	float lit = smoothstep(-band_softness, band_softness, ndl);
	// The sun's shadow is a hard band too; lamps keep their soft falloff.
	float att = LIGHT_IS_DIRECTIONAL ? smoothstep(0.35, 0.65, ATTENUATION) : ATTENUATION;
	vec3 light = LIGHT_COLOR / PI * att;
	DIFFUSE_LIGHT += light * lit;
	// A soft rim on faces turned away from the camera, strongest where the light is behind.
	float facing = 1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0);
	float rim = smoothstep(0.55, 0.9, facing) * (1.0 - smoothstep(0.6, 0.9, normalize(mat3(INV_VIEW_MATRIX) * NORMAL).y));
	DIFFUSE_LIGHT += light * rim * rim_strength * (0.5 + 0.5 * clamp(-dot(LIGHT, VIEW), 0.0, 1.0));
}

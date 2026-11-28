// The dark outline of the anime look, drawn once over the whole view (outline.tscn, a child
// of the scene's camera): a line wherever the depth jumps (silhouettes) or the surface turns
// sharply (box edges, creases). The line is the colour under it, darkened, so it is warm
// brown by day and navy at night. It fades with distance so far scenery stays soft.
shader_type spatial;
render_mode unshaded, fog_disabled, depth_draw_never, depth_test_disabled, cull_disabled, shadows_disabled;

uniform sampler2D depth_texture : hint_depth_texture, filter_nearest;
uniform sampler2D normal_texture : hint_normal_roughness_texture, filter_nearest;
uniform sampler2D screen_texture : hint_screen_texture, filter_nearest;

uniform float width = 1.0;
uniform float darkness : hint_range(0.0, 1.0) = 0.3;
uniform float depth_threshold = 0.08;
uniform float normal_threshold = 0.4;
uniform float fade_start = 18.0;
uniform float fade_end = 45.0;

void vertex() {
	POSITION = vec4(VERTEX.xy, 1.0, 1.0);
}

float inverse_depth(vec2 uv, mat4 inv_projection) {
	float depth = texture(depth_texture, uv).r;
	vec4 view = inv_projection * vec4(uv * 2.0 - 1.0, depth, 1.0);
	return -view.w / view.z; // 1 / distance: linear across a flat surface on screen
}

vec3 view_normal(vec2 uv) {
	return texture(normal_texture, uv).xyz * 2.0 - 1.0;
}

void fragment() {
	vec2 px = width / VIEWPORT_SIZE;
	vec2 dx = vec2(px.x, 0.0);
	vec2 dy = vec2(0.0, px.y);
	float c = inverse_depth(SCREEN_UV, INV_PROJECTION_MATRIX);
	float l = inverse_depth(SCREEN_UV - dx, INV_PROJECTION_MATRIX);
	float r = inverse_depth(SCREEN_UV + dx, INV_PROJECTION_MATRIX);
	float u = inverse_depth(SCREEN_UV - dy, INV_PROJECTION_MATRIX);
	float d = inverse_depth(SCREEN_UV + dy, INV_PROJECTION_MATRIX);
	// On a flat surface 1/depth changes linearly, so its second difference is ~0;
	// a jump to something nearer or farther is an edge.
	float depth_edge = max(abs(l + r - 2.0 * c), abs(u + d - 2.0 * c)) / c;

	vec3 n = view_normal(SCREEN_UV);
	float turn = max(
		max(1.0 - dot(n, view_normal(SCREEN_UV + dx)), 1.0 - dot(n, view_normal(SCREEN_UV - dx))),
		max(1.0 - dot(n, view_normal(SCREEN_UV + dy)), 1.0 - dot(n, view_normal(SCREEN_UV - dy))));

	float edge = max(step(depth_threshold, depth_edge), step(normal_threshold, turn));
	float distance = 1.0 / max(c, 1e-4);
	edge *= 1.0 - smoothstep(fade_start, fade_end, distance);

	ALBEDO = texture(screen_texture, SCREEN_UV).rgb * darkness;
	ALPHA = edge;
}

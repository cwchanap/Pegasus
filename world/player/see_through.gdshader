// The player seen through whatever hides him: a faint, tinted copy of his sprite, drawn only
// where something nearer fills the depth buffer (a roof, a tree, a wall between him and the
// camera). It replaces the ghost Sprite3D's own material, so it billboards around Y and takes
// the texture itself (Player.Face keeps it in step with the real sprite).
shader_type spatial;
render_mode unshaded, depth_test_disabled, depth_draw_never, cull_disabled, fog_disabled, shadows_disabled;

uniform sampler2D sprite : source_color, filter_linear_mipmap;
uniform sampler2D depth_texture : hint_depth_texture, filter_nearest;
uniform vec4 tint : source_color = vec4(0.85, 0.92, 1.0, 1.0);
// How far his colours are pulled toward the tint, and how solid the copy is: enough to read
// as a figure on a pale roof or a dark wall, faint enough to say he is behind something.
uniform float tint_amount : hint_range(0.0, 1.0) = 0.2;
uniform float strength : hint_range(0.0, 1.0) = 0.85;
// How much nearer (metres) something has to be to count as in front of him, so his own
// pixels and the ground at his feet never hide the ghost from itself.
uniform float bias = 0.25;

void vertex() {
	MODELVIEW_MATRIX = VIEW_MATRIX * mat4(
		INV_VIEW_MATRIX[0],
		MODEL_MATRIX[1],
		vec4(normalize(cross(INV_VIEW_MATRIX[0].xyz, MODEL_MATRIX[1].xyz)), 0.0),
		MODEL_MATRIX[3]);
}

void fragment() {
	vec4 colour = texture(sprite, UV);
	float depth = texture(depth_texture, SCREEN_UV).r;
	vec4 view = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, depth, 1.0);
	float scene = -view.z / view.w; // distance to the nearest solid thing on this pixel
	float hidden = step(scene + bias, -VERTEX.z); // 1 where something solid is nearer than him
	ALBEDO = mix(colour.rgb, tint.rgb, tint_amount);
	ALPHA = colour.a * strength * hidden;
}

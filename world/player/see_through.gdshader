// The player seen through whatever hides him: a copy of his sprite with a warm rim, drawn only
// where something nearer fills the depth buffer (a roof, a tree, a wall between him and the
// camera). It is the Sprite3D's material overlay, so it billboards around Y and takes the
// texture itself (CharacterSprite keeps it in step with the real sprite), and keeps the node's
// scale, so it breathes, nods and flips with him.
shader_type spatial;
render_mode unshaded, depth_test_disabled, depth_draw_never, cull_disabled, fog_disabled, shadows_disabled;

uniform sampler2D sprite : source_color, filter_linear_mipmap, repeat_disable;
// Columns and rows of frames in the sprite (CharacterSprite's Hframes and Vframes). The rim
// looks a few texels around each pixel, and on the walk sheet the next cell is another pose.
uniform vec2 frames = vec2(1.0);
uniform sampler2D depth_texture : hint_depth_texture, filter_nearest;
// How solid the copy is. The rim is what finds him on a pale roof or a dark wall: orange, the
// colour of Warmth and of the lanterns, which neither the snow nor the night palette uses.
uniform float strength : hint_range(0.0, 1.0) = 1.0;
uniform vec4 rim_colour : source_color = vec4(1.0, 0.7, 0.25, 1.0);
uniform float rim_width = 8.0; // in sprite texels (about five screen pixels at the night camera)
// How much nearer (metres) something has to be to count as in front of him, so his own
// pixels and the ground at his feet never hide the copy from itself.
uniform float bias = 0.25;
// 1 shows the copy even where nothing hides him (Player.Reveal).
uniform float always : hint_range(0.0, 1.0) = 0.0;

void vertex() {
	MODELVIEW_MATRIX = VIEW_MATRIX * mat4(
		INV_VIEW_MATRIX[0] * length(MODEL_MATRIX[0].xyz),
		MODEL_MATRIX[1],
		vec4(normalize(cross(INV_VIEW_MATRIX[0].xyz, MODEL_MATRIX[1].xyz)), 0.0),
		MODEL_MATRIX[3]);
}

// Alpha of the sprite at uv, where beyond this pixel's own frame counts as empty.
float alpha_in(vec2 uv, vec2 cell) {
	return floor(uv * frames) == cell ? texture(sprite, uv).a : 0.0;
}

void fragment() {
	vec4 colour = texture(sprite, UV);
	vec2 d = rim_width / vec2(textureSize(sprite, 0));
	vec2 cell = floor(UV * frames);
	float around = max(
		max(alpha_in(UV + vec2(d.x, 0.0), cell), alpha_in(UV - vec2(d.x, 0.0), cell)),
		max(alpha_in(UV + vec2(0.0, d.y), cell), alpha_in(UV - vec2(0.0, d.y), cell)));
	float rim = smoothstep(0.0, 0.4, around) * (1.0 - colour.a);

	float depth = texture(depth_texture, SCREEN_UV).r;
	vec4 view = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, depth, 1.0);
	float scene = -view.z / view.w; // distance to the nearest solid thing on this pixel
	float hidden = step(scene + bias, -VERTEX.z); // 1 where something solid is nearer than him

	ALBEDO = mix(colour.rgb, rim_colour.rgb, rim);
	ALPHA = max(colour.a * strength, rim) * max(hidden, always);
}

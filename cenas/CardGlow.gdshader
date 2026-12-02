shader_type canvas_item;

uniform float progress : hint_range(0.0,1.0) = 0.0;

void fragment() {
	float axis = UV.x + 0.38 * UV.y;
	float distance_to_band = abs(axis - mix(-0.25, 1.64, progress));
	float band = 1.0 - smoothstep(0.01, 0.19, distance_to_band);
	vec2 edges = min(UV, 1.0 - UV);
	float frame = 1.0 - smoothstep(0.0, 0.035, min(edges.x, edges.y));
	float light_amount = band * 0.44 + frame * sin(progress * 3.14159) * 0.45;
	COLOR = vec4(1.0, 0.83, 0.48, light_amount);
}

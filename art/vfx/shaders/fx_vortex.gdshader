// Vortice espiral por ruido: bracos que giram e se fecham em direcao ao centro (convergencia e compressao).
shader_type canvas_item;
render_mode blend_add;
#include "res://art/vfx/shaders/fx_noise.gdshaderinc"

uniform vec4 core_color : source_color = vec4(1.0, 0.95, 0.65, 1.0);
uniform vec4 edge_color : source_color = vec4(1.0, 0.45, 0.1, 1.0);
uniform float intensity = 1.0;
uniform float spin = 3.0;
uniform float arms = 3.0;
uniform float twist = 5.0;
uniform float time = 0.0;
uniform float seed = 0.0;
uniform float cap = 0.85;

void fragment() {
	vec2 p = (UV - 0.5) * 2.0;
	float r = length(p);
	float ang = atan(p.y, p.x) + r * twist - time * spin;
	float arm = 0.5 + 0.5 * sin(ang * arms);
	float n = fx_fbm(vec2(ang * 1.3 + seed, r * 3.5 - time * 1.8));
	float streak = smoothstep(0.35, 0.95, arm * 0.65 + n * 0.55);
	float body = streak * smoothstep(1.0, 0.45, r) * smoothstep(0.0, 0.12, r);
	float center = smoothstep(0.42, 0.0, r);
	vec3 col = mix(edge_color.rgb, core_color.rgb, clamp(1.0 - r * 1.2 + n * 0.3, 0.0, 1.0));
	COLOR = vec4(col, clamp((body * 0.85 + center * 0.5) * intensity, 0.0, cap));
}

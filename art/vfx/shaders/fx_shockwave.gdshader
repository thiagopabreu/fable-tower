// Anel de pressao: borda externa fina e cauda interna suave, quebrado por ruido angular. Aditivo.
shader_type canvas_item;
render_mode blend_add;
#include "res://art/vfx/shaders/fx_noise.gdshaderinc"

uniform vec4 core_color : source_color = vec4(1.0, 0.95, 0.65, 1.0);
uniform vec4 edge_color : source_color = vec4(1.0, 0.45, 0.1, 1.0);
uniform float progress = 0.0;
uniform float thickness = 0.14;
uniform float intensity = 1.0;
uniform float time = 0.0;
uniform float seed = 0.0;
uniform float cap = 0.85;

void fragment() {
	vec2 p = (UV - 0.5) * 2.0;
	float r = length(p);
	float a = atan(p.y, p.x);
	float radius = progress * 0.9 + 0.05;
	float n = fx_noise(vec2(cos(a), sin(a)) * 3.0 + vec2(seed, time * 2.0)) - 0.5;
	float d = r - radius + n * 0.06;
	float w = d > 0.0 ? thickness * 0.45 : thickness * 1.6;
	float ring = exp(-(d / w) * (d / w));
	float fade = pow(1.0 - progress, 1.6) * smoothstep(1.0, 0.85, r);
	vec3 col = mix(edge_color.rgb, core_color.rgb, ring * ring);
	COLOR = vec4(col, clamp(ring * fade * intensity, 0.0, cap));
}

// Bloom falso: nucleo incandescente e borda dissipada com contorno que oscila por ruido. Soma luz (aditivo).
// Papel: corpo luminoso da magia (nucleo de compressao, cabeca em voo, flash, brilho residual no chao).
shader_type canvas_item;
render_mode blend_add;
#include "res://art/vfx/shaders/fx_noise.gdshaderinc"

uniform vec4 core_color : source_color = vec4(1.0, 0.95, 0.65, 1.0);
uniform vec4 edge_color : source_color = vec4(1.0, 0.45, 0.1, 1.0);
uniform float intensity = 1.0;
uniform float core_size = 0.3;
uniform float falloff = 2.0;
uniform float flicker = 0.25;
uniform float time = 0.0;
uniform float seed = 0.0;
uniform float cap = 0.85;

void fragment() {
	vec2 p = (UV - 0.5) * 2.0;
	float r = length(p);
	float a = atan(p.y, p.x);
	float n = fx_fbm(vec2(cos(a), sin(a)) * 1.6 + vec2(seed, time * 1.3)) - 0.5;
	float re = r * (1.0 + flicker * n * 1.8);
	float halo = pow(clamp(1.0 - re, 0.0, 1.0), falloff);
	float core = smoothstep(core_size, 0.0, re);
	vec3 col = mix(edge_color.rgb, core_color.rgb, clamp(core * 1.2 + halo * 0.25, 0.0, 1.0));
	COLOR = vec4(col, clamp((halo * 0.75 + core) * intensity, 0.0, cap));
}

// Fumaca que dissolve por ruido, com brasa na borda de dissolucao (dissipacao). Mistura normal, nao aditiva.
shader_type canvas_item;
#include "res://art/vfx/shaders/fx_noise.gdshaderinc"

uniform vec4 rim_color : source_color = vec4(1.0, 0.55, 0.15, 1.0);
uniform vec4 smoke_color : source_color = vec4(0.23, 0.16, 0.18, 1.0);
uniform float progress = 0.0;
uniform float intensity = 0.8;
uniform float time = 0.0;
uniform float seed = 0.0;

void fragment() {
	vec2 p = (UV - 0.5) * 2.0;
	float r = length(p);
	float n = fx_fbm(p * 2.2 + vec2(seed, -time * 0.8));
	float shape = smoothstep(0.95, 0.15, r + (n - 0.5) * 0.45) * smoothstep(1.0, 0.8, r);
	float v = shape - progress * 1.1;
	float a = smoothstep(0.0, 0.12, v);
	float rim = smoothstep(0.18, 0.0, v) * a;
	COLOR = vec4(mix(smoke_color.rgb, rim_color.rgb, rim), a * intensity);
}

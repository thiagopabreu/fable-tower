// Distorcao de calor: desloca a imagem ja desenhada (hint_screen_texture) so dentro de um retangulo pequeno.
// Sem BackBufferCopy: em gl_compatibility o modo Rect deixou regioes pretas.
shader_type canvas_item;
#include "res://art/vfx/shaders/fx_noise.gdshaderinc"

uniform sampler2D screen_texture : hint_screen_texture, repeat_disable, filter_linear;
uniform float strength = 3.0;
uniform float amount = 1.0;
uniform float time = 0.0;
uniform float seed = 0.0;

void fragment() {
	vec2 p = (UV - 0.5) * 2.0;
	float r = length(p);
	float mask = smoothstep(1.0, 0.35, r) * amount;
	vec2 n = vec2(fx_noise(p * 3.5 + vec2(seed, time * 4.0)), fx_noise(p * 3.5 + vec2(31.4 + seed, time * 4.0))) - 0.5;
	vec2 ripple = normalize(p + vec2(1e-4)) * sin(r * 14.0 - time * 16.0) * 0.35;
	vec2 offset = (n * 2.0 + ripple) * strength * mask * SCREEN_PIXEL_SIZE;
	COLOR = vec4(textureLod(screen_texture, SCREEN_UV + offset, 0.0).rgb, mask);
}

// Rastro de energia fluido para Line2D (UV.x = idade, 0 na cabeca; UV.y = largura). Dissolve por ruido. Aditivo.
shader_type canvas_item;
render_mode blend_add;
#include "res://art/vfx/shaders/fx_noise.gdshaderinc"

uniform vec4 core_color : source_color = vec4(1.0, 0.95, 0.65, 1.0);
uniform vec4 edge_color : source_color = vec4(1.0, 0.45, 0.1, 1.0);
uniform float intensity = 1.0;
uniform float dissolve = 0.0;
uniform float time = 0.0;
uniform float seed = 0.0;
uniform float cap = 0.85;
// Modo nitido (disparos fisicos): miolo e borda de largura fixa, sem gradiente nem ruido; core_frac e a fracao do miolo na largura.
uniform float crisp = 0.0;
uniform float core_frac = 0.5;

void fragment() {
	float age = UV.x;
	float across = abs(UV.y - 0.5) * 2.0;
	float n = fx_fbm(vec2(age * 5.0 - time * 4.0, UV.y * 2.5 + seed));
	float body = 1.0 - smoothstep(0.0, 1.0, across);
	float v = (1.0 - age) * (1.0 - dissolve) + (n - 0.5) * 0.9 - 0.12;
	float visible = smoothstep(0.0, 0.25, v);
	float core = pow(body, 3.0) * (1.0 - age);
	vec3 col = mix(edge_color.rgb, core_color.rgb, clamp(core * 1.4, 0.0, 1.0));
	COLOR = vec4(col, clamp(visible * (body * 0.7 + core * 0.6) * intensity, 0.0, cap));
	if (crisp > 0.5) {
		COLOR = vec4(across <= core_frac ? core_color.rgb : edge_color.rgb, clamp((1.0 - age * age) * intensity, 0.0, cap));
	}
}

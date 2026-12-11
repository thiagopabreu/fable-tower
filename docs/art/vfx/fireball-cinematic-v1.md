# Bola de Fogo, VFX cinematográfico v1 (experimental)

> **Status (2026-12-11):** regime experimental; linguagem a revalidar no piloto 2D ilustrativo ([AD-002](../ART_DECISIONS.md#ad-002--técnica-de-renderização-2d-estilizado-e-ilustrativo)). Limites de AD-001 seguem vigentes.

Estado: prova de conceito na branch `feature/fireball-cinematic-vfx`, pedida pelo Game Director. **v2 (2026-12-09):** ajustes das revisões do Artist e do Animator aplicados, teto aditivo de 0,60 aprovado (emenda A11 em [VISUAL_STANDARDS](../VISUAL_STANDARDS.md)). Não substitui o VFX em pixel art (`fireball-concept-v1.md`): as camadas novas somam por cima. ADR: [ADR-FX](../../architecture/decisions/ADR-FX-layer-composition.md).

Direção: pixel art nos personagens, renderização moderna na magia. Núcleo incandescente contra bordas dissipadas, camadas múltiplas, movimento orgânico por ruído, partículas de tamanho, forma, velocidade e vida variados, rastros curvos, luz que ilumina chão e criaturas por um instante. Cada camada tem um papel declarado no campo `role` de `art/vfx/fireball/fireball.fx.json`.

Tempos em ms desde o início do clipe do conjurador (soltura em 480, impacto de simulação em ~783). Tudo ancorado nos eventos da simulação.

## Camadas por fase

| Fase (janela) | Camada | Tipo | Papel |
| --- | --- | --- | --- |
| Convergência 80-330 | `conv-vortex` | vórtice (raio 26 para 9 px, ease out cubic) | mana em espiral entrando na mão |
| | `conv-sparks` | 12 partículas atraídas para dentro | atração discreta, variedade de escala |
| | `conv-light` | luz, sobe até 0,35 | primeiro aviso no chão e nas criaturas |
| Compressão 330-480 | `comp-vortex` | vórtice fechando e girando mais rápido | pressão |
| | `comp-core` | brilho que pulsa 2x, flicker 0,2 (ease in expo) | ponto de maior contraste: núcleo quente, borda dissipada |
| | `comp-inhale`, `comp-peak` | luz: queda breve e pico de 0,7 em 470-480 | antecipação (a luz cai antes de estourar) |
| Liberação 480-560 | `rel-flash` | flash de 1 quadro | marca a soltura (0,5x em ReducedMotion) |
| | `rel-shock`, `rel-burst` | onda curta, 8 fagulhas radiais | descarga de energia |
| | `rel-light` | pulso de luz 0,8 para 0,6, 80 ms, queda exponencial (x0,5 em ReducedMotion) | chão e criaturas piscam e assentam |
| Trajetória 480-780 | `fly-core` | brilho na cabeça (44 px, núcleo 0,38) | corpo luminoso sobre o sprite de pixel |
| | `fly-trail` | rastro curvo até 72 px, largura 16, dissolução por ruído | velocidade e volume (sobre o rastro de pixel existente) |
| | `fly-light` | luz 0,6 a 0,7 acompanha a cabeça | aquece o chão no caminho |
| | `fly-distort` | distorção de calor atrás da cabeça | calor e ar deslocado |
| Impacto 780-900 | `imp-flash` | flash de 50 ms, 36 px, intensidade 0,6, cor de núcleo, deslocado 10 px para o conjurador | quadro do golpe, longe do capuz e do rosto; o hitstop não o congela |
| | `imp-core` | brilho em expansão (até 52 px, intensidade 0,65, núcleo 0,18, falloff 2,6) | volume da explosão (segue a escala de flash em ReducedMotion) |
| | `imp-shock` | anel de pressão no plano do chão (em ReducedMotion: um quadro estático e fraco) | poder e área |
| | `imp-distort` | distorção de 150 ms | rajada de calor |
| | `imp-sparks`, `imp-embers` | 10 fagulhas + 6 brasas, vidas e formas distintas | detalhe cinético |
| | `imp-light` | pulso de luz 0,8 para 0,45, raio 110 (x0,5 em ReducedMotion) | ilumina alvo e chão |
| Dissipação 900-1140 | `dis-smoke`, `dis-embers` | fumaça por dissolução com brasa na borda (240 ms), 5 brasas subindo | a energia esfria e se dispersa |
| | `dis-light`, `dis-floor` | decaimento da luz de 0,45 a 0 (continua o fim da luz de impacto, sem novo pico, 240 ms), brilho residual no chão | chão queimado esfriando |
| Cancelada / dissipada | `cancel-*`, `dissipated-*` | puff e luz de 70-80 ms | versão curta, sem tremor |

Easing: cúbico e exponencial (`ease_out_cubic`, `ease_in_expo`, `ease_out_expo`, ...), todos de 0 a 1 e monotônicos.

## Apresentação

- Hitstop emulado: o tempo local das camadas de impacto fica parado no pico por 33 ms (a partir de 30 ms). O flash branco não congela. O tint do HitFlash do alvo se estende por esses 33 ms (só cor; o sprite e a simulação seguem). O relógio da Arena não é tocado.
- Tremor: começa no fim do hitstop (congela, depois treme). Pixels nativos inteiros (1,25 px locais), passos 2, 1, 1, 0 em 90 ms, direção determinística por Id do projétil. Desloca a Arena e compensa as barras exatamente (sem jitter). Cancelamento e dissipação não tremem.
- ReducedMotion (portão único em `FxPresentation`): sem tremor, hitstop, distorção, partículas, onda de soltura nem animação do vórtice; flash e `imp-core` a 0,5x; luzes de soltura e de impacto a 0,5x e sem pulso; teto global 0,45; mantém um anel de impacto estático e fraco, de um quadro.
- Luz: dois `PointLight2D` por fireball, um no chão (energia cheia) e um nas criaturas (no máximo 50% da energia do chão), em âmbar pouco saturado `#FFC890`.

## Limites

| Item | Limite |
| --- | --- |
| Alfa aditivo das camadas de render moderno | 0,60 (aprovado em 2026-12-09; o pixel art segue em 0,30) |
| Flash | 0,75, só no primeiro quadro; depois 0,60 |
| ReducedMotion | teto global 0,45 |
| Fireballs simultâneos | 3 (o excedente fica só com o pixel art) |
| Luz por fireball | 2 `PointLight2D` (chão, energia cheia; criaturas, até 50%), Add, sem sombra, máscaras 4 e 8 |
| Partículas simultâneas por fireball | 24 (pico real do perfil: 21) |
| Distorção | 1 global, quadrado ≤ 160 px |
| Degradação | distorção, depois partículas, depois luz |

Barras de vida ficam sempre acima de tudo e sem luz (`BarsLayer` por último na Arena). Branco puro só no flash de soltura (1 quadro), nunca sobre o alvo.

## O que é experimental

- Teto aditivo de 0,60 (flash 0,75, ReducedMotion 0,45) para as camadas novas: decisão do Game Director de 2026-12-09, ainda em regime experimental na branch.
- Luz 2D sobre o chão e as criaturas, com máscaras separadas.
- Distorção por `hint_screen_texture` sem `BackBufferCopy` (o modo Rect falhou no Compatibility 4.7.2).
- Tremor por deslocamento da Arena com compensação das barras.

## Sobreposição da cabeça com o alvo (~650 ms)

Investigado: não é erro de enquadramento nem de `HeadPosition`. Aos 650 ms o progresso linear é 0,56 (0,53 com o slow-in) e a distância de chão entre conjurador e alvo é de só 66 px locais, enquanto a silhueta do alvo mede 80x80 px; a cabeça, na altura do tronco, já está dentro dessa caixa. É geometria: alvo adjacente e sprite grande. Nada foi alterado na simulação nem no `HeadPosition`; o brilho novo da cabeça e o flash deslocado para o conjurador evitam cobrir o rosto.

## Evidência e custo

Capturas em `art-dev/vfx/fireball/previews/cinematic-v2/` (a v1 em `cinematic-v1/` fica como comparação): `f0200`, `f0330`, `f0450`, `f0480`, `f0520`, `f0650`, `f0780`, `f0830`, `f0900`, `f1050` (nativo e `-x4`), `reduced-f0830` e `contact-sheet.png` (ordem cronológica; o último quadro é o ReducedMotion). Gerado por:

`godot --path . --fixed-fps 60 --disable-vsync --resolution 1280x720 res://tests/FireballCapture.tscn -- DIR cinematic`

Custo medido (RTX 3060 Ti, 1280x720, `gl_compatibility`, 65 quadros da conjuração, ver `cost.txt`): média de 4,79 ms por quadro com o FX contra 3,57 ms com a camada oculta (cerca de +1,2 ms), p95 8,8 ms, máximo 14,7 ms; chamadas de desenho 392 contra 389. Em uma só GPU; em hardware mais fraco o custo de preenchimento deve ser medido.

Desvio de matiz da criatura pela luz (mesmo instante com e sem luz, 780/830/900 ms, pixels roxos da criatura): média 4,5 graus, p95 11,9, máximo 19,7. O limite de 15 graus vale para o conjunto; poucos pixels de baixa saturação passam dele.

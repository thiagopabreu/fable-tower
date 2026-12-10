# ADR-FX — Camada de FX por composição + perfil de elemento em JSON

- Data: 2026-12-09
- Status: PROPOSED — prova de conceito na branch `feature/fireball-cinematic-vfx`; depende de aprovação do Game Director e de revisão independente.
- Escopo: apresentação (VFX). Nenhuma regra de combate, atributo, balanceamento, tempo de simulação, sprite ou `animation.json` de personagem é alterado.

## Contexto

O Game Director pediu um visual híbrido "pixel art cinematográfico / HD-2D" para a Bola de Fogo do Mago de Fogo: personagens seguem em pixel art, a magia usa renderização moderna (brilho, luz, trilhas fluidas, distorção, partículas). O renderer do projeto é `gl_compatibility` e não deve mudar. A apresentação existente (`FireballVfx`) já desenha, em pixel art, a carga, o voo e o impacto a partir dos eventos da simulação, com teto aditivo de 0,30.

## Decisão

1. **Composição, não herança.** `FireballFx` (composição do fogo) recebe ganchos de `FireballVfx` (`OnCharge`, `OnRelease`, `OnImpact`, `OnCancel`, `OnDissipated`) e mantém um pool de até 3 `FxLayerHost`. Cada host aplica o perfil a camadas finas (`FxGlowLayer`, `FxVortexLayer`, `FxShockwaveLayer`, `FxSmokeLayer`, `FxTrailLayer`, `FxBurstLayer`, `FxLightLayer`, `FxDistortionLayer`). A lógica de eventos continua só em `FireballVfx`; o desenho de pixel art não foi alterado.
2. **Perfil de elemento em JSON** (`fable-tower/element-vfx@1`, `art/vfx/fireball/fireball.fx.json`): paleta, limites e camadas. Cada camada declara `kind`, `phase`, `anchor` (`caster_clip_start`, `release`, `impact`, `cancel`, `dissipate`), `at` (mão, cabeça, alvo), `start_ms`, `dur_ms`, `curve`, `reduced_motion` (`off|reduced|keep`), `params` e um `role` obrigatório (o papel da camada). O parser valida valores, janelas por fase, tetos fixos e a concorrência de partículas/distorção.
3. **Núcleo puro e testável**, sem nós: `FxTimeline` (easing e avaliação), `FxPresentation` (tremor, hitstop emulado, flash e o único portão do ReducedMotion), `FxBudget` (degradação), `FxProfile` (parse e validação).
4. **Âncoras nos eventos da simulação**, nunca em relógio próprio: o instante de cada camada é `relógio da Arena − início do evento`. `anchors_ms` do perfil é conferido contra `fireball.vfx.json` ao ligar o FX (`FireballVfx.AttachFx`).
5. **Gelo ou raio** = novo JSON + um `*Fx.cs` pequeno que mapeie os eventos do elemento para `FxLayerHost`. Os tipos de camada e o núcleo são reaproveitados.

## Renderização (gl_compatibility)

- Bloom falso: sprites com shader `blend_add` e `smoothstep` (sem `WorldEnvironment`).
- Luz: dois `PointLight2D` (Add, sem sombra) por conjuração: o do chão usa a máscara 4 e o das criaturas a máscara 8, com no máximo 50% da energia. O chão usa a máscara 4 e a Arena a 8, então HUD, barras, camada aditiva e camada de FX ficam fora. Sem `CanvasModulate`.
- Ordem na Arena: Ground, `_Draw`, `AdditiveLayer`, `FxLayer`, `BarsLayer` (barras sempre por último, sem luz).
- Distorção: `hint_screen_texture` em um quadrado de no máximo 160 px, no máximo 1 no jogo. O `BackBufferCopy` em modo Rect deixou regiões pretas no 4.7.2 Compatibility (também testado em Viewport); a distorção usa a cópia automática da tela, só enquanto está visível.
- Pré-aquecimento: nos 3 primeiros quadros as camadas são desenhadas com opacidade desprezível para compilar shaders e a variante iluminada do canvas.
- Tremor: desloca a posição da Arena (chão, criaturas, efeitos) e compensa `BarsLayer`; pixels nativos inteiros, passos 2-1-1-0, começa no fim do hitstop, determinístico por Id do projétil. Hitstop (33 ms): o tempo local das camadas de impacto, exceto o flash, fica parado no pico, e o tint do HitFlash do alvo se estende pelo mesmo tempo. Nada pausa a simulação nem o relógio da Arena.

## Exceção ao teto aditivo (aprovada, experimental)

As camadas de pixel art mantêm o teto 0,30 (`FireballParams.AdditiveCap`). As camadas cinematográficas têm teto próprio, aprovado pelo Game Director em 2026-12-09: `limits.additive_cap` 0,60, `limits.flash_cap` 0,75 só no primeiro quadro do flash e `limits.reduced_cap` 0,45 em ReducedMotion. Os tetos são impostos no shader de cada camada (`FxPresentation.Cap`) e validados no parse (máximos fixos no código).

## Orçamento

Por fireball: 2 `PointLight2D` (chão e criaturas, esta com no máximo 50% da energia), 1 vórtice, no máximo 24 partículas simultâneas. Global: no máximo 3 fireballs e 1 distorção (retângulo ≤ 160×160). Ordem de degradação: distorção, partículas, luz (a luz só some junto com o fireball excedente, que fica só com o pixel art).

## Alternativas consideradas

- `WorldEnvironment` com glow: exigiria Forward+/Mobile; mudaria `project.godot`.
- Reescrever `FireballVfx`: risco para o comportamento validado; os ganchos preservam-no.
- Interface por tipo de camada ou herança por elemento: abstração prematura; uma base abstrata mínima de componente basta.
- Hitstop pausando a simulação ou o relógio: desincronizaria `CreatureAnimationPlayback` e viola o contrato de simulação.

## Consequências

- Mais nós por fireball (pré-criados e reutilizados) e um custo de quadro mensurável (ver `docs/art/vfx/fireball-cinematic-v1.md`).
- Limitação: com mais de 3 fireballs simultâneos o excedente perde a camada cinematográfica.
- A luz iluminará também os sprites de pixel art desenhados na Arena (cabeça, brilho), por serem desenhados no mesmo item de canvas da Arena.
- Pendências: revisão independente e generalização para outros elementos.

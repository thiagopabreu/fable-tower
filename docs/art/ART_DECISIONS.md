# Decisões de Arte

Registro das decisões de arte aprovadas pelo Game Director. As decisões de jogabilidade ficam em [design-decisions.md](../game-design/design-decisions.md).

## AD-001 — Teto aditivo de 0,60 para magia de render moderno

- **Data:** 2026-12-09
- **Status:** Aprovada pelo Game Director
- **Contexto:** a prova de conceito da Bola de Fogo cinematográfica, híbrida entre pixel art e HD-2D ([fireball-cinematic-v1.md](vfx/fireball-cinematic-v1.md)), precisa de brilho emissivo e bloom. A regra A11 limitava toda camada aditiva a 0,30.
- **Decisão:**
  - As camadas de magia com render moderno (glow, luz, shaders) podem usar teto aditivo de **0,60**.
  - Um flash pode chegar a **0,75** por no máximo 1 quadro.
  - Com ReducedMotion, o teto global é **0,45**.
  - A luz sobre as criaturas fica em até 50% da energia que cai no chão.
  - Branco puro só aparece por 1 quadro e nunca sobre o rosto do alvo.
  - As camadas de pixel art continuam com teto de **0,30**.
- **Aceite registrado:** o desvio de matiz do alvo sob a luz tem média de 4,5°, p95 de 11,9° e máximo de 19,7°, este último em pixels de baixa saturação. O Game Director aceitou esses valores.
- **Referências:**
  - [VISUAL_STANDARDS.md, emenda à regra A11](VISUAL_STANDARDS.md#emenda-à-regra-a11-teto-aditivo-magia-de-render-moderno)
  - `art/vfx/fireball/fireball.fx.json`, chaves `limits.additive_cap`, `limits.flash_cap` e `limits.reduced_cap`

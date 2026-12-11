# Mira do Disparo do Caçador: timing e movimento v1

> **Status (2026-12-11):** regime experimental; linguagem a revalidar no piloto 2D ilustrativo ([AD-002](../ART_DECISIONS.md#ad-002--técnica-de-renderização-2d-estilizado-e-ilustrativo)). Limites de AD-001 seguem vigentes.

Autor: Animator. Registrado pelo Orchestrator. A forma e a paleta estão em [hunter-aim-concept-v1.md](hunter-aim-concept-v1.md). Tempos em ms a 60 fps. `s` é a escala relativa ao raio de repouso R da forma. T = T_voo (300 ms, lido do projétil).

## Premissas
- Uma forma no chão escala x e y com o encurtamento da perspectiva (y ≈ 0,5·x).
- O raio externo máximo é metade do passo até a célula vizinha, para não cobrir o alvo ao lado.
- Lock (33 ms) e latch (50 ms) são fixos. O tracking ocupa o restante de T. Com T < 150 ms, o tracking é omitido.

## Timeline

| Fase | Janela | Movimento |
| --- | --- | --- |
| Lock | t0 → t0+33 | Q0: aparece com α cheio, s 1,25 e núcleo mais claro. Q1: undershoot para 0,90. Q2: assenta em 1,0. |
| Tracking | t0+33 → T−50 | s = 1 − 0,35·p̂, com p̂ = (p(u) − p(0,11)) / (1 − p(0,11)) e p(u) = u + 1,2·u·(1−u)². Fecha rápido no começo e se arrasta no fim. |
| Latch | T−50 → T | s ~0,65 → 0,52, ease-in. Em T−33 há um degrau de α +0,1 e traço +1 px. A mira fecha antes da flecha e não a esconde. |
| Impacto | T → T+20 | Em T, pop para s 0,70, α 1 e núcleo branco por 1 quadro. Em T+17, s 0,80 e α 0,8. |
| Hitstop | T+20 → T+53 | Congela na pose de maior expansão. |
| Dissipação | T+53 → ~T+153 | s 0,80 → 1,05 (ease_out_quad) e α 0,8 → 0. Se o alvo morreu no impacto, dura ~66 ms. |

- A mira não tem tremor próprio; o tremor é da câmera.
- Segue o alvo com 1 quadro de atraso (follow-through).
- Rotação opcional de até 30°, proporcional a p̂, terminando no latch. Nunca gira em loop.

## Presa perdida (dissipação do disparo)
- O latch só acontece se o alvo estiver vivo em T−50.
- Se a perda for conhecida em tL < T: congela 1 quadro, abre s → s+0,25 em 100 ms (ease-out), α → 0 em ~117 ms, cor dessaturada. Sem flash, pop, hitstop ou tremor. Fica no último ponto conhecido do chão.
- Se a perda só for conhecida em T: mantém s ≈ 0,65 sem latch e abre em T.

## Antecipação
Sem mira antes de t0. O alvo pode mudar até a soltura, e o anel de "pendente" no atirador já cobre a antecipação.

## Simultaneidade
- **Mesmo alvo:** uma instância de mira por alvo, com contagem de referências.
  - O tempo segue o disparo com menor tempo restante. Cada disparo extra faz um re-lock de 2 quadros (+12% de escala e α) e soma uma marca de contagem.
  - Impacto que não é o último: mini-pop 0,52 → 0,65 → 0,52 em 50 ms.
  - Impactos com menos de 33 ms de diferença se fundem num pop de 1,15×.
- **3 ou mais alvos:** a mira nunca atrasa o t0.
  - Só as 3 mais recentes de cada janela de 50 ms recebem overshoot; a partir da quarta, fade de 1 quadro.
  - O degrau do latch vai só para o impacto mais próximo; as outras ficam com α 0,8.
  - No máximo 2 reações de impacto em escala cheia a cada 100 ms; as demais a 0,6×.
  - A mira com impacto mais próximo é desenhada por cima.

## ReducedMotion
- Mantém só o acompanhamento de posição.
- Lock em s fixo 0,75 e α 0,7 (corte ou fade de 2 quadros).
- Latch: degrau de α 0,7 → 0,9 em T−33.
- Impacto e perda: fade de 100 ms, sem expansão. A perda também dessatura.
- α ≤ 0,9.

## Diferença em relação a uma "UI de mira"
A mira nasce da soltura, converge puxada pela distância restante da flecha, trava, reage ao acerto (pop e congelamento no hitstop) e morre com o disparo. Não tem idle nem loop. Fica no plano do chão e acompanha o alvo com peso.

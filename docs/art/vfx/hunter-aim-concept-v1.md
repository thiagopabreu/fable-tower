# Mira do Disparo do Caçador: conceito v1 (Marca de Garra)

> **Status (2026-12-11):** regime experimental; linguagem a revalidar no piloto 2D ilustrativo ([AD-002](../ART_DECISIONS.md#ad-002--técnica-de-renderização-2d-estilizado-e-ilustrativo)). Limites de AD-001 seguem vigentes.

Status: conceito **aceito para implementação** pelo Orchestrator. A aprovação final fica com o Game Director, após
validação no jogo. Quando aprovado, substitui a seção "Mira (gameplay, mantida)" de
[archer-shots-concept-v1.md](archer-shots-concept-v1.md). O timing vem de
[hunter-aim-timing-v1.md](hunter-aim-timing-v1.md) (Animator) e está traduzido na seção 4.
Perfil de referência: [hunter-shot.fx.json](../../../art/vfx/hunter-shot/hunter-shot.fx.json). Escala local: 1 px nativo = 1,25 px.

## 1. Conceito

**A presa é marcada no chão, não no ar.** Em t0, três rasgos de garra aparecem no piso sob o alvo, como se o
predador tivesse dado o bote antes da flecha. Durante o voo, os rasgos "farejam" a presa: as garras externas se fecham
devagar, e o rasgo central esquenta e aponta para o atirador. No impacto, a flecha rasga o rasgo central na direção do
disparo e a meia-lua de pressão (`imp-arc`) nasce dele. Depois, a poeira entra no corte e a marca some.
Por que no chão: (a) não cobre a silhueta nem o rosto, porque o sprite fica **por cima** da marca e só as pontas das
garras aparecem além dos pés; (b) as barras de vida ficam livres por construção; (c) vários disparos viram marcas
pequenas no plano do piso, em vez de anéis competindo no ar; (d) é diegética, um gesto de caça e não UI.
Por que garras e não um anel no chão: os tiles já têm ornamentos circulares e rosas-dos-ventos em ocre e creme
(veja as capturas v2). Um anel ou uma cruz no piso se confundiria com eles. Rasgos diagonais, escuros e assimétricos
não existem no tabuleiro.

## 2. Forma e geometria

**Chão (principal).** São três rasgos paralelos em leque leve (±6°), desenhados sobre os eixos isométricos 2:1, de
modo que cada rasgo seja uma linha de pixel limpa. O eixo escolhido é o eixo iso mais **perpendicular** à projeção de
`v` no chão: assim a flecha cruza as garras. Cada rasgo afina nas pontas, com 2 px nativos no centro e 1 px nas
extremidades. O rasgo central é 20% mais longo que os externos. O centro da marca fica na âncora da célula do alvo
(sobre a sombra elíptica), com deslocamento de 2 px nativos para o lado do atirador.
- Extensão total da marca, em px nativos: S 32×16, M 40×20 ou L 48×24 (aspecto 0,47, igual ao losango 144×68).
- Escala com o alvo por **classe discreta**, nunca por escala contínua, para preservar a grade: largura opaca da
  silhueta < 28 px nativos → S; de 28 a 44 → M; > 44 → L. Teto absoluto de 60 px locais, ou 42% da célula: a marca
  nunca invade a célula vizinha.
- Desenho: **sprites de pixel art autorados** (strip por classe × 2 eixos; o espelho horizontal cobre os outros dois),
  posição presa à grade de 1,25 px. Sem rotação livre e sem filtro.

**Corpo (secundário, só no travamento).** O `tick` é formado por dois traços curtos de 1 px nativo e 4 px de
comprimento, em "V" aberto para o atirador, colados à borda da silhueta do lado do atirador, à altura de contato
(`contact_lift` 0,3). Ocupa no máximo 6×6 px nativos, fica fora do contorno e nunca chega ao terço superior do sprite
(rosto ou capuz). Existe porque o alvo pode estar atrás de outra criatura, que encobre a marca no chão.

## 3. Paleta e hierarquia

Todas as camadas da mira usam **blend normal, sem aditivo e sem glow**, por isso não consomem o teto de 0,60.

| Nome | Hex | Uso |
| --- | --- | --- |
| `gash` | `#2E2430` | Corpo do rasgo (alfa 0,65). É o mesmo tom do contorno global. |
| `grit` | `#5C4B4D` | Borda inferior de 1 px do rasgo (profundidade do corte). |
| `lip` | `#E8DCC4` | Lábio iluminado de 1 px no lado superior-esquerdo (luz global), com alfa de 0,70 a 1,0. |
| `hot` | `#F4D8AB` | Lábio do rasgo central na convergência e no impacto. |
| `raw` | `#A0643C` | Pixel interno de 1 px no fundo de cada rasgo (terra crua): calor sem amarelo. |
| `dust` | `#94795D` | Preenchimento na dissipação. |

Ficam proibidos na mira: `#FFD36A` e `#EFD486` (família UI e ornamento), vermelhos (a vida inimiga é `#FF655E`)
e branco puro.
Hierarquia: a mira vence **por contraste de valor em área pequena** (linhas claras de 1 px sobre um corte escuro),
no plano do chão e desde t0, quando a flecha ainda está no atirador. O impacto vence **por luminosidade e massa**
(flash aditivo e `imp-burst` na altura do peito). Planos, áreas e modos de blend diferentes impedem que os dois
compitam. No impacto, a mira cede: o único pico dela dura 2 quadros e depois escurece.

## 4. Fases: tradução do timing do Animator

Regra de tradução: a escala `s` do Animator **não escala nada**. `s` só define o deslocamento inteiro dos dois rasgos
externos ao longo do eixo iso perpendicular: `dx = floor(rest_dx·min(s, 1,0) + 0,5)`, `dy = (dx + 1) // 2`, com o externo
"próximo" (lado do atirador) em −(dx, dy) e o "distante" em +(dx, dy). O central e o X ficam sempre em (0, 0).
`rest_dx`: S 7, M 10, L 12.
**Clamp `s ≤ 1,0`** (aprovado): mantém a marca montada dentro da caixa nominal e do teto de 42% da célula (48 px
nativos). Por isso, as aberturas com s > 1 (dissipação até 1,05, re-lock ×1,12 e presa perdida s+0,25) **não
deslocam** os externos além do repouso: a abertura é feita só por pontilhado e alfa. O α do Animator vira `modulate` em passos; degraus de brilho viram troca de variante.

| Fase | Janela | Partes e deslocamento |
| --- | --- | --- |
| Lock | t0 → t0+33 (2 quadros) | Q0: `outer`@próximo + `central_over` (central mais longo e quente = overshoot), s 1,0. Q1: entra `outer`@distante, `central` normal, s 0,9 (undershoot). Em t0+33: s 1,0. |
| Tracking | t0+33 → T−50 | `outer` ×2 + `central`; s = 1 − 0,35·p̂ (curva p̂ da flecha). Com p̂ rápido no início, os passos de 1 px se concentram no começo. Omitido se T < 150. |
| Latch | T−50 → T | s 0,65 → 0,52 (ease-in). Em **T−33**, `central` → `central_hot` (lip quente + 1 px de traço = degrau de brilho). Só se o alvo estiver vivo em T−50. |
| Impacto | T, T+17 | Em T, `central_rip` (o central se abre ao longo de `v`), s 0,70, α 1. Em T+17, s 0,80, α 0,8. Sem branco: o "núcleo branco" vira o lip `hot`. |
| Hitstop | T+20 → T+53 | Pose de T+17 congelada (se o hitstop global existir; se não, a dissipação começa em T+33). |
| Dissipação | T+53 → T+153 | `outer_desat` + `rip_desat`, então `_d1`, `_d2` e `_d3` a 25, 50 e 75% da janela (α 0,8 → 0,6), com s 0,80 → 1,05 (ease_out, limitado a 1,0). Se o alvo morreu: 66 ms. |
| Presa perdida | tL + 0 → 117 | Congela 1 quadro. Depois, `*_desat` sem rip, com s → s+0,25 (ease_out, 100 ms, limitado a 1,0). Os externos se dissolvem primeiro (d1 33, d2 50, d3 67, somem 83) e o central depois (d1 50, d2 67, d3 83, some 117). |

A marca segue o ponto de chão do alvo com 1 quadro de atraso, presa à grade, e não gira (a rotação opcional do
Animator foi descartada para preservar as linhas 2:1). Valores por classe estão em `outer_offset_table` no manifesto.

### Assets v1

- Sheet: `art/vfx/hunter-shot/hunter-aim-mark.png`, 1077×69, RGBA, filtro nearest, regiões explícitas com gutter de 1 px.
  Por classe (S 32×16, M 40×20, L 48×24), há 22 regiões: `outer`, `central`, `central_over`, `central_hot`,
  `central_rip`, `x`, as variantes `*_desat` (`outer`, `central`, `rip`, `x`) e as versões `_d1`, `_d2` e `_d3` de
  cada uma (dither Bayer 4×4). Também há o `body_v` 6×6, com pivô no ápice (4, 3).
- Manifesto: `art/vfx/hunter-shot/hunter-aim-mark.json`, com regiões, pivôs (centro da caixa = centro da marca),
  tabela de deslocamentos, alfas e mapeamento por fase.
- Gerador e checagens: `art-dev/vfx/hunter-aim/source/hunter_aim_mark.py` (`build`, `preview`, `check`).
- Prévias: `art-dev/vfx/hunter-aim/previews/hunter-aim-phases-x1.png` e `-x4.png` (15 estados × S, M, L, L no eixo
  B, com e sem criatura substituta sobre uma célula em escala real), além de `hunter-aim-mark-sheet-x4.png`.

## 5. Camadas

| id | tipo | âncora | at | janela ms | parâmetros-chave |
| --- | --- | --- | --- | --- | --- |
| `aim-claws` | **mark** (novo) | release | target, `plane: ground` | 0 → T−50 | `size_class` auto, `axis` = eixo iso ⟂ `v`; lock Q0/Q1/33 (seção 4); tracking s = 1 − 0,35·p̂ → `outer_offset_table` |
| `aim-latch` | mark (estado) | release | target, ground | T−50 → T | s 0,65 → 0,52 (ease-in); em T−33, `central` → `central_hot` |
| `aim-tick` | mark (`body_v`) | release | target, `plane: body` | 0 → 100 | sprite 6×6, ápice no contorno do lado do atirador, `lift` 0,3, `flip_h` se o atirador estiver à direita, nunca no terço superior |
| `aim-kick` | burst (dot), normal | release | target, ground | 0 → 160 | 4 partículas, velocidade 20–40 para cima, gravidade 300, tamanho 0,5, `grit` |
| `imp-rip` | mark | impact | target, ground | 0 → 53 | `central_rip`; s 0,70 (T) → 0,80 e α 0,8 (T+17); congela no hitstop |
| `imp-fill` | mark | impact | target, ground | 53 → 153 | `outer_desat`/`rip_desat` → `_d1`/`_d2`/`_d3`; s 0,80 → 1,05 (clamp 1,0); 66 ms se o alvo morreu |
| `dsp-lose` | mark | dissipate | último ponto do alvo, ground | 0 → 117 | congela 1 quadro; `*_desat` sem rip; s +0,25; externos se dissolvem antes do central (seção 4); 2 grãos `grit` |
| `fly-shadow` | extensão de `bolt` | release | head | 0 → T | `ground_shadow`: ponto 2×1 nativo de `grit` a 0,5 no chão sob a cabeça, que termina no centro da marca |

**Tipo novo `mark`.** É um decalque de pixel art autorado, sem shader. Características:
- Plano de desenho: em `ground`, fica acima do piso e da sombra elíptica e abaixo de todos os sprites de criatura;
  em `body`, fica acima do sprite alvo e abaixo das barras de vida.
- Posição presa à grade de 1,25 px, com espelhamento horizontal permitido e sem rotação ou escala contínuas.
- Partes separáveis por classe (ver Assets v1). O deslocamento dos externos é feito por código, em px inteiros. O
  `dither` já vem pré-renderizado (Bayer 4×4 nativo).
- Parâmetros: `strip`, `size_class` (S/M/L/auto), `axis`, `plane`, `lift`, `lip_alpha`, `dither_steps`, `frame_map`.
- O eixo B é o `flip_h` do eixo A; o sheet contém só o eixo A.

## 6. Multiplicidade, repetição e ReducedMotion

- **Vários alvos**: cada um recebe a própria marca, com sprites idênticos e sem cor por atirador. Só as 3 mais
  recentes em cada janela de 50 ms fazem o lock com overshoot; as demais começam no estado de t0+33. O degrau
  `central_hot` vai só para o impacto mais próximo (as outras ficam com α 0,8), e essa marca é desenhada por cima. A
  marca **nunca degrada** abaixo disso, porque é a leitura de gameplay.
- **Mesmo alvo, vários disparos**: uma única marca com contagem de referências. O tempo segue o disparo com menor
  tempo restante. Cada disparo extra faz um re-lock de 2 quadros (`central_over` e s ×1,12, limitado a 1,0), e a partir do segundo
  disparo a parte `x` (rasgo cruzado, no máximo um) fica sobre o central. Um impacto que não é o último faz um
  mini-pop (s 0,52 → 0,65 → 0,52 em 50 ms) sem rip. Impactos com menos de 33 ms de diferença se fundem num só.
- **Vários atiradores no mesmo alvo**: a regra é a mesma, e o eixo segue o primeiro travamento (sem reorientar).
- **ReducedMotion**: só o acompanhamento de posição. `outer` ×2 + `central` em s 0,75 fixo e α 0,7, sem overshoot
  nem `kick`. O `tick` é estático por 100 ms. Em T−33, `central_hot` com α 0,9. No impacto e na perda, `*_desat` e
  depois d1, d2 e d3 em 100 ms, sem rip nem deslocamento. α ≤ 0,9 (blend normal; o teto aditivo de 0,45 não se aplica
  porque a mira não tem aditivo). A leitura de "quem será atingido" fica idêntica.

## 7. Ligação com a flecha

1. A flecha voa para o contato no peito (`contact_lift` 0,3). O `fly-shadow` desenha a sombra dela no chão, e essa
   sombra **termina exatamente no centro da marca**: o olho segue a sombra até as garras.
2. Os rasgos ficam perpendiculares a `v` no chão. A flecha "cruza" as garras e, no impacto, o `imp-rip` abre o
   rasgo central **ao longo de `v`**, continuando o eixo do disparo no piso.
3. O `imp-arc` (meia-lua no chão, aberta em `v`) passa a ter o centro no centro da marca, e não no ponto de contato
   projetado. A onda sai do corte.
4. A `dis-dust` cai sobre a marca e cobre o `imp-fill`: a poeira "enterra" a marca.

## v1.1 (registrado, não produzido)

- **Eixo C**: nova strip 1:2 (~63°), usada quando |v.y/v.x| < 0,35. Acrescenta uma strip por classe ao sheet. Motivo:
  nos tiros quase horizontais, os rasgos dos eixos 2:1 (~27°) ficam quase paralelos à flecha, e ela não "cruza" as
  garras.

## Dependências e pendências

- Animator: timing entregue (v1). Pendente: confirmar se o Caçador ganha hitstop; sem ele, a dissipação começa em T+33.
- Developer, após aprovação: tipo `mark`, `ground_shadow` no `bolt`, troca do `DrawReticles` em
  `scenes/HunterShotOverlay.cs` (inclusive no caminho de fallback, que deve mostrar a marca em "hold" estática).
- Artist: sheet v1 produzido e validado deterministicamente. Pendente: validação visual in-game (perto, longe e múltiplos) antes de READY.

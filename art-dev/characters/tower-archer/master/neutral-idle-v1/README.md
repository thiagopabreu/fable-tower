# Arqueiro da Torre — estudo "Neutral Idle — Bow Lowered" v1

**Status: PROPOSED (não aprovado).** Etapa 3 do [workflow de continuidade](../../../../../docs/art/characters/tower-archer-neutral-idle-continuity.md). Estudo de postura para a avaliação conjunta Artist + Animator (etapa 4). Não é a Master consolidada e não substitui o [Master v1](../tower-archer-master-v1.png).

![Prancha do estudo: Master v1 como referência de identidade, variantes A e B a 5×, a 1× e sobre o piso da arena.](neutral-idle-study-v1-board.png)

| Arquivo | Conteúdo |
| --- | --- |
| `study-a.png` | Variante A, 64 × 64 px, RGBA, alfa binário |
| `study-b.png` | Variante B, 64 × 64 px, RGBA, alfa binário |
| `neutral-idle-study-v1-board.png` | Prancha de revisão. Mostra cada variante a 5× (Nearest), a 1× e sobre o piso da arena (`art/prototype/floor-tiles.png`). Master v1 aparece só como referência de identidade. |
| [`../../source/neutral-idle-v1/neutral_idle_study.py`](../../source/neutral-idle-v1/neutral_idle_study.py) | Script reprodutível em Python 3, só biblioteca padrão. Mede, valida e exporta. |

## Fonte e método

- **Identidade:** `tower-archer-master-v1.png`, SHA-256 `777e5ac07557bbe5bd9ffeaea40164d441314b0923a36363c23e3607395ed871`. O script verifica o hash antes e depois da execução, e o Master continua inalterado.
- **Reaproveitado pixel a pixel do v1:** cabeça, olhar, trança e laço, colete e remendo, mão livre no cinto, aljava, pernas e botas. Nenhum pixel do v1 fora do bloco do braço do arco foi alterado. Abaixo de y 32, só foram acrescentados pixels sobre transparência.
- **Redesenhado:** braço, mão e arco foram desenhados a partir da nova anatomia, sem rotacionar recortes antigos. O colete atrás do braço foi preenchido. Paleta: somente as 31 cores do v1.
- **Ferramentas:**
  - `master_pose.read_master` e `master_pose.write_frame` (Recruta, `animations-v1`);
  - `Canvas`, `write_png`, `load_rgba`, `crop` e `blit` de `fireball_vfx` (VFX v1).
- **Decisões do GD aplicadas:**
  - R1–R8;
  - arco com cerca de 47 px;
  - aljava no quadril do arco;
  - braço pendente com a mão junto à coxa;
  - vista elevada em ¾;
  - nenhuma pose anterior usada como base.
- **Correção do orquestrador incorporada:**
  - empunhadura no topo da coxa, em y ≈ 41–43, e não em y 39, que ficava no cinto;
  - comprimento do arco medido ao longo da madeira, com distância aparente entre pontas reduzida pelo giro.

### Lado da corda: "D aberto para fora"

No v1, a corda fica do lado do corpo, em x ≈ 20, e a madeira por fora, com x mínimo 11. A medição mostra que, com a mão em x 18–22, manter a corda do lado do corpo deixaria as pontas em x ≈ 26–27. Elas cruzariam aljava, coxa e bota, que têm borda em x 23–27.

O estudo inverte o D: a madeira fica do lado do corpo e a corda por fora, como propôs o Animator. Essa é também a orientação natural de um arco baixado da posição de tiro, com a corda voltada para trás e para fora.

Para continuar lendo como o mesmo arco de freixo, o estudo preserva:

- o freixo claro `#DDA057` com luz `#F0B86C`;
- as bordas castanhas;
- a empunhadura escura;
- as pontas recurvadas escuras;
- a corda `#C1A480`.

Não há alternativa melhor que mantenha o lado da corda. Girar o D de lado aproxima madeira e corda e faz o arco ler como cajado.

## Variantes

O corpo é o mesmo nas duas variantes; só o arco muda.

- **A — inclinado e flutuando:** corda inclinada 8° com a ponta superior para fora. A ponta inferior fica 3 px acima da linha da sola. A ponta superior fica no peito, abaixo do ombro.
- **B — ponta apoiada no chão:** corda inclinada 3°. A ponta inferior toca a linha da sola (y 61) ao lado da bota. A ponta superior fica na altura do ombro.

## Medições

Origem no canto superior esquerdo. Lado do arco à esquerda da imagem. O ombro, o cotovelo e o punho são centroides das linhas do braço.

| Medida | A | B |
| --- | --- | --- |
| Ombro, cotovelo e punho | (25,75; 25,5) · (24,5; 33) · (21,5; 39) | igual |
| Úmero / antebraço / flexão do cotovelo | 9,5° / 26,6° / 17,1° | igual |
| Empunhadura e mão | centro (19, 42); mão em x 18–22, y 40–44; protetor em y 34–38 | igual |
| Ponta superior e ponta inferior | (9, 28) e (14, 58) | (11, 24) e (12, 61) |
| Distância aparente entre pontas | 30,4 px | 37,0 px |
| Giro em profundidade derivado | ≈ 27° | ≈ 18° |
| Madeira no plano do arco | 49,8 px | 50,1 px |
| Vão livre entre madeira e corda | máximo 6 px; mínimo 2 px fora das 4 linhas junto às pontas | igual |
| Folga do arco até aljava, coxa e bota | mínimo 4 px | mínimo 4 px |
| Folga da mão até a aljava | 3 px | 3 px |
| Distância da ponta inferior até a bota | 9,0 px; 3 px acima da sola | 11,0 px; toca a linha da sola |
| Folga entre madeira e braço | 1–2 px em y 36–37; encosta em y 38–39, junto ao punho, separada por contorno escuro | 1 px em y 36; encosta em y 37–39 |

As colunas "igual" repetem o valor da variante A.

**Referência do v1:** pontas em (20, 8) e (17, 54), com 46,1 px entre elas e 47 linhas de altura.

**Modelo usado para derivar o giro:** altura a 1:1 e profundidade a 1:2, como no tabuleiro dimétrico 2:1. A medida "madeira no plano" desfaz esse encurtamento. As duas variantes usam o mesmo arco do v1; muda só a orientação.

## Validação determinística

Comando: `python neutral_idle_study.py --check` mede e valida sem gravar. Sem o argumento, o script grava os arquivos e os relê.

Resultados nas duas variantes:

- 64 × 64 px, RGBA de 8 bits, alfa 0 ou 255. A releitura do PNG é idêntica à imagem gerada.
- As cores formam um subconjunto das 31 do v1.
- A silhueta é uma única região conexa de 8 vizinhos: 1.038 px opacos em A e 1.064 em B.
- Nenhum pixel do arco cai sobre o corpo do v1.
- As alterações com x ≥ 23 somam 88 px, todas no bloco de (23, 22) a (31, 39).
- Pernas e botas estão intactas, o que preserva o pivô (35, 56).

| Arquivo | SHA-256 |
| --- | --- |
| `study-a.png` | `68164d61d1a1178593b7bb325287166efa7dbf450ae0d1df8a592b38da38d8c7` |
| `study-b.png` | `a458a7dbb86ab4163f1fa3fe4c9e7d2477cb103385da9fade1ebe659d5091000` |
| `neutral-idle-study-v1-board.png` | `acae53638aae037bf8cb37cccc9934df99b744bb617ee164db1aa7198a387132` |
| `tower-archer-master-v1.png` | `777e5ac07557bbe5bd9ffeaea40164d441314b0923a36363c23e3607395ed871` (inalterado) |

## Desvios da especificação do Animator

1. **Empunhadura em (19, 42) em vez de (20, 39), e mão em y 40–44.**
   - O orquestrador pediu a mão no topo da coxa.
   - A empunhadura fica 1 px para fora para abrir um vão em V entre o limbo superior e o antebraço.
   - Isso exigiu alongar o braço. O alcance do ombro até a mão ficou em ≈ 20 px, igual ao do braço do v1.
2. **Giro em profundidade maior:**
   - A passou de 15° para ≈ 27°;
   - B passou de 12° para ≈ 18°.

   Com a mão 3 px mais baixa, é o que mantém a ponta de A acima do piso e a de B no chão. A fica com 30,4 px aparentes, abaixo da faixa de 37–41 px. B fica com 37,0 px.
3. **Ponta superior abaixo do previsto:**
   - A fica em y 28, no peito, e não em y 21;
   - B fica em y 24, no ombro, e não 4 px acima dele.

## Autoavaliação

**Cumprido:**

- úmero ≤ 10°, sem ombro encolhido;
- mão abaixo de y 36;
- arco fora de perna, bota e aljava;
- ponta inferior a 3 px ou mais da bota;
- vão entre madeira e corda dentro do critério;
- madeira sem cortar a calça nem emoldurar a cabeça;
- ponta superior de A abaixo do ombro;
- identidade preservada: olhar, trança, remendo, laço e desnível das botas;
- topo da manga, ombro e penas da aljava visíveis.

**Leitura a 1×:**

- B lê como crescente com corda, com tamanho próximo ao do v1.
- A também lê como crescente, mas como um arco visivelmente menor.

## Riscos

- **Encurtamento de A:** com ≈ 27°, perto do limite de 30°, o arco pode ler como arco curto e afetar o Identity Lock. B não tem esse risco.
- **Ápice do V:** madeira e antebraço encostam junto ao punho (y 37–39), separados só por contornos escuros.
- **Antebraço escuro:** some sobre a aljava a 1×. A leitura do braço depende do punho claro da manga e da mão.
- **Vão negativo:** o vão de 5 px entre o braço e a cintura, em (28–31, 31) e (31, 32), é intencional, mas pode ler como ruído.
- **Modelo de giro:** é uma aproximação, não uma projeção da câmera do jogo.

## Referências usadas

| # | Uso no estudo |
| --- | --- |
| R1 e R2 | Mão na coxa, braço pendente e arco inclinado para fora do corpo (A) |
| R3 e R5 | Ponta inferior apoiada no chão ao lado do pé (B) |
| R4 | Braço relaxado com cotovelo quase estendido (corpo comum) |
| R6 e R7 | Câmera elevada, braço estendido para baixo e levemente afastado do corpo, arco vertical ao lado (corpo comum e B) |
| R8 | Aljava, mão e arco empilhados no mesmo quadril, separados por camadas |

Prancha das referências: [`references/reference-board-v1.jpg`](references/reference-board-v1.jpg). As referências guiaram só a relação entre braço, mão, chão e arco; nenhuma roupa, cor ou equipamento foi copiado.

**Fora do escopo:** animação, ficha do Master, Identity Lock e `ASSET_CATALOG`. Essas atualizações aguardam as etapas 4 a 6.

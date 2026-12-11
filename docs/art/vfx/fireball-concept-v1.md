# Bola de Fogo, VFX: conceito v1 (Gate 1)

> **Status (2026-12-11):** regime experimental; linguagem a revalidar no piloto 2D ilustrativo ([AD-002](../ART_DECISIONS.md#ad-002--técnica-de-renderização-2d-estilizado-e-ilustrativo)). Limites de AD-001 seguem vigentes.

Estado: **APPROVED no Gate 1** (2026-12-09). Produção v1 **APPROVED no Gate 2** (2026-12-09), com condição atendida: **READY**, rastro reforçado conforme condição do Gate 2 (seção 10). Sem integração. Autor: Artist. Frente autorizada pelo Game Director em 2026-12-09.

**Registro do Gate 1 (2026-12-09).** O Game Director aprovou todas as recomendações A1–A10 da seção 8 e as regras de jogo G1–G5 do game-designer:

- **G1.** Ficha `fire_mage`.
- **G2.** Gatilho a cada 3 ataques básicos, a simular.
- **G3.** Dano no impacto. Voo fixo de 300 ms, soltura aos 480 ms e impacto aos 780 ms.
- **G4.** Alvo único, o mais próximo, alcance de 3 casas. Sem área e sem queimadura.
- **G5.** Cancelamento antes da soltura. Depois da soltura, o projétil acerta mesmo com o mago morto.

A recomendação 8 (pergunta do game-designer) foi resolvida por G5, e a regra aditiva da recomendação 11 foi aplicada a todo desenho aditivo da produção (seção 10).

Referências: [clipe `special_attack`](../../../art/characters/fire-mage/special-attack/animation.json) (Gate 4, não muda) · [Master v1](../characters/fire-mage-master-v1.md) · [Direção artística](../ART_DIRECTION.md) · [Padrões visuais](../VISUAL_STANDARDS.md#organização-e-convenção-de-nomes) · [prancha de estudo](../../../art-dev/vfx/fireball/concept/fireball-concept-v1-board.png) · [gerador da prancha](../../../art-dev/vfx/fireball/source/fireball-concept-v1-mock.cs)

## 1. Base e escala

| Referência | Valor |
| --- | --- |
| Clipe | 10 quadros, 900 ms, pivô (32, 60). Os quadros 00 a 05 começam em 0, 80, 170, 280, 430 e 480 ms. O evento `visual_fireball_release` ocorre aos 480 ms, no quadro 05, com `"vfx": "external"`. |
| Escala | O sprite nativo de 64 px é desenhado em 80 unidades locais, com fator 1,25. A célula tem losango de 144 × 68 unidades, equivalente a **115 × 54 px nativos**. Todas as medidas abaixo estão em px nativos da criatura. |
| Âncoras medidas no clipe | O centroide da chama da mão ficou em (44, 16) no quadro 02, (43, 13) no 03 e (44, 13) no 04. O ponto de soltura fica em (58, 18), no quadro 05. Os valores foram medidos por script nos pixels de chama do `sheet.png`. |
| Rampa de chama do Master | `W #FFF2A1` núcleo · `Y #FFCD44` quente · `O #FF9C29` médio · `R #FA6724` borda · `D #CC4129` profundo · `K #76282B` contorno seletivo · fumaça `#613831` e `#624043` · sombra `#201A26`. Todas pertencem à paleta canônica de 40 cores. |

Modos de desenho: **aditivo** para halos, brilho e o rastro quente, com alfa máximo de 30–60%. **Normal com alfa binário** para núcleo, cabeça, estrelas, anéis e fagulhas, que concentram a leitura. **Normal semitransparente** para fumaça (45–70%) e sombra (40%).

## 2. As quatro partes

### 2.1 Carga, de 80 a 480 ms

- **Forma.** Um halo circular aditivo envolve a chama que já existe no sprite, sem cobri-la. Duas a quatro fagulhas convergem para a mão. No estágio maior aparecem quatro estalos de 1 px na borda. O núcleo continua sendo a chama do Master, e o VFX não redesenha a mão nem o rosto.
- **Paleta.** O halo usa `Y` a 40% no centro e `R` a 28% na borda, em modo aditivo. As fagulhas usam `Y` com rabo `O`, opacas. Os estalos usam `R`, opaco.
- **Tamanho.** A tela de cada quadro mede 15 × 15. O diâmetro do halo é de 7 px no estágio P, 10 no M e 13 no G. O estágio G corresponde a cerca de 20% da largura do sprite e 11% da largura da célula.
- **Quadros e timing.** São 6 quadros, dois de cintilação (a/b) para cada estágio. Um pré-brilho do estágio P a 50% cobre o quadro 01, de 80 a 170 ms. Depois o estágio P vai de 170 a 280 ms, o M de 280 a 430 ms e o G de 430 a 480 ms. Os tempos vêm de `durations_ms` do clipe, que é apenas lido. A cintilação a/b tem relógio próprio de 70 ms, em ciclo de 2 quadros. A âncora acompanha a mão quadro a quadro.
- **Camada.** É desenhada logo depois do conjurador na ordenação por profundidade. Uma criatura à frente do mago também cobre a carga.

### 2.2 Soltura, aos 480 ms

- **Forma.** No pico aparece uma estrela de 4 pontas com núcleo claro, alongada na horizontal. No decay, um anel partido com 8 aberturas. O efeito coincide com a chama projetada no quadro 05 do sprite.
- **Paleta.** A estrela usa `W`, `Y` e `O`, opacos. O anel usa `R`, opaco. O halo usa `Y` e `O`, aditivos, a 30% e 15%.
- **Tamanho.** A tela mede 19 × 15. A estrela ocupa cerca de 18 × 13 e fica à frente da mão, sem invadir o rosto.
- **Quadros e timing.** São 2 quadros: S0 de 60 ms no pico, sem antecipação, e S1 de 60 ms, em 120 ms no total.
- **Camada.** É desenhada logo depois do conjurador.

### 2.3 Voo, de 480 ms até o acerto

- **Forma.** A cabeça é redonda, de 9 × 9, com núcleo `W` deslocado para cima e contorno seletivo `K` só na metade inferior. Por ser redonda, não precisa rotacionar. Atrás dela vai um rastro afilado, um pequeno halo e fagulhas laterais. No chão, uma sombra elíptica de 9 × 3 indica a profundidade na perspectiva elevada em ¾.
- **Paleta.** A cabeça é opaca. O rastro passa por `Y`, `O` e `R` em modo aditivo, de 60% a 30%, e termina em `D` normal a 45%. O halo da cabeça usa `O` e `R` aditivos, a 30% e 18%. A sombra usa `#201A26` a 40%.
- **Tamanho.** A cabeça mede 9 × 9 dentro de uma tela de 13 × 13. O rastro tem até 18 px de comprimento e largura de 5 a 1 px, recortado no ponto de soltura. O conjunto ocupa cerca de 30% da largura do sprite.
- **Quadros e timing.** A cabeça tem 3 quadros em loop de 60 ms cada, num ciclo de 180 ms. O movimento começa com slow-in curto, de `ease_in_ms` e `ease_in_start_speed`, e depois segue em velocidade constante. O tempo de voo e o alcance continuam como parâmetros, com os valores aprovados em G3 e G4: `flight_time_ms` = 300, `release_ms` = 480, `impact_ms` = 780 e `range_cells` = 3. A trajetória é reta, da soltura ao ponto de impacto, com altura interpolada. `arc_height` é parametrizável e vale 0 na proposta. A chegada se ajusta ao acerto real da simulação.
- **Camada.** A sombra fica na camada de chão, sob as criaturas. Cabeça e rastro ficam na camada aérea, acima de todas as criaturas e abaixo das barras de vida.

### 2.4 Impacto, disparado só pelo acerto real da simulação

- **Forma.** I0 é o pico, sem antecipação: uma estrela de 4 pontas mais cheia, com halo. Em I1, um anel partido em 6 setores se expande. Em I2, fragmentos se misturam a duas nuvens de fumaça e fagulhas sobem. Em I3 sobram fumaça rala e 3 brasas. No piso, um anel na proporção 2,1:1 do losango acompanha I0 a I2.
- **Paleta.** O corpo usa `W`, `Y`, `O` e `R`, opacos, com `K` como contorno seletivo embaixo. O halo usa `Y` e `O`, aditivos, a no máximo 30%. A fumaça usa `#613831` a 70% e `#624043` a 45%. O anel do chão usa `R`, aditivo, a 60%, 35% e 18%.
- **Tamanho.** O corpo ocupa uma tela de 31 × 23, cerca de 48% da largura do sprite, centrada no peito do alvo, cerca de 22 px acima do pivô. O anel do chão tem 40, 46 e 52 px de largura, até 45% da célula, sem invadir células vizinhas. Ele precisa ultrapassar a sombra elíptica da criatura, com raio de 23 unidades, para ficar visível.
- **Quadros e timing.** São 4 quadros de 50, 60, 70 e 80 ms, num total de 260 ms. O decay é rápido. O anel do chão usa 3 quadros com os mesmos tempos de I0 a I2.
- **Camada.** O anel fica na camada de chão. O corpo é desenhado logo depois do alvo na ordenação por profundidade. O HitFlash procedural de `Arena.cs` continua valendo para o alvo.

## 3. Sprite pixel art ou procedural

`Arena.cs` já desenha o HitFlash como modulação do sprite e as trilhas como linhas de 2 unidades com antialias.

| Elemento | Tipo | Motivo |
| --- | --- | --- |
| Halos da carga (6), soltura (2), cabeça (3), corpo do impacto (4), anel do chão (3) | **Sprite pixel art**, em PNG RGBA na grade nativa | A forma precisa de acabamento de pixel art e de leitura estável. |
| Rastro, fagulhas e brasas de 1 px, sombra do projétil, interpolação, slow-in, fades, âncoras, troca de paleta | **Procedural** | Dependem da trajetória e do tempo da simulação, e são reaproveitáveis sem novo desenho. |
| HitFlash do alvo | Procedural, já existente | Mantido como está, sem alteração proposta. |

O procedural precisa ser desenhado alinhado à grade nativa (passo de 1,25 unidade) e sem antialias, para não destoar da pixel art. A trilha genérica de `Arena.cs` (`Traces`) duplicaria o rastro (ver a pergunta 5).

O pacote de runtime previsto, quando houver produção, é `art/vfx/fireball/{charge,release,flight,impact,impact-ground}/`, cada pasta com `sheet.png`, `animation.json` e `frames/NN.png`. O desenvolvimento fica em `art-dev/vfx/fireball/{concept,previews,source,archive}/`.

## 4. Cancelamento

- **Antes de 480 ms**, por morte ou atordoamento: o efeito se apaga em 1 quadro de 60 ms. O halo cai para o estágio P a 50% e as fagulhas somem. Soltura e voo não são criados.
- **Depois da soltura:** o projétil pertence à simulação. Se ela anular o acerto, por exemplo porque o alvo morreu, o projétil se dissipa onde está, com uma nuvem de 80 ms semelhante a I3, sem impacto. Se o mago morrer com o projétil em voo, o projétil continua e acerta (G5).

## 5. Movimento reduzido

| Parte | Comportamento |
| --- | --- |
| Carga | Um halo estático de 10 px, com fade-in em 2 degraus, nos quadros 02 e 03. Sem cintilação, sem fagulhas e sem mudança de estágio. |
| Soltura | Sem estrela e sem anel. Só um halo pequeno a 30% por 60 ms. |
| Voo | O projétil é mantido, porque informa quem ataca quem. A cabeça fica fixa em V0, o rastro tem no máximo 6 px, sem fagulhas, e a velocidade é constante. A sombra é mantida. |
| Impacto | I0 simplificado, com halo a 50% e sem anel de chão, por 120 ms, seguido de fade em 2 degraus de 60 ms. Sem I1 a I3, sem fumaça e sem brasas. |
| Geral | Sem tremor de tela e sem flash de tela inteira em qualquer variante. O cancelamento remove o efeito na hora. |

## 6. Parâmetros reutilizáveis

| Grupo | Parâmetros |
| --- | --- |
| Elemento | `element_id`, `palette_ramp` com 8 entradas (núcleo, quente, médio, borda, profundo, contorno, fumaça 1 e fumaça 2). Os sprites são autorados com esses 8 índices, para trocar de elemento só pela paleta. |
| Conjurador | `charge_anchor_by_frame`, `release_anchor` (em px nativos do quadro), `charge_start_ms`, `release_event` e a referência ao `durations_ms` do clipe. |
| Voo | `flight_time_ms` = 300 e `range_cells` = 3 (aprovados em G3 e G4, mantidos como parâmetros). `ease_in_ms`, `ease_in_start_speed`, `launch_height`, `impact_height`, `arc_height`, `homing`, `trail_length_px`, `trail_width_px`, `ember_count`. |
| Impacto | `impact_anchor`, `footprint` (alvo único ou raio em células), `ground_ring`. |
| Variação | `size_tier`, que troca o conjunto de sprites em vez de escalar, `reduced_motion`, `cancel_mode` (`fizzle` ou `instant`). |
| Camadas | `layer` (`attach_caster`, `attach_target`, `air` ou `ground`). |

O formato do descritor de parâmetros é um contrato técnico a definir com o Architect e o Developer.

## 7. Riscos de legibilidade, observados na prancha

1. Halos aditivos quentes sobre o piso turquesa dessaturam e ficam acinzentados ou cáqui. Isso aparece nas linhas C e D. Por isso o alfa fica limitado a 30% e o diâmetro é pequeno, e o núcleo opaco carrega a leitura.
2. O anel de chão some no piso vinho e compete com o ornamento ocre. Mesmo ampliado, tem leitura fraca.
3. O pico do impacto somado ao HitFlash estoura alvos claros, como o Moon Wolf, e esconde a identidade do alvo por cerca de 120 ms.
4. Fogo sobre fogo: Salamander, o próprio mago e outros alvos laranja dependem do contorno `K`, o que pede teste.
5. O impacto laranja fica perto do vermelho da vida inimiga (`#FF655E`). O efeito fica abaixo da linha das barras, mas a separação deve ser conferida em formação cheia.
6. A escala fracionária de 1,25 gera pixels desiguais em fagulhas de 1 px, que podem cintilar em posições fracionárias. É preciso alinhar à grade.
7. A trilha genérica tem antialias e duplica o rastro, com acabamento inconsistente.
8. Excesso de partículas com vários conjuradores e com os sinais do Bell Guardian. É preciso limitar fagulhas simultâneas.
9. Fotossensibilidade: a cintilação de 70 ms equivale a cerca de 7 Hz. A área é pequena e o delta de luminância baixo, mas isso deve ser validado. A variante reduzida remove o efeito.

## 8. Perguntas para o Gate 1

| # | Decisão | Recomendação |
| --- | --- | --- |
| 1 | Aprovar a direção geral: halo, estrela, cabeça redonda e estrela de impacto, com a paleta do Master. | Aprovar como base para o Gate 2. |
| 2 | A carga começa aos 80 ms (pré-brilho no quadro 01) ou aos 170 ms (quadro 02)? | 80 ms com pré-brilho a 50%, com estágios lidos de `durations_ms`, sem novo evento no clipe. |
| 3 | Cabeça redonda com rastro procedural, ou sprites direcionais em 8 direções? | Redonda, porque evita rotação de pixel art e reduz o número de quadros. |
| 4 | Trajetória reta com sombra no chão, ou em arco? | Reta, com `arc_height` = 0 parametrizável, e sombra incluída. |
| 5 | Suprimir a trilha genérica de `Arena.cs` em ataques com VFX externo? | Sim. A implementação cabe ao Architect e ao Developer. |
| 6 | Manter o anel de impacto no chão? | Manter como opcional, testar em jogo e remover se não ganhar leitura. |
| 7 | Como combinar o pico do impacto com o HitFlash? | Manter o HitFlash e avaliar no teste. Se estourar, reduzir o halo de I0. |
| 8 | Se o mago morrer depois da soltura, o projétil continua? | Continuar se a simulação mantiver o acerto. A decisão é do game-designer. |
| 9 | Aprovar a variante de movimento reduzido e expô-la como opção do jogador? | Aprovar a variante. Definir a opção com UI e desenvolvimento. |
| 10 | Usar o slug `fireball` ou um nome genérico, como `spell-bolt`? | `fireball` agora, com outros elementos por paleta, sem renomear depois, o que preserva os UIDs. |
| 11 | Limitar o aditivo a halos de até 30%, com leitura sempre no núcleo opaco? | Sim, como regra para toda a frente de VFX. |

## 9. Dependências e limitações

- **game-designer:** resolvido no Gate 1 (G1–G5). A cadência G2 ainda será simulada.
- **Architect e Developer:** contrato de eventos e de parâmetros, camadas, alinhamento à grade, troca de paleta e supressão da trilha.
- **Animator:** a sugestão dele já está incorporada, com ciclos de 2–4 quadros, slow-in seguido de velocidade constante e impacto com pico no primeiro quadro. Fica disponível sob demanda no Gate 2.
- **Prancha:** é um estudo estático gerado por script com System.Drawing. As formas são provisórias e não substituem a arte de produção. O alvo é o Moon Wolf do atlas do protótipo. Faltam GIF, teste em jogo e simulação de daltonismo. O ImageGen não estava disponível nesta sessão.

## 10. Produção v1 (Gate 2)

Estado: **READY**. Rastro reforçado conforme condição do Gate 2.

**Registro do Gate 2 (2026-12-09).** O Game Director aprovou a produção v1 com uma condição: deixar o rastro do voo mais visível, porque nas capturas em jogo em escala 1:1 ele quase não aparecia. A condição foi atendida só com valores em `fireball.vfx.json` (e no `params()` do gerador), sem mudar o esquema nem a regra A11:

| Campo | Antes | Depois |
| --- | --- | --- |
| `trail.length_px_max` | 20 | 28 |
| `trail.width_px` | [5, 1] | [7, 2] |
| `trail.bands` | `hot` ≤ 0,30, `mid` ≤ 0,55 e `edge` ≤ 0,80 aditivos (30→15%); `deep` ≤ 1,0 translúcido a 60% | `hot` ≤ 0,20, `mid` ≤ 0,45 e `edge` ≤ 0,70 normais opacos; `deep` ≤ 1,0 translúcido a 75% |
| `trail_embers` | 3 em u 0,45/0,70/0,90, `mid`/`edge`/`deep` | 4 em u 0,30/0,55/0,80/0,95, `hot`/`mid`/`edge`/`deep` (`count` 4) |
| `trail_embers.max_simultaneous_global` | 24 | 32 (mantém 8 voos simultâneos com fagulhas) |
| `reduced_motion.flight.trail_length_px_max` | 6 | 12 (bandas opacas estáticas, sem fagulhas e sem cintilação) |

O aditivo do rastro (`additive_alpha` 0,30→0,15) fica sem uso enquanto nenhuma banda for aditiva; o brilho vem do `head_halo`. A leitura passa a vir de bandas em blend normal com a rampa de chama do Master.

**Pendências.**

- UI de `ReducedMotion`: ainda não há controle para o jogador ativar o modo (developer).
- Tempos da carga reduzida (280–430 e 430–480 ms, colunas 05 e 06) estão fixados em `FireballVfx.cs`, porque o manifesto não tem campo para eles (developer; mudança de esquema exige aprovação).
- Halos aditivos desenhados acima das barras de vida: em revisão de código.
- Núcleo opaco de 1–2 px ao longo do rastro exigiria banda transversal (por exemplo, `core_width_px` e `core_color`) lida por `FireballParams.cs` e desenhada em `BuildTrail`; hoje as bandas só variam ao longo de `u`. Não criado; fica como proposta para o developer, se o rastro precisar de mais hierarquia.
- `FireballVfxScenario` (Godot) não foi executado localmente nesta alteração; o parse foi conferido por leitura de `FireballParams.cs` (bandas não aditivas usam `alpha`).

Gerado por [`fireball_vfx.py`](../../../art-dev/vfx/fireball/source/vfx-v1/fireball_vfx.py), em Python com biblioteca padrão, a partir das formas do estudo aprovado. Não altera o clipe `special_attack`.

**Partes em sprite.** Cada pasta `art/vfx/fireball/<parte>/` tem `sheet.png` (linha única), `frames/NN.png` e `animation.json`. As partes são `charge`, `release`, `flight`, `impact`, `impact-smoke` e `impact-reduced`. Os PNGs são RGBA com alfa binário, na grade nativa, e usam só a rampa de chama do Master.

**Manifesto.** Ele segue os campos dos clipes (`frame_size`, `pivot`, `loop`, `frame_files`, `durations_ms`, `duration_ms`, `sheet`, `texture_filter`, `mipmaps`, `master_sha256`) e acrescenta:

| Campo | Significado |
| --- | --- |
| `frame_files` | Sequência de reprodução. Um quadro pode se repetir. Os quadros únicos são as colunas do `sheet`. |
| `modulate_alpha` | Alfa de modulação por entrada da sequência, em (0, 1]. Os arquivos continuam com alfa binário. |
| `blend` | `normal`, `additive` ou `translucent` (normal com alfa constante abaixo de 1). |
| `layer` | `attach_caster`, `attach_target`, `air` ou `ground`. |
| `trigger` | `event` (`caster_clip_start`, `visual_fireball_release` ou `projectile_hit`) e `offset_ms`. Os nomes são provisórios até o contrato do Architect. |
| `anchor` | `space` (`caster_native`, `target_native` ou `projectile`) e `point` ou `points` (um por entrada). O pivô do quadro coincide com a âncora, em px nativos. Para espelhar: x' = 63 − x, com o quadro invertido. |
| `palette`, `params`, `notes` | Cores usadas, caminho dos parâmetros procedurais e observações. |

**Parâmetros procedurais.** [`art/vfx/fireball/fireball.vfx.json`](../../../art/vfx/fireball/fireball.vfx.json) descreve paleta por função, `timeline` (80, 480, 300 e 780 ms), `charge_halo` por estágio e quadro do clipe, `charge_cancel`, `release_halo`, `flight` (trajetória, âncoras, `ease_in_ms` = 60, `ease_in_start_speed` = 0,4, fórmula de progresso, `arc_height_px` = 0, dissipação), `trail`, `trail_embers`, `head_halo`, `projectile_shadow`, `impact_halo`, `ground_ring` (opcional), camadas e `reduced_motion`.

**Decisões de produção.**

- A regra A11 (aditivo até 30%) vale para todo desenho aditivo. O halo da carga passou de 40/28% para 30/21%. O aditivo do rastro passou de 60→30% para 30→15%. O anel de chão passou de 60/35/18% para 30/20/10%.
- O estágio C2 dura 50 ms, menos que o relógio de 70 ms. Por isso tem um quadro só, e a carga ficou com 5 quadros em vez de 6. A cintilação foi assada na sequência, sem trechos menores que 20 ms.
- A âncora do quadro 01 do clipe, (42, 18), foi medida por script. As demais são as do Gate 1.
- A fumaça virou a parte `impact-smoke`, semitransparente, para manter o alfa binário em `impact`.
- A variante reduzida tem sprites próprios na carga e no impacto. A carga usa as colunas 05 e 06 do sheet de `charge`, fora de `frame_files`: anel opaco partido de 1 px na borda de C1 (280–430 ms) e de C2 (430–480 ms). A soltura usa halo, e o voo usa V0 fixo.
- **Correções da revisão do Animator (CORRIGIR, não bloqueante).** O `flight.launch_anchor` foi deslocado para (62, 18), 4 px à frente do `release_anchor`, para não cobrir o centro de S0. O rastro passou a 20 px, com a banda `deep` normal a 60%. O `impact-reduced` ganhou contorno `K` completo e núcleo `W` menor, para se distinguir do HitFlash, e seu halo usa 30% (`alpha_scale` 1,0). O esquema não mudou.

**Prévias.** [GIF](../../../art-dev/vfx/fireball/previews/fireball-vfx-v1-preview.gif) e [prancha](../../../art-dev/vfx/fireball/previews/fireball-vfx-v1-board.png), com variante normal e reduzida sobre o piso do protótipo. O alvo é o Moon Wolf. O GIF é amostrado a cada 20 ms, e por isso as trocas do clipe aos 170, 430 e 610 ms aparecem com até 10 ms de atraso. O HitFlash é uma aproximação por tinta.

**Checagens** (`python fireball_vfx.py check`): dimensões de quadros e folhas, igualdade quadro × célula, alfa ∈ {0, 255}, cores contidas na rampa e na paleta do Master (hash conferido), soma de `durations_ms` = `duration_ms`, tamanhos das listas, carga terminando na soltura, soltura + voo = impacto, estágios alinhados ao clipe, fumaça sincronizada com I2–I3 e alfa aditivo ≤ 0,30.

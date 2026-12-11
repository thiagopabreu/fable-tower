# Disparo Preciso e Disparo do Caçador: conceito de VFX cinematográfico v1

> **Status (2026-12-11):** regime experimental; linguagem a revalidar no piloto 2D ilustrativo ([AD-002](../ART_DECISIONS.md#ad-002--técnica-de-renderização-2d-estilizado-e-ilustrativo)). Limites de AD-001 seguem vigentes.

Estado: conceito do Artist para implementação pelo Developer. Pedido do Game Director (2026-12-10). Mesma abordagem híbrida da [Bola de Fogo cinematográfica](fireball-cinematic-v1.md): personagens em pixel art e efeitos em render moderno, com as camadas de `scenes/vfx/fx/` e um perfil `*.fx.json` por efeito (`art/vfx/precise-shot/precise-shot.fx.json` e `art/vfx/hunter-shot/hunter-shot.fx.json`). Nenhuma regra de dano, alvo ou tempo muda. Tudo é apresentação.

Princípio comum: são **disparos físicos**. Comunicam ar deslocado, tensão, velocidade, perfuração e força. Não há vórtice, espiral de energia, brilho que emite luz própria por muito tempo, brasa subindo nem cor saturada. O que brilha é o **reflexo** de metal e o ar comprimido, nunca energia.

Medidas em px locais da Arena (criatura de 160 px, cerca de 2,5 px locais por px nativo). `d` é a distância de tela entre a origem e o alvo. `v` é o vetor unitário do disparo. Em "janela", os valores negativos ficam antes da âncora.

## Âncoras e antecipação

| Âncora | Quando | Observação |
| --- | --- | --- |
| `ready` | Disparo Preciso pronto (após 2 básicos) ou disparo do Caçador pendente (temporizador cheio) | Camadas de espera em laço, com intensidade baixa contínua. |
| `charge` | `release − 250 ms` (Preciso) ou `release − 300 ms` (Caçador), com o `release` previsto pelo próximo slot de ataque | A rampa sobe a intensidade. Se o slot atrasar (sem alvo elegível), a rampa **retém o valor final** até a soltura, sem refazer a subida nem pulsar. |
| `release` | 0 ms do clipe (`precise_attack` / `special_attack`) | Origem `muzzle`: ponta da flecha no quadro 1 do clipe. Para o Caçador sem arco, usar a origem de projétil já usada por `HunterShotOverlay`. |
| `impact` | Preciso: 210 ms após a soltura. Caçador: fim do voo lido do projétil (hoje 300 ms) | Posição `target`, no ponto de contato do tronco. |
| `dissipate` | Contato anulado (alvo morto antes) | Na posição da cabeça da flecha naquele instante. |
| `cancel` | `ready` encerrado sem soltura (atordoamento, morte, fim do combate) | Apaga a espera em 70 ms, sem tremor. |

Validação artística da proposta técnica: aceita. A espera fica em **0,12 a 0,18** de intensidade, legível sem poluir um campo denso, e a rampa ocupa só os últimos 250 a 300 ms. A diferença está na forma de cada antecipação: a do Preciso é **axial e ordenada** e termina em quietude, e a do Caçador é **omnidirecional e inquieta** e termina em crescendo.

## 1. Disparo Preciso (`precise_attack`)

**Conceito.** Um único fio de luz reta, como o reflexo de uma lâmina. Antes de soltar, o arqueiro "afina" o ar ao longo da linha de mira: filetes finos deslizam paralelos ao eixo até a ponta da flecha. Nos últimos 40 ms tudo se aquieta (a respiração presa). A soltura é um ponto de luz mínimo e uma onda de pressão estreita, perpendicular ao disparo. A flecha voa em linha perfeitamente reta e com velocidade constante, deixando um traço de agulha que não ondula e uma fileira ordenada de partículas que param no ar. O impacto é cirúrgico: um ponto, um anel fino atravessado pela flecha e partículas que **saem do outro lado** do alvo, no mesmo vetor, como perfuração. Some em menos de 150 ms.

**Paleta** (dessaturada, fria-neutra, derivada do verde da paleta do arqueiro, saturação ≤ 20%):

| Nome | Hex | Uso |
| --- | --- | --- |
| `core` | `#FAE9C9` | Núcleo (realce já presente na paleta do arqueiro). Substitui o branco puro, que só aparece no flash de soltura. |
| `steel` | `#DCE4DC` | Corpo do traço e dos anéis: o brilho do metal. |
| `sage` | `#8FB0A6` | Borda e periferia. Esverdeado frio derivado de `#638076`, para ligar o efeito ao arqueiro. |
| `air` | `#B9CCC6` | Filetes de ar, com alfa ≤ 0,25. |
| `light` | `#F2EBDD` | Luz de impacto, um âmbar quase neutro. |

Núcleo × periferia: o núcleo quente e claro é o ponto de foco (ponta e contato), e a periferia esverdeada fria se dissolve no cenário. Ciano saturado (gelo) e violeta (arcano) ficam proibidos.

**Silhueta por fase.** Espera: um ponto mínimo na ponta e dois filetes paralelos. Carga: linha convergente estreita (forma de agulha apontada para o alvo). Soltura: ponto + elipse fina perpendicular a `v`. Voo: segmento reto, fino e longo (proporção de pelo menos 1:20). Impacto: ponto + elipse fina perpendicular + leque estreito (±12°) do outro lado do alvo.

| id | fase | tipo | âncora | janela ms | tamanho / intensidade | função |
| --- | --- | --- | --- | --- | --- | --- |
| `ready-glint` | espera | glow | ready | laço | 6 px, 0,15 fixo, sem flicker | Ponto de concentração na ponta. Estável, não pulsa. |
| `ready-air` | espera | trail ×2 (sem ondulação) | ready | laço, ciclo 450 ms | 2 linhas de 1 px, 18 px, a ±4 px do eixo, alfa 0,15, deslizando para a ponta | Ar sendo alinhado com a mira. Eixo = alvo atual ou, sem alvo, a orientação. |
| `chg-glint` | carga | glow | charge | 0 → 210 | 6 → 12 px, 0,15 → 0,45, `ease_in_expo` | Intensificação progressiva. |
| `chg-motes` | carga | burst (dot) | charge | 0 → 210 | 6 partículas, raio de emissão 20, `radial_accel −900`, tangencial 0, vida 0,18–0,22 s, tamanho 0,25–0,45 | Convergência sutil e retilínea para a ponta, sem espiral. |
| `chg-still` | carga | glow (escala de todo o grupo) | charge | 210 → 250 | todo o grupo cai para 0,6x | Quietude antes da soltura: a soltura parece mais nítida. |
| `rel-flash` | soltura | flash | release | 0 → 16 (1 quadro) | 16 px, 0,60, `white` → `core` | Saída concentrada. |
| `rel-ring` | soltura | shockwave (**rotacionada**, ver tipos novos) | release | 0 → 70 | 8 → 26 px, espessura 0,12, aspecto 0,35 ao longo de `v`, 0,45 | Onda de pressão estreita, perpendicular ao disparo. |
| `rel-string` | soltura | burst (streak) | release | 0 → 140 | 4 partículas, origem 10 px atrás do `muzzle`, direção ±90° de `v`, spread 20°, velocidade 60–110, damping 400, vida 0,08–0,12 | A corda vibrando. Movimento lateral curto. |
| `fly-bolt` | voo | **bolt** (novo) | release | 0 → 210 | 24 px; haste 2 px `#DDA057`; ponta `#FAE9C9`/`#5F5660`; penas `#638076`; blend normal | Flecha identificável e nítida, presa à grade. Movimento **linear**, sem arco. |
| `fly-needle` | voo | trail (ondulação 0, dissolução 0) | release | 0 → 210 | comprimento `min(0,5·d, 110)`, largura 2,5 → 0,5, alfa 0,45, `core` → `sage` | Rastro de agulha, reto e elegante. Some só pelo gradiente da cauda. |
| `fly-air` | voo | trail ×2 | release | 20 → 210 | 1 px, 40% do comprimento do `fly-needle`, a ±4 px, alfa 0,18 | Correntes de ar laminares e paralelas. |
| `fly-motes` | voo | burst contínuo (dot) | release | 0 → 210 | 25/s, velocidade inicial −`v`·20, damping 80, vida 0,18–0,26, tamanho 0,3 (pico de cerca de 6) | Partículas deixadas em fila, que desaceleram e se dissolvem. |
| `imp-flash` | impacto | flash | impact | 0 → 16 | 18 px, 0,55, `core` (nunca branco), deslocado 6 px para o atirador | Ponto do golpe, longe do rosto. |
| `imp-ring` | impacto | shockwave rotacionada | impact | 0 → 90 | 12 → 40 px, espessura 0,10, aspecto 0,35 ao longo de `v`, 0,50, `ease_out_expo` | Membrana perfurada: anel fino atravessado pela flecha. |
| `imp-pierce` | impacto | trail (segmento fixo) | impact | 0 → 80 | 24 px **além** do alvo ao longo de `v`, 2 → 0 px, 0,45 → 0 | Sensação de que a flecha atravessou. |
| `imp-exit` | impacto | burst (streak) | impact | 0 → 160 | 6 partículas, direção `v`, spread ±12°, velocidade 220–360, damping 900, vida 0,08–0,14, origem 8 px depois do alvo | Partículas direcionais de saída. |
| `imp-light` | impacto | light | impact | 0 → 70 | chão 0,25 → 0, raio 56; criaturas ≤ 0,12; `light`; `ease_out_expo` | Lampejo de metal. Única luz do efeito. |
| `dis-needle` | dissipação | trail (continuação de `fly-needle`) | impact | 0 → 120 | a cauda recolhe para o alvo, alfa 0,45 → 0 | Fecho elegante: o traço é "puxado" para dentro do ponto de contato. |
| `dis-motes` | dissipação | burst (dot) | impact | 20 → 160 | 4 partículas, deriva de 30 px ao longo de `v`, damping 200, vida 0,12 | Resíduo mínimo. |
| `dsp-fade` | dissipado | trail + glow | dissipate | 0 → 90 | rastro 0,45 → 0, ponto de 10 px a 0,30 → 0, `fly-motes` param de emitir | Falha silenciosa: sem flash, anel, luz ou tremor. |
| `cnc-fade` | cancelado | glow | cancel | 0 → 70 | `ready-*` e `chg-*` caem a 0 | A concentração se desfaz. |

**Apresentação.** Hitstop curto e seco: o tempo local das camadas de impacto fica parado por **33 ms**, a partir de 16 ms (depois do quadro de flash). O tint do HitFlash do alvo dura esses 33 ms. **Sem tremor.** **Sem distorção:** a limpeza da imagem faz parte da identidade de precisão e libera a distorção global para outros efeitos. Luz apenas em `imp-light`.

## 2. Disparo do Caçador (sinergia de classe, global)

**Conceito.** Um bote de predador. Na espera, poeira inquieta se agita ao redor da arma, sem direção definida: o instinto ainda farejando. Na carga, rajadas curtas de ar são sugadas com tremor (tensão muscular). A soltura é uma **explosão de ar comprimido em cone** para a frente, com recuo de poeira para trás. O projétil é mais pesado e voa em leve arco, com arranque violento (`ease_out_quad`). Dois filamentos de ar se enrolam parcialmente nele e o rastro é turbulento e irregular. O impacto é um soco: cone de estilhaços e poeira no vetor do disparo, fragmentos que **caem** com gravidade e uma onda de pressão em meia-lua no chão. Como a habilidade é global, nada depende do arco: tudo nasce no `muzzle` da criatura que dispara.

**Paleta** (terrosa e neutro-quente, saturação ≤ 30%, da família couro e pelo da paleta comum):

| Nome | Hex | Uso |
| --- | --- | --- |
| `core` | `#F4D8AB` | Núcleo do flash e da cabeça do rastro. |
| `air` | `#E8DCC4` | Filamentos e cone de ar, com alfa ≤ 0,40. |
| `dust` | `#94795D` | Periferia, poeira e fim do rastro. |
| `grit` | `#5C4B4D` | Poeira densa e base no chão (blend normal). |
| `chip` | `#855039` / `#C1A480` | Fragmentos (madeira e lasca). |
| `reticle` | `#FFD36A` | Mira de gameplay existente, sem mudança de cor. |

Núcleo × periferia: o núcleo pálido marca força e contato, e a periferia é **poeira opaca** (blend normal, não aditivo). O que separa o efeito do fogo é o comportamento: as partículas **caem**, nada sobe, não há gradiente amarelo → laranja → vermelho e a luz é zero.

**Silhueta por fase.** Espera: nuvem irregular de 3 grãos em raio de 14 px. Carga: estrela de traços curtos convergentes e tremor de ±1 px. Soltura: cone aberto de 50° para a frente + leque de poeira para trás. Voo: arco leve, rastro largo e serrilhado e dupla hélice parcial. Impacto: cone de 70° + meia-lua no chão + fragmentos em queda.

| id | fase | tipo | âncora | janela ms | tamanho / intensidade | função |
| --- | --- | --- | --- | --- | --- | --- |
| `ready-dust` | espera | burst contínuo (dot) | ready | laço | 4/s, raio de emissão 14, velocidade aleatória 10–25, tangencial ±60, vida 0,5 s, tamanho 0,3–0,5, `dust`, 0,18 (no máximo 3 vivas) | Inquietação omnidirecional. |
| `chg-air` | carga | burst (streak) | charge | 0 → 300 | 8 partículas, raio 22, `radial_accel −1600`, tangencial aleatório ±300, vida 0,10–0,14, `air` | Rajadas curtas sugadas, irregulares. |
| `chg-press` | carga | glow | charge | 0 → 300 | 8 → 16 px, 0,10 → 0,40, flicker 0,3, jitter de posição ±1 px nos últimos 100 ms | Tensão física e tremor. |
| `rel-flash` | soltura | flash | release | 0 → 20 | 22 px, 0,55, `core` | Flash breve. |
| `rel-cone` | soltura | shockwave em **arco** (ver tipos novos) | release | 0 → 90 | arco de 120° centrado em `v`, 10 → 48 px, espessura 0,18, aspecto 0,6, 0,45 | Explosão direcional de ar comprimido. |
| `rel-blast` | soltura | burst (streak) | release | 0 → 180 | 10 partículas, direção `v`, spread ±25°, velocidade 180–340, damping 500, vida 0,10–0,18, `air` → `dust` | Ar expulso para a frente. |
| `rel-recoil` | soltura | burst (dot) | release | 0 → 220 | 4 partículas, direção −`v`, spread ±30°, velocidade 40–90, gravidade 200, vida 0,16–0,22, `grit`, blend normal | Recuo: poeira jogada para trás. |
| `rel-distort` | soltura | distortion | release | 0 → 80 | 56 px, força 2,5 (só se o slot global estiver livre) | Ar deslocado. |
| `fly-bolt` | voo | **bolt** (novo) | release | 0 → impacto | 22 px; haste 3 px `#855039`; ponta `#C1A480`; penas `#94795D`; arco de altura `clamp(0,08·d, 4, 18)`·sin(πp); progresso `ease_out_quad` remapeado (chega a 1 no impacto) | Projétil físico mais pesado, com arranque violento. Substitui o polígono atual do `HunterShotOverlay`. |
| `fly-trail` | voo | trail | release | 0 → impacto | comprimento `min(0,35·d, 80)`, largura 7 → 1, ondulação 4, ruído rápido, dissolução 0 → 0,6, alfa 0,40, `core` → `dust` | Rastro dinâmico com turbulência e dissipação irregular. |
| `fly-wisps` | voo | **wisp** (novo) | release | 0 → impacto | 2 fios de 1,5 px, hélice de raio 5 px, 3 voltas em 36 px, alfa 0,35, metade "de trás" da volta a 30% | Filamentos de ar envolvendo parcialmente a flecha. |
| `fly-streaks` | voo | burst contínuo (streak) | release | 0 → impacto | 30/s, velocidade −`v`·60–120, randomness 0,6, vida 0,10–0,16 (pico de cerca de 5) | Partículas esticadas pela velocidade. |
| `imp-flash` | impacto | flash | impact | 0 → 33 | 26 px, 0,50, `core`, deslocado 10 px para o atirador | Golpe. |
| `imp-burst` | impacto | burst (streak) | impact | 0 → 220 | 10 partículas, direção `v`, spread ±35°, velocidade 160–320, damping 120, gravidade 240, vida 0,14–0,24, `core` → `dust` | Explosão direcional de partículas. |
| `imp-chips` | impacto | burst (dot) | impact | 0 → 380 | 6 partículas, direção `v` −30° (para cima), spread ±40°, velocidade 90–200, gravidade 520, vida 0,25–0,38, tamanho 0,5–0,9, `chip`, blend normal | Fragmentos físicos que caem. |
| `imp-arc` | impacto | shockwave em arco | impact | 0 → 140 | arco de 140° no plano do chão, aberto em `v`, 24 → 90 px, espessura 0,14, aspecto 0,58, 0,45 | Onda de pressão curta e direcional. |
| `imp-distort` | impacto | distortion | impact | 0 → 100 | 90 px, força 3,0, `ease_out_quad` | Força do golpe. |
| `dis-dust` | dissipação | smoke (blend normal) | impact | 60 → 260 | 40 → 72 px, 0,35, sobe 4 px e desliza 12 px em `v`, `grit`/`dust` | Poeira assentando: dissipação orgânica. |
| `dis-wisps` | dissipação | wisp (continuação) | impact | 0 → 100 | raio 5 → 14 px, alfa 0,35 → 0 | Os filamentos se desenrolam e abrem. |
| `dsp-unravel` | dissipado | wisp + smoke | dissipate | 0 → 90 | fios se abrem, puff de 24 px a 0,25, sem flash, onda, distorção ou tremor | Disparo sem alvo perde a força no ar. |
| `cnc-settle` | cancelado | burst | cancel | 0 → 70 | `ready-dust` para de emitir e as partículas vivas caem | O instinto se recolhe. |

**Mira (gameplay, mantida).** O anel `#FFD36A`, que encolhe de 30 para 7 px em sincronia com o voo, continua como está, em blend normal, acima das camadas de FX e abaixo das barras. Harmonização opcional: as quatro marcas giram 0 → 45° em `ease_out_cubic` durante o encolhimento, e no impacto o anel ocupa 1 quadro a 9 px e some. A mira não recebe glow nem aditivo.

**Apresentação.** **Sem hitstop.** Tremor leve: 1 px nativo (1,25 px locais), passos 1, 1, 0 em 60 ms, começando no impacto e com a direção de `v` (empurrão, não sacudida aleatória). Valores abaixo dos da Bola de Fogo (2, 1, 1, 0 em 90 ms). **Luz: zero**, porque ar e poeira não emitem luz. A distorção é a assinatura do Caçador (`imp-distort` e, se houver vaga, `rel-distort`).

## Tipos de camada novos (propostos)

| Tipo | Função | Implementação sugerida |
| --- | --- | --- |
| `bolt` | Flecha desenhada nítida e identificável, presa à grade de pixels, orientada por `v`, em blend normal. Comum aos dois disparos, mudando só os parâmetros. | Polígonos com haste, ponta e penas, ou um sprite de 10 px nativos por variante. Posição arredondada à grade e rotação quantizada em 16 direções para não serrilhar. Parâmetros: comprimento, espessura, cores, `arc_height` e `progress_curve`. |
| `wisp` | Filamentos de ar em hélice parcial ao redor da cabeça. É o que dá ao Caçador geometria própria, e não só cor. | N `Line2D` com o `fx_trail.gdshader`, deslocados perpendicularmente por `sin(fase + s·voltas·2π)·raio` e com alfa reduzido na metade "de trás". |
| Extensão de `shockwave` | `rotate_to_vector` (elipse perpendicular a `v`, para o Preciso) e `arc_deg` + `direction` (meia-lua direcional, para o Caçador). | Parâmetros novos no shader existente: máscara angular e rotação do UV. Não é um tipo novo. |
| Extensão de `trail` | `fixed_segment` para o `imp-pierce` e `retract` para o `dis-needle`. | Parâmetros sobre o trail existente. |

## Luz, distorção e limites

- Teto aditivo: as camadas acima ficam em **≤ 0,50** (flashes em 0,55–0,60 por 1 quadro), abaixo da emenda A11. **Dependência:** a emenda foi aprovada para "magia de render moderno". Estendê-la aos disparos físicos exige confirmação do Game Director, mas os valores propostos já cabem nela.
- Luz: Preciso com um par de `PointLight2D` (chão 0,25, criaturas ≤ 0,12), apenas por 70 ms no impacto. Caçador sem luz.
- Distorção global única (≤ 160 px). Prioridade quando houver disputa: `imp-distort` da Bola de Fogo > `imp-distort` do Caçador > `fly-distort` da Bola de Fogo > `rel-distort` do Caçador. No empate, vence a que começou primeiro. O Preciso não pede distorção.
- Tremor global: um por vez. Um tremor novo é ignorado se outro tiver começado há menos de 60 ms, e nunca se somam.
- Branco puro só no `rel-flash` do Preciso, 1 quadro, na origem. Nada branco sobre o alvo. As barras de vida ficam acima de tudo.
- Partículas por instância: Preciso com pico de cerca de 14 (limite 16) e Caçador com pico de cerca de 22 (limite 24).

## ReducedMotion

Portão único em `FxPresentation`, como na Bola de Fogo. Teto global de 0,45.

- Ficam desligados: hitstop, tremor, distorção, todas as partículas, `wisp`, ondulação e ruído do trail (o rastro fica reto e estático na largura), jitter da carga e animação dos filetes de espera (ficam parados a 0,12).
- Ficam: `bolt` (sempre), rastros sem ondulação, flashes a 0,5x e luz do Preciso a 0,5x, sem pulso.
- No impacto, cada efeito tem um marcador estático de 1 quadro a 0,30: no Preciso, a elipse perpendicular; no Caçador, a meia-lua.
- Mira do Caçador: comportamento atual mantido (tamanho final fixo + 4 px).

## Orçamento com 3 ou mais disparos simultâneos

Disparos com camadas completas ao mesmo tempo: no máximo 4 Preciso, 3 Caçador e 6 no total (somando com a Bola de Fogo). Do excedente, mostra-se só `bolt` + trail principal + mira. Quando o quadro passar do orçamento, degradar nesta ordem:

1. Distorção (só o de maior prioridade mantém).
2. `rel-distort`, segundo fio do `wisp`, `fly-air` e `rel-string`.
3. Partículas reduzidas à metade e, depois, desligadas (as contínuas de voo primeiro, as de impacto por último).
4. Luz do Preciso.
5. Camadas de espera e carga (o estado de pronto passa a ser só o `ready-glint` estático).

Nunca degradam: `bolt`, o trail principal, a mira do Caçador e o flash de impacto. São a leitura de gameplay.

## Distinção Preciso × Caçador

| Eixo | Disparo Preciso | Disparo do Caçador |
| --- | --- | --- |
| Antecipação | Axial e ordenada: filetes paralelos ao eixo de mira, termina em quietude (0,6x por 40 ms) | Omnidirecional e inquieta: poeira e rajadas sem eixo, termina em crescendo com tremor |
| Silhueta da soltura | Ponto + elipse fina perpendicular | Cone de 120° para a frente + leque de recuo para trás |
| Trajetória | Linha perfeitamente reta e velocidade constante | Arco leve com arranque violento (`ease_out_quad`) |
| Rastro | Agulha de 2,5 px, sem ondulação nem dissolução, longo (até 110 px) | Faixa de 7 px, turbulenta e serrilhada, mais curta (até 80 px), com dupla hélice de ar |
| Partículas | Poucas, minúsculas, em fila ordenada, desaceleram até parar | Esticadas, aleatórias, com gravidade, poeira opaca e fragmentos que caem |
| Impacto | Elipse fina atravessada, leque de ±12° saindo do outro lado do alvo, segmento de perfuração | Cone de ±35°, meia-lua de pressão no chão, estilhaços em queda e poeira |
| Timing | Voo de 210 ms, impacto seco com hitstop de 33 ms, fim em 160 ms | Voo de 300 ms, sem hitstop, tremor direcional de 60 ms, poeira até 260 ms |
| Luz / distorção | Lampejo de luz de 70 ms, sem distorção | Sem luz, com distorção na soltura e no impacto |
| Paleta | Sálvia e aço frios, quase brancos | Couro, pelo e poeira, terrosos e opacos |
| Projétil | Flecha fina e clara (24 px, haste de 2 px) | Projétil pesado e escuro (22 px, haste de 3 px) |

## Dependências e pendências

- Medir o `muzzle` (ponta da flecha no quadro 1) de `precise_attack` e `special_attack` do Arqueiro. Para outros Caçadores, usar a origem atual do `HunterShotOverlay` até cada espécie ter a sua.
- Confirmação do Game Director para estender a emenda A11 aos disparos físicos (os valores já respeitam os tetos).
- O remapeamento `ease_out_quad` e o arco do `bolt` do Caçador são só visuais: a cabeça precisa chegar ao alvo exatamente no instante de impacto lido do projétil.
- A validação visual (capturas por fase, ReducedMotion, 3 ou mais disparos simultâneos e custo por quadro) fica para depois da implementação, no mesmo formato das evidências da Bola de Fogo. Nenhum asset é READY por este documento.

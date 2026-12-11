# Catálogo de assets

Inventário ART-001 do protótipo, revisão `908937a`. Abrange as fontes visuais versionadas, a arte desenhada em execução e as dependências da apresentação. Os arquivos `.import` são metadados do Godot e acompanham as 13 fontes de imagem inventariadas.

## Arquivos e uso atual

| Identificador | Fonte e formato | Resolução e características | Uso verificado |
| --- | --- | --- | --- |
| `creatures` | [art/prototype/creature-atlas.png](../../art/prototype/creature-atlas.png), PNG RGBA | 640 × 128, 10 colunas × 2 linhas de 64 × 64. Alfa binário. Uma pose de repouso e uma de ataque por espécie. | Integrado à arena, cartas e ficha. O marcador inicial usa o primeiro recorte como preview de editor. A arena valida altura e colunas em execução. |
| `floors` | [art/prototype/floor-tiles.png](../../art/prototype/floor-tiles.png), PNG RGBA | 432 × 168, 3 colunas × 2 linhas de 144 × 84. Alfa binário. Cada linha oferece pedra lisa, ornamento circular e ornamento estrelado. | Integrado ao TileSet da arena. Usa a origem visual (0, −8) e losango lógico 144 × 68. A variante muda por coluna a cada andar, preservando a linha. |
| Dez SVGs de criatura | [art-dev/archive/prototype/svg/](../../art-dev/archive/prototype/svg/), arquivos individuais do mapa abaixo | 112 × 120 cada, com fundo transparente, orientação fixa, contornos e gradientes. Arte vetorial estática. | Arquivados fora do runtime, sem importação pelo Godot. Sem referência encontrada nas cenas, nos recursos de balanceamento ou nos scripts atuais. Finalidade futura e status formal pendentes. |
| `icon` | [icon.svg](../../icon.svg), SVG | 128 × 128 com cantos arredondados. Exibe a marca do Godot. | Configurado como ícone do aplicativo em [project.godot](../../project.godot). |

Integração. [Arena](../../scenes/Arena.cs) · [TileSet](../../scenes/Arena.tscn) · [Carta](../../scenes/SummonCard.tscn) · [Ficha](../../scenes/CreatureSheet.tscn)

## Localização dos pacotes

Estrutura e nomes seguem a [convenção de organização](VISUAL_STANDARDS.md#organização-e-convenção-de-nomes). O runtime não leva versão no caminho; a versão vigente é a indicada aqui.

| Personagem | Master (canônico) | Pacote em runtime | Desenvolvimento |
| --- | --- | --- | --- |
| Mago de Fogo (`fire-mage`) | [fire-mage-master-v1.png](../../art-dev/characters/fire-mage/master/fire-mage-master-v1.png) · [ficha](characters/fire-mage-master-v1.md) | [art/characters/fire-mage/](../../art/characters/fire-mage/) · pacote Master v1, seis clipes | [art-dev/characters/fire-mage/](../../art-dev/characters/fire-mage/) |
| Recruta da Torre (`tower-recruit`) | [tower-recruit-master-v1.png](../../art-dev/characters/tower-recruit/master/tower-recruit-master-v1.png) · [ficha](characters/tower-recruit-master.md) | [art/characters/tower-recruit/](../../art/characters/tower-recruit/) · pacote Master v1, seis clipes | [art-dev/characters/tower-recruit/](../../art-dev/characters/tower-recruit/) |
| Arqueiro da Torre (`tower-archer`) | [Master v2 canônico](../../art-dev/characters/tower-archer/master/tower-archer-master-v2.png) · [Identity Lock v2](characters/tower-archer-master-v2.md) · **READY · APPROVED · Gate 2**; Master v1 preservado como histórico | [Animações v1](characters/tower-archer-animations-v1.md) **IN_PRODUCTION**; copiadas sem alteração para `art/characters/tower-archer/` como **PLACEHOLDER** de playtest (não integradas como final); revisão de animações aguarda novo plano/Gate 3; [plano antigo](characters/tower-archer-animations-plan-v2-draft.md) superseded | [Conceito v1 aprovado no Gate 1](characters/tower-archer-concept-v1.md) · [estudo Combat Ready](../../art-dev/characters/tower-archer/master/combat-ready-v2/) |
| VFX Bola de Fogo (`fireball`) | [conceito v1](vfx/fireball-concept-v1.md) (Gates 1 e 2 aprovados) · paleta de chama do Master do Mago | [art/vfx/fireball/](../../art/vfx/fireball/) · seis partes em sprite + [`fireball.vfx.json`](../../art/vfx/fireball/fireball.vfx.json) · **READY** (rastro reforçado conforme condição do Gate 2) | [art-dev/vfx/fireball/](../../art-dev/vfx/fireball/) |

## Mago de Fogo — referência oficial

O Game Director aprovou o [Art Concept v2](characters/fire-mage-concept-v2.md) no Gate 1 e o [Master Sprite v1](../../art-dev/characters/fire-mage/master/fire-mage-master-v1.png) no Gate 2. O Master está **APPROVED** como referência canônica do personagem. A [ficha de identidade](characters/fire-mage-master-v1.md) registra o hash do PNG, as 40 cores da paleta, a âncora e as características protegidas para animação.

**Estado do pacote Master v1: `READY`.** Os seis clipes abaixo passaram pela revisão independente e receberam aprovação do Game Director no Gate 4 em 2026-12-09. A Bola de Fogo (`special_attack`) foi corrigida e aprovada pelo Animator na revisão independente antes do Gate 4. Os seis clipes somam 36 quadros. O [pacote](../../art/characters/fire-mage/) contém quadros, folhas e manifestos. As orientações de reprodução estão no [plano aprovado](characters/fire-mage-animations-plan-v1.md).

**Pendências abertas.** O pacote ainda não está `INTEGRATED` no Godot. O Game Design precisa definir gatilho, cadência, alcance e resolução dos ataques. A [prancha comparativa v2](../../art-dev/characters/fire-mage/previews/fire-mage-animations-v2-board.png) mostra os 36 quadros dos seis clipes ao lado do Master. O efeito de voo do projétil está em uma frente externa de VFX, aberta em 2026-12-09. Os detalhes estão nas [pendências do plano](characters/fire-mage-animations-plan-v1.md#pendências-abertas).

| Prévia animada | Quadros | Duração |
| --- | ---: | ---: |
| [Repouso](../../art-dev/characters/fire-mage/previews/fire-mage-idle-v1-preview.gif) | 4 | 1.000 ms |
| [Deslocamento](../../art-dev/characters/fire-mage/previews/fire-mage-run-v1-preview.gif) | 6 | 760 ms |
| [Ataque básico](../../art-dev/characters/fire-mage/previews/fire-mage-basic-attack-v1-preview.gif) | 6 | 520 ms |
| [Reação a dano](../../art-dev/characters/fire-mage/previews/fire-mage-hit-v1-preview.gif) | 4 | 280 ms |
| [Baixa](../../art-dev/characters/fire-mage/previews/fire-mage-death-v1-preview.gif) | 6 | 720 ms |
| [Bola de Fogo](../../art-dev/characters/fire-mage/previews/fire-mage-special-attack-v1-preview.gif) | 10 | 900 ms |

## Bola de Fogo (VFX) — produção v1

**Estado: `READY`**, rastro reforçado conforme condição do Gate 2. O conceito foi aprovado no Gate 1 em 2026-12-09 (A1–A10 e regras G1–G5). O Game Director aprovou a produção v1 no Gate 2 em 2026-12-09, com a condição de deixar o rastro do voo mais visível; atendida com bandas normais opacas, rastro de 28 px (12 px no reduzido), base de 7 px e 4 fagulhas ([registro](vfx/fireball-concept-v1.md#10-produção-v1-gate-2)). Não está `INTEGRATED`.

Pendências: UI de `ReducedMotion`; tempos da carga reduzida fixados no código, sem campo no manifesto; halos aditivos desenhados acima das barras de vida (em revisão de código).

| Parte | Quadros únicos | Tela (px) | Duração | Modo |
| --- | ---: | --- | ---: | --- |
| `charge` | 5 (C0a, C0b, C1a, C1b, C2) | 15 × 15 | 400 ms (80–480) | normal; pré-brilho com `modulate_alpha` 0,5 |
| `release` | 2 (S0, S1) | 19 × 15 | 120 ms | normal |
| `flight` | 3 (V0–V2), loop | 13 × 13 | 180 ms por ciclo | normal |
| `impact` | 4 (I0–I3) | 31 × 23 | 260 ms | normal |
| `impact-smoke` | 2 | 31 × 23 | 150 ms, a partir de +110 ms | semitransparente (70% e 45%) |
| `impact-reduced` | 1 | 23 × 17 | 240 ms (120 + fade 60 + 60) | normal com fade |

Halos aditivos, rastro, fagulhas do rastro, sombra do projétil e anel de chão são procedurais, descritos em [`fireball.vfx.json`](../../art/vfx/fireball/fireball.vfx.json). Prévias: [GIF](../../art-dev/vfx/fireball/previews/fireball-vfx-v1-preview.gif) · [prancha](../../art-dev/vfx/fireball/previews/fireball-vfx-v1-board.png). Gerador e checagens: [`fireball_vfx.py`](../../art-dev/vfx/fireball/source/vfx-v1/fireball_vfx.py). Detalhes na [seção 10 do conceito](vfx/fireball-concept-v1.md#10-produção-v1-gate-2).

## Recruta da Torre — referência oficial

O Game Director designou o [Master Sprite v1](../../art-dev/characters/tower-recruit/master/tower-recruit-master-v1.png) como referência visual definitiva para o Recruta. A [ficha de identidade](characters/tower-recruit-master.md) registra escala, paleta, pivô e hash da fonte preservada.

A Idle v3, publicada no runtime como [`idle/sheet.png`](../../art/characters/tower-recruit/idle/sheet.png), passou pela revisão visual e técnica independente e serve de referência de movimento para as animações seguintes. O ciclo de quatro poses dura 1 segundo. [Prévia da Idle](../../art-dev/characters/tower-recruit/archive/tower-recruit-idle-v3-preview.gif).

O [ataque básico do Master](../../art/characters/tower-recruit/basic-attack/sheet.png) e o [Golpe Certeiro](../../art/characters/tower-recruit/special-attack/sheet.png) passaram pela revisão independente. O especial concentra as duas mãos no punho, sustenta a espada acima da cabeça e desce em direção a um único contato. [Prévia do especial](../../art-dev/characters/tower-recruit/previews/tower-recruit-special-attack-v1-preview.gif).

A [corrida do Master](../../art/characters/tower-recruit/run/sheet.png) passou pela revisão independente. Oito desenhos alternam apoio, compressão, passagem e voo em 480 ms. [Prévia da corrida](../../art-dev/characters/tower-recruit/previews/tower-recruit-run-v1-preview.gif).

A [reação a dano](../../art/characters/tower-recruit/hit/sheet.png) passou pela revisão independente. Quatro poses mostram o recuo, a compressão e a retomada da guarda em 300 ms. [Prévia de Hit](../../art-dev/characters/tower-recruit/previews/tower-recruit-hit-v1-preview.gif).

A [morte](../../art/characters/tower-recruit/death/sheet.png) passou pela revisão independente. Sete desenhos levam a guarda até o chão. O último segura a pose por 250 ms, com reprodução única. [Prévia de Death](../../art-dev/characters/tower-recruit/previews/tower-recruit-death-v1-preview.gif).

**Estado do pacote Master v1: `READY`.** Idle, Run, Basic Attack, Golpe Certeiro, Hit e Death somam 41 quadros distribuídos em seis folhas. A montagem no jogo ainda está pendente. Veja a [prancha das seis poses](../../art-dev/characters/tower-recruit/previews/tower-recruit-animations-v1-board.png), a [comparação em movimento](../../art-dev/characters/tower-recruit/previews/tower-recruit-animations-v1-preview.gif) e os [arquivos de produção](../../art/characters/tower-recruit/).

## Recruta da Torre — primeiro estudo de poses

O conceito recebeu aprovação do Game Director para iniciar a pixel art. Os dois quadros estão em `IN_PRODUCTION`, aguardando avaliação visual. A [prancha de comparação](../../art-dev/characters/tower-recruit/archive/tower-recruit-pose-study-v1-board.png) mostra as poses a 4× e a 1× sobre uma casa do protótipo, com Bastion na mesma escala. A arte do Recruta está em arquivos independentes do atlas.

| Pose | Arquivo | Leitura em 64 × 64 |
| --- | --- | --- |
| Repouso | [tower-recruit-idle-pose-v1.png](../../art-dev/characters/tower-recruit/archive/tower-recruit-idle-pose-v1.png) | Espada baixa em uma mão, peito de prata estreito e lenço telha. Silhueta opaca de (8, 2) a (43, 62). |
| Antecipação do Golpe Certeiro | [tower-recruit-special-attack-pose-v1.png](../../art-dev/characters/tower-recruit/archive/tower-recruit-special-attack-pose-v1.png) | Pernas firmes e duas mãos junto ao punho acima da testa, com a lâmina projetada para trás. Silhueta opaca de (15, 2) a (46, 62). |

O [repouso v2](../../art-dev/characters/tower-recruit/archive/tower-recruit-idle-pose-v2.png) está aprovado como referência da guarda em 64 × 64, RGBA transparente. A espada permanece na mão direita e a esquerda fica vazia e erguida em guarda, afastada do cinto. Os pés se apoiam em `y = 62`. O repouso v1 serve para comparação.

Os dois PNGs são RGBA com alfa 0 ou 255 e ponto de apoio (32, 62). A pose de repouso usa 33 cores opacas e a antecipação usa 34. Ambas usam a mesma paleta. Para avaliar, visualizar por vizinho mais próximo. O timing e os desenhos de impacto e recuperação permanecem para a etapa de animação. A comparação a 1× preserva a diferença de postura, mas as duas mãos quase se unem visualmente no punho.

**Origem.** Estudo produzido pelo Artist com ImageGen a partir da [referência conceitual do Recruta](../../art-dev/characters/tower-recruit/concept/tower-recruit-concept-v1.png). Depois da geração, a finalização em grade nativa usou amostragem de cor mediana por célula, paleta compartilhada e corte binário do alfa. Arquivos de saída verificados por leitura dos pixels. Sem licença específica registrada para o estudo.

**Instruções de geração.** Desenhar duas poses inteiras do mesmo jovem recruta humano em pixel art detalhada e fundo transparente, vista elevada a três quartos olhando à direita, cabelo castanho com mecha solta, lenço telha, peitoral simples de prata, mangas escuras, botas de couro e uma espada reta de aço. No repouso, espada para baixo e mão livre junto ao cinto. Na antecipação, firmar os pés e mostrar ambas as mãos no punho à altura da testa e a lâmina erguida para trás. Manter escala e equipamento consistentes, massas de cor legíveis e espaço ao redor da lâmina.

**Referência frontal para PixelLab.** A [T-pose do Recruta](../../art-dev/characters/tower-recruit/concept/tower-recruit-tpose-v1.png) está aprovada como referência. A tela e a caixa envolvente da figura medem 64 × 64 pixels, em PNG RGBA com alfa binário. Os braços se estendem horizontalmente e os pés ficam separados. A mão vazia deixa o contorno livre para o rig. O Artist usou ImageGen com a miniatura da prancha conceitual e o repouso v1 como referências, depois finalizou a imagem na grade nativa, com a paleta do repouso complementada para o rosto e o metal.

### Repouso animado em guarda

O Artist produziu a folha de repouso animado (arquivo removido) a partir do repouso v2, com a T-pose como referência de identidade. Estado `IN_PRODUCTION`, proposto para avaliação do movimento. O GIF de visualização a 4× (arquivo removido) mostra a sequência em repetição.

| Quadro | Movimento |
| --- | --- |
| 00 (arquivo removido) | Guarda de base, cópia exata do PNG de repouso v2. |
| 01 (arquivo removido) | Peito inicia a inspiração e a mão livre sobe levemente. |
| 02 (arquivo removido) | Cabeça e lenço acompanham o peito no alto da respiração. |
| 03 (arquivo removido) | O peito retorna primeiro e a mão livre termina o gesto na passagem para 00. |

**Origem do movimento.** ImageGen foi usado para estudar o ponto alto da inspiração com a espada baixa, o apoio dos pés fixo e a mão livre acompanhando o peito. A animação final desloca partes do desenho aprovado em até um pixel na grade nativa. Os quatro PNGs usam a mesma paleta, transparência com alfa 0/255 e apoio em (32, 62).

**Uso futuro no Godot.** Recortar a folha de 256 × 64 em quatro células de 64 × 64, da esquerda para a direita, sem margem ou espaçamento. Começar com repetição a 4 quadros/s (1 segundo por ciclo), filtro Nearest e mipmaps desativados. Ao avaliar na arena, conferir se a oscilação vertical aplicada pelo protótipo combina com a respiração desenhada.

### Repouso v2 em vista elevada

O Artist redesenhou a pose-base em vista oblíqua de cima, usando o repouso aprovado e a T-pose como referências de identidade. O cabelo e as ombreiras mostram suas faces superiores. O tronco fica encurtado pela perspectiva e as botas apoiam-se em alturas diferentes na imagem. O [GIF de comparação a 1×](../../art-dev/characters/tower-recruit/archive/tower-recruit-idle-v2-preview.gif) põe o primeiro ciclo à esquerda e o novo à direita sobre o mesmo piso. Estado `IN_PRODUCTION`, para avaliação do Game Director.

A mão da espada sobe junto com o ombro na inspiração. A lâmina gira ligeiramente em torno do punho e volta à guarda baixa na expiração. A mão livre acompanha a caixa torácica e os joelhos absorvem a transferência de peso. A [folha v2](../../art-dev/characters/tower-recruit/archive/idle-v2/tower-recruit-idle-v2-sheet.png) contém quatro quadros contíguos de 64 × 64, PNG RGBA de alfa binário, referenciados ao apoio (32, 62). As botas permanecem no lugar. Avaliar a 4 quadros por segundo com repetição e filtro Nearest.

| Quadro | Ponta da espada (x, y), em pixels |
| --- | --- |
| [00](../../art-dev/characters/tower-recruit/archive/idle-v2/tower-recruit-idle-v2-00.png) | (5, 56) |
| [01](../../art-dev/characters/tower-recruit/archive/idle-v2/tower-recruit-idle-v2-01.png) | (3, 53) |
| [02](../../art-dev/characters/tower-recruit/archive/idle-v2/tower-recruit-idle-v2-02.png) | (3, 51) |
| [03](../../art-dev/characters/tower-recruit/archive/idle-v2/tower-recruit-idle-v2-03.png) | (5, 54) |

**Origem.** ImageGen produziu o estudo com a orientação «câmera elevada de tabuleiro, recruta olhando na diagonal para a parte inferior direita, topo do cabelo e ombros visíveis, pernas encurtadas pela perspectiva, guarda aberta com espada baixa». Os quadros foram finalizados com rotação da lâmina junto ao punho, deslocamentos articulados de braço, tronco e pernas e amostragem em grade nativa com paleta comum.

### Ataque básico do Recruta

A [folha de ataque básico](../../art-dev/characters/tower-recruit/archive/basic-attack-v1/tower-recruit-basic-attack-v1-sheet.png) reúne seis quadros contíguos de 64 × 64, sem margem ou espaçamento, em PNG RGBA transparente. Os quadros individuais `00` a `05` ficam no mesmo diretório. O GIF de avaliação (arquivo removido) mostra o gesto em movimento e sobre o piso. Estado `IN_PRODUCTION`, sujeito à avaliação visual.

A sequência começa na guarda aprovada, prepara um corte lateral com uma mão, mostra o contato no quadro `03` e retorna à guarda. A câmera permanece na vista oblíqua de cima do repouso v2. Este ataque é distinto do Golpe Certeiro, que usará as duas mãos e um corte vertical. Para integração futura, recortar em seis células da esquerda para a direita, manter filtro `Nearest` e sincronizar o impacto com o quadro `03`; duração e FPS finais dependem da implementação e do teste em jogo. Nenhuma animação foi configurada no Godot nesta etapa.

### Ataque básico v2 — passada e corte lateral

A prévia animada (arquivo removido) mostra o Recruta a 4× e na escala nativa sobre uma casa. Na preparação, ele se apoia na perna de trás e puxa a mão da espada para fora da silhueta. O pé dianteiro avança, o quadril conduz o giro e a mão livre se abre como contrapeso. A lâmina ganha um rastro claro no terço inferior da figura e solta faíscas douradas no encontro. O lenço continua o movimento durante a freada. Estado `IN_PRODUCTION`, em avaliação visual.

A [folha v2](../../art-dev/characters/tower-recruit/archive/basic-attack-v2/tower-recruit-basic-attack-v2-sheet.png) tem nove células RGBA de 64 × 64 distribuídas em três colunas e três linhas. Ler da esquerda para a direita, de cima para baixo, com filtragem `Nearest`, sem margem ou espaçamento. Os PNGs individuais usam o mesmo prefixo e os índices `00` a `08`. Os extremos retomam o desenho da guarda aprovada. O quadro `03` mostra a aceleração e o `04` é o único contato. No GIF, a saída da guarda recebe uma pausa de 400 ms para facilitar a leitura em repetição. Os desenhos `01` a `08` duram respectivamente 90, 120, 50, 90, 50, 80, 100 e 150 ms. A sincronização de jogo permanece em aberto.

**Origem e referência.** ImageGen integrado, a partir do quadro `00` do idle v2. Instrução de arte: «Nove poses em vista elevada a três quartos. Espada em uma mão. Recolher na perna traseira, dar um passo, girar quadril e ombro, cortar atravessando o corpo, frear e recuperar a guarda. Rastro prateado abaixo do rosto, três faíscas na ponta e a silhueta completa em cada célula». Finalização em grade nativa, com a paleta do idle e tons adicionais no rastro e contato. Sem registro separado de licença.

### Ataque básico v3 — corte diagonal a partir do ombro

O Recruta flexiona os joelhos, leva a espada ao ombro e ergue a mão direita durante a preparação. O tronco gira para a frente com o braço no quinto desenho. O sexto marca o contato, o sétimo termina o corte junto à perna dianteira e os dois últimos recuperam a guarda. A prévia animada (arquivo removido) mostra a sequência ampliada e na resolução nativa. Estado `IN_PRODUCTION`, em avaliação visual.

A [folha de 192 × 192](../../art-dev/characters/tower-recruit/archive/basic-attack-v3/tower-recruit-basic-attack-v3-sheet.png) contém nove quadros de 64 × 64 com alfa binário. A leitura segue as linhas de três células, da esquerda para a direita. A origem de apoio é (32, 62). Os quadros individuais usam índices de arquivo `00` a `08`. O contato corresponde ao arquivo `05`. No GIF, os nove desenhos duram 280, 110, 120, 150, 60, 50, 90, 140 e 170 ms respectivamente, incluindo a pausa entre exibições.

**Origem.** Animação por articulação e recomposição dos pixels do [idle aprovado](../../art-dev/characters/tower-recruit/archive/idle-v2/tower-recruit-idle-v2-00.png). O punho e a lâmina descrevem a trajetória com a paleta do personagem. O primeiro e o último desenhos reproduzem o mesmo idle pixel a pixel. A amostragem por vizinho mais próximo mantém as bordas duras e o contato dos pés com o chão.

## Mapa do atlas e vetores


Colunas e linhas começam em zero. A linha 0 é repouso e retrato; a linha 1 é ataque. O primeiro pixel do recorte é dado por (coluna × 64, linha × 64). `CardTint` documenta o valor-base do recurso de espécie, antes das variações de UI. As dez espécies do GDD têm as duas poses no PNG ativo.

| Coluna | Espécie | Lado | SVG presente | `CardTint` | Traço de reconhecimento no PNG |
| ---: | --- | --- | --- | --- | --- |
| 0 | Bastion | Aliado inicial | [bastion.svg](../../art-dev/archive/prototype/svg/bastion.svg) | `#DBB276` | Armadura dourada, penacho azul e escudo |
| 1 | Salamander | Aliado inicial | [salamander.svg](../../art-dev/archive/prototype/svg/salamander.svg) | `#F09367` | Quadrúpede baixo com chamas laranja |
| 2 | Moon Wolf | Aliado inicial | [moon-wolf.svg](../../art-dev/archive/prototype/svg/moon-wolf.svg) | `#9DBBDB` | Lobo branco com sombras azuladas |
| 3 | Oracle | Aliado de descoberta | [oracle.svg](../../art-dev/archive/prototype/svg/oracle.svg) | `#80DACC` | Figura ereta em teal e ouro com cajado |
| 4 | Watcher | Aliado de descoberta | [watcher.svg](../../art-dev/archive/prototype/svg/watcher.svg) | `#B1A2EB` | Armadura violeta e arma alongada |
| 5 | Fenrir | Aliado de descoberta | [fenrir.svg](../../art-dev/archive/prototype/svg/fenrir.svg) | `#C8D899` | Quadrúpede esverdeado e galhadas douradas |
| 6 | Wraith | Inimigo | [wraith.svg](../../art-dev/archive/prototype/svg/wraith.svg) | `#C38BBC` | Espectro violeta encapuzado |
| 7 | Executioner | Inimigo | [executioner.svg](../../art-dev/archive/prototype/svg/executioner.svg) | `#C98986` | Figura encapuzada em vermelho com lâmina grande |
| 8 | Crimson Eye | Inimigo | [crimson-eye.svg](../../art-dev/archive/prototype/svg/crimson-eye.svg) | `#DC9876` | Olho vermelho circundado por anéis dourados |
| 9 | Bell Guardian | Chefe | [bell-guardian.svg](../../art-dev/archive/prototype/svg/bell-guardian.svg) | `#EEC37F` | Grande silhueta de sino em bronze |

Fontes para o mapa. [Espécies aliadas](../../balance/AlliedCreatures.tres) · [Espécies inimigas](../../balance/EnemyCreatures.tres) · [Contrato da célula](../../balance/CreatureDefinition.cs)

Na família vetorial, Bastion e Watcher usam a mesma geometria com mudanças de cor, assim como Oracle e Wraith. A comparação foi feita removendo os valores hexadecimais e conferindo o restante do SVG. No PNG, esses pares têm silhuetas ou detalhes de identificação diferentes. A diferença entre conjuntos interessa se os vetores voltarem a ser usados como retratos.

## Elementos produzidos no Godot

| Elemento | Origem atual | Dependência ou finalidade |
| --- | --- | --- |
| Fundo noturno e elevador | [Skyline.cs](../../scenes/Skyline.cs) · [Arena.cs](../../scenes/Arena.cs) | Céu, estrelas, lua, torres, correntes e travessas com primitivas de desenho. As imagens externas do cenário se limitam ao piso. |
| Cartas, ficha, HUD e painéis | [SummonCard.tscn](../../scenes/SummonCard.tscn) · [CreatureSheet.tscn](../../scenes/CreatureSheet.tscn) · [ExpeditionHud.tscn](../../scenes/ExpeditionHud.tscn) · [PhasePanel.tscn](../../scenes/PhasePanel.tscn) | Controles, temas, fontes de sistema e recortes do atlas para retrato. |
| Ornamentos e ícones | [CardEtching.cs](../../scenes/CardEtching.cs) · [ManaCrystal.cs](../../scenes/ManaCrystal.cs) · [SynergyBadge.cs](../../scenes/SynergyBadge.cs) | Gravura da carta, cristal facetado e 11 glifos de raça e classe. O cristal e a gravura usam primitivas e os glifos usam matrizes 7 × 7. |
| Feedback de marca e combate | [SummonCard.cs](../../scenes/SummonCard.cs) · [CardGlow.gdshader](../../scenes/CardGlow.gdshader) · [Arena.cs](../../scenes/Arena.cs) | Brilho de carta, losangos, barras, realce de célula, sombra, clarão e trilhas. |

## Origem, licença e ferramentas

- As fontes de imagem já constavam no primeiro commit, `d953c82`, e o histórico registra renomeações em `908937a`. O repositório consultado não registra autoria, método de produção, licença ou arquivo de edição por camadas. Os SVGs são editáveis como vetor, sem evidência de que sejam a fonte do PNG. A procedência e as permissões de uso devem ser confirmadas com o Game Director.
- Godot 4.7.2 .NET foi confirmado e usado em leitura e validação. O editor cobre integração de TileSet, cenas, tema, shader e importação. .NET e o teste de integração dão suporte à verificação dos recursos.
- Microsoft Paint está instalado e pode apoiar inspeção raster simples. ComfyUI Desktop foi localizado, com disponibilidade de modelos, fluxos, permissões e licença de saída por confirmar. Nenhum fluxo de geração foi executado. Não foi confirmada instalação de Aseprite, Krita, GIMP ou Inkscape nos locais consultados.

## Ausências verificadas e necessidades em avaliação

| No repositório consultado | Consequência ou dependência |
| --- | --- |
| Não foram encontrados arquivos de projetos raster em camadas, paleta-mestra, biblioteca de referências artísticas ou documentação anterior em `docs/art/`. | Recuperar os originais e a licença antes de mexer em fontes existentes ou aprovar a continuidade de produção. |
| Não foram encontrados retratos raster separados, atlas de UI, fontes empacotadas ou um cenário externo. | A HUD e o cenário atuais já cobrem essas funções com recursos derivados e desenho em execução. Produções dedicadas dependem de requisitos de plataforma ou leitura. |
| Não foram encontrados tiles exclusivos de cada andar ou do chefe. | A arena atual varia o mesmo conjunto. A necessidade de variação ambiental por andar depende da decisão sobre progressão visual. |
| Não foram encontrados sprites de movimento, dano, morte, invocação, direções alternativas ou do golpe especial do chefe. | Alguns estados recebem feedback procedural hoje. A prioridade de um sinal de chefe e de feedback de invocação ou baixa depende da hierarquia acordada em [Direção artística](ART_DIRECTION.md). |
| Não foram encontrados ícones de marca distintos por tipo no tabuleiro ou marca de aplicativo própria da fantasia de Fable Tower. | O losango único e o ícone do Godot cobrem o protótipo. A necessidade de diferenciação e identidade de aplicativo depende da fase de produção. |

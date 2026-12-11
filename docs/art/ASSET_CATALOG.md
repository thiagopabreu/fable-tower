# Catálogo de assets

Inventário de assets. A base é o inventário ART-001 do protótipo, revisão `908937a`. **Todos os assets raster listados são legado pixel art** (AD-002): preservados e em uso até substituição aprovada; não são padrão para novos assets. Abrange as fontes visuais versionadas, a arte desenhada em execução e as dependências da apresentação. Os arquivos `.import` são metadados do Godot e acompanham as 13 fontes de imagem inventariadas.

## Arquivos e uso atual

| Identificador | Fonte e formato | Resolução e características | Uso verificado |
| --- | --- | --- | --- |
| `creatures` (legado pixel art) | [art/prototype/creature-atlas.png](../../art/prototype/creature-atlas.png), PNG RGBA | 640 × 128, 10 colunas × 2 linhas de 64 × 64. Alfa binário. Uma pose de repouso e uma de ataque por espécie. | Integrado à arena, cartas e ficha. O marcador inicial usa o primeiro recorte como preview de editor. A arena valida altura e colunas em execução. |
| `floors` (legado pixel art) | [art/prototype/floor-tiles.png](../../art/prototype/floor-tiles.png), PNG RGBA | 432 × 168, 3 colunas × 2 linhas de 144 × 84. Alfa binário. Cada linha oferece pedra lisa, ornamento circular e ornamento estrelado. | Integrado ao TileSet da arena. Usa a origem visual (0, −8) e losango lógico 144 × 68. A variante muda por coluna a cada andar, preservando a linha. |
| Dez SVGs de criatura | [art-dev/archive/prototype/svg/](../../art-dev/archive/prototype/svg/), arquivos individuais do mapa abaixo | 112 × 120 cada, com fundo transparente, orientação fixa, contornos e gradientes. Arte vetorial estática. | Arquivados fora do runtime, sem importação pelo Godot. Sem referência encontrada nas cenas, nos recursos de balanceamento ou nos scripts atuais. Finalidade futura e status formal pendentes. |
| `icon` | [icon.svg](../../icon.svg), SVG | 128 × 128 com cantos arredondados. Exibe a marca do Godot. | Configurado como ícone do aplicativo em [project.godot](../../project.godot). |

Integração. [Arena](../../scenes/Arena.cs) · [TileSet](../../scenes/Arena.tscn) · [Carta](../../scenes/SummonCard.tscn) · [Ficha](../../scenes/CreatureSheet.tscn)

## Localização dos pacotes

Estrutura e nomes seguem a [convenção de organização](VISUAL_STANDARDS.md#organização-e-convenção-de-nomes). O runtime não leva versão no caminho; a versão vigente é a indicada aqui. Todos os pacotes abaixo são **legado pixel art** (AD-002). O Master v2 do Arqueiro é também a referência de pose do piloto 2D ilustrativo (AD-003).

| Personagem | Master (canônico) | Pacote em runtime | Desenvolvimento |
| --- | --- | --- | --- |
| Mago de Fogo (`fire-mage`) | [fire-mage-master-v1.png](../../art-dev/characters/fire-mage/master/fire-mage-master-v1.png) · [ficha](characters/fire-mage-master-v1.md) | [art/characters/fire-mage/](../../art/characters/fire-mage/) · pacote Master v1, seis clipes | [art-dev/characters/fire-mage/](../../art-dev/characters/fire-mage/) |
| Recruta da Torre (`tower-recruit`) | [tower-recruit-master-v1.png](../../art-dev/characters/tower-recruit/master/tower-recruit-master-v1.png) · [ficha](characters/tower-recruit-master.md) | [art/characters/tower-recruit/](../../art/characters/tower-recruit/) · pacote Master v1, seis clipes | [art-dev/characters/tower-recruit/](../../art-dev/characters/tower-recruit/) |
| Arqueiro da Torre (`tower-archer`) | [Master v2 canônico](../../art-dev/characters/tower-archer/master/tower-archer-master-v2.png) · [Identity Lock v2](characters/tower-archer-master-v2.md) · **READY · APPROVED · Gate 2**; Master v1 preservado como histórico | [Animações v1](characters/tower-archer-animations-v1.md) **IN_PRODUCTION**; copiadas sem alteração para `art/characters/tower-archer/` como **PLACEHOLDER** de playtest (não integradas como final); revisão de animações aguarda novo plano/Gate 3; [plano antigo](archive/tower-archer-animations-plan-v2-draft.md) superseded | [Conceito v1 aprovado no Gate 1](characters/tower-archer-concept-v1.md) · [estudo Combat Ready](../../art-dev/characters/tower-archer/master/combat-ready-v2/) |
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

Diário de produção (estudos de pose, repouso v1/v2, ataques básicos v1–v3, origem e instruções de geração) movido para [archive/tower-recruit-production-log-v1.md](archive/tower-recruit-production-log-v1.md). Os arquivos citados permanecem em `art-dev/characters/tower-recruit/archive/`.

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

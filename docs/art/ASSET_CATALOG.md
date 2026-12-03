# Catálogo de assets

Inventário ART-001 do protótipo, revisão `908937a`. Abrange as fontes visuais versionadas, a arte desenhada em execução e as dependências da apresentação. Os arquivos `.import` são metadados do Godot e acompanham as 13 fontes de imagem inventariadas.

## Arquivos e uso atual

| Identificador | Fonte e formato | Resolução e características | Uso verificado |
| --- | --- | --- | --- |
| `creatures` | [art/creatures.png](../../art/creatures.png), PNG RGBA | 640 × 128, 10 colunas × 2 linhas de 64 × 64. Alfa binário. Uma pose de repouso e uma de ataque por espécie. | Integrado à arena, cartas e ficha. O marcador inicial usa o primeiro recorte como preview de editor. A arena valida altura e colunas em execução. |
| `floors` | [art/floors.png](../../art/floors.png), PNG RGBA | 432 × 168, 3 colunas × 2 linhas de 144 × 84. Alfa binário. Cada linha oferece pedra lisa, ornamento circular e ornamento estrelado. | Integrado ao TileSet da arena. Usa a origem visual (0, −8) e losango lógico 144 × 68. A variante muda por coluna a cada andar, preservando a linha. |
| Dez SVGs de criatura | [art/](../../art/), arquivos individuais do mapa abaixo | 112 × 120 cada, com fundo transparente, orientação fixa, contornos e gradientes. Arte vetorial estática. | Arquivos presentes e com importação configurada. Sem referência encontrada nas cenas, nos recursos de balanceamento ou nos scripts atuais. Finalidade futura e status formal pendentes. |
| `icon` | [icon.svg](../../icon.svg), SVG | 128 × 128 com cantos arredondados. Exibe a marca do Godot. | Configurado como ícone do aplicativo em [project.godot](../../project.godot). |

Integração. [Arena](../../scenes/Arena.cs) · [TileSet](../../scenes/Arena.tscn) · [Carta](../../scenes/SummonCard.tscn) · [Ficha](../../scenes/CreatureSheet.tscn)

## Mapa do atlas e vetores

Colunas e linhas começam em zero. A linha 0 é repouso e retrato; a linha 1 é ataque. O primeiro pixel do recorte é dado por (coluna × 64, linha × 64). `CardTint` documenta o valor-base do recurso de espécie, antes das variações de UI. As dez espécies do GDD têm as duas poses no PNG ativo.

| Coluna | Espécie | Lado | SVG presente | `CardTint` | Traço de reconhecimento no PNG |
| ---: | --- | --- | --- | --- | --- |
| 0 | Bastion | Aliado inicial | [bastion.svg](../../art/bastion.svg) | `#DBB276` | Armadura dourada, penacho azul e escudo |
| 1 | Salamander | Aliado inicial | [salamander.svg](../../art/salamander.svg) | `#F09367` | Quadrúpede baixo com chamas laranja |
| 2 | Moon Wolf | Aliado inicial | [moon_wolf.svg](../../art/moon_wolf.svg) | `#9DBBDB` | Lobo branco com sombras azuladas |
| 3 | Oracle | Aliado de descoberta | [oracle.svg](../../art/oracle.svg) | `#80DACC` | Figura ereta em teal e ouro com cajado |
| 4 | Watcher | Aliado de descoberta | [watcher.svg](../../art/watcher.svg) | `#B1A2EB` | Armadura violeta e arma alongada |
| 5 | Fenrir | Aliado de descoberta | [fenrir.svg](../../art/fenrir.svg) | `#C8D899` | Quadrúpede esverdeado e galhadas douradas |
| 6 | Wraith | Inimigo | [wraith.svg](../../art/wraith.svg) | `#C38BBC` | Espectro violeta encapuzado |
| 7 | Executioner | Inimigo | [executioner.svg](../../art/executioner.svg) | `#C98986` | Figura encapuzada em vermelho com lâmina grande |
| 8 | Crimson Eye | Inimigo | [crimson_eye.svg](../../art/crimson_eye.svg) | `#DC9876` | Olho vermelho circundado por anéis dourados |
| 9 | Bell Guardian | Chefe | [bell_guardian.svg](../../art/bell_guardian.svg) | `#EEC37F` | Grande silhueta de sino em bronze |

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

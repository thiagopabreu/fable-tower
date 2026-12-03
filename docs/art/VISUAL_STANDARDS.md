# Padrões visuais

Referência técnica do protótipo ART-001, revisão `908937a`. Os valores observados refletem a implementação. As propostas de produção ao fim dependem do Game Director.

## Resoluções, escala e perspectiva observadas

| Elemento | Configuração atual |
| --- | --- |
| Viewport | 1920 × 1080, modo de stretch `canvas_items`. É uma resolução lógica de referência. |
| Composição | 1152 × 720, proporção 8:5. O script centraliza na área do controle-pai e usa o menor fator entre largura e altura. No viewport-base, o fator local nominal é 1,5 e a composição ocupa 1728 × 1080 antes do stretch da janela. A cena raiz tem um deslocamento autoral de (−94, −3) em relação ao viewport. |
| Tabuleiro | Grade jogável 4 × 4. Uma célula tem losango lógico de 144 × 68 e passo projetado de (±72, 34). O recorte de cada tile mede 144 × 84, com origem visual de (0, −8) no TileSet. |
| Criaturas | Atlas 640 × 128, célula 64 × 64. Cada célula é desenhada no tabuleiro em um quadrado de 80 × 80 unidades locais, com exceção de Bell Guardian, com 94,4 × 94,4. Essas áreas incluem margens transparentes. |
| Cartas e ficha | Carta de 159 × 202 unidades locais. Ambas reutilizam a célula de repouso em controles de retrato redimensionados. O tamanho do controle não equivale à resolução da textura. |
| Vetores | Dez arquivos de criatura com viewport nominal de 112 × 120 e escala de importação 1.0. O ícone de aplicativo mede 128 × 128. |
| Filtragem e importação | Arena em `Nearest`. Retratos e preview de editor também usam `Nearest`. Os PNGs têm compressão sem perdas, mipmaps desligados, borda alfa corrigida na importação e alfa binário no arquivo original. A escala uniforme e os fatores 1,25 e 1,475 do sprite de tabuleiro em relação ao atlas admitem passos fracionários. |

Fontes. [Projeto](../../project.godot) · [Composição](../../main.tscn) · [Escala](../../scenes/ResponsiveLayout.cs) · [TileSet](../../scenes/Arena.tscn) · [Importação de criaturas](../../art/creatures.png.import) · [Importação de pisos](../../art/floors.png.import) · [Carta](../../scenes/SummonCard.tscn) · [Ficha](../../scenes/CreatureSheet.tscn)

## Paletas observadas

As amostras de ativos raster vêm de pixels opacos. Os valores de UI vêm do código ou das cenas e foram arredondados para RGB de 8 bits quando definidos em ponto flutuante. São referências do protótipo, sem uma paleta-mestra registrada.

| Grupo | Amostras e uso atual |
| --- | --- |
| Céu e arquitetura | Céu `#121827`, lua `#434052`, torres `#202638` e `#252D40`, janelas `#514653`, correntes `#3B3948` e `#6C5D5E`. |
| Piso | Linha fria com verdes azulados e sombras como `#2E4B55` e `#1C2931`; linha quente com vinho e sombras como `#4E3141` e `#2C1D27`. Ambas usam ornamentos em ocre ou creme. |
| Criaturas | Dourado e azul em Bastion, fogo laranja em Salamander, branco e azul frio em Moon Wolf, teal e ouro em Oracle, roxo e metal em Watcher, verde e galhadas douradas em Fenrir. Wraith é violeta, Executioner escuro com vermelho, Crimson Eye tem olho vermelho envolto em ouro, Bell Guardian usa bronze e sombras roxas. Cada célula do atlas contém de 1.187 a 1.950 RGBs opacos distintos. |
| Vida e seleção | Vida aliada `#7BD6B2` sobre `#273E44`; inimiga `#FF655E` sobre `#502B39`, com losango `#FF8272`. Contorno do realce de célula `#A4DAC3`. |
| Interface | Texto principal marfim `#F1EEE3`, cartão-base `#1C2233`, botão primário `#CFA979`, botão neutro `#283342`. Os painéis usam variações escuras da mesma família. |
| Mana e marcas | Mana em ciano e teal `#9FF9ED`, `#52BCCA`, `#287B9D` e `#57D8D1`. Marca na peça em `#FFE3AB`, moldura de oferta marcada em `#EDC18B` e brilho dourado no shader. |
| Raças e classes | Os emblemas combinam glifo 7 × 7, cor e texto. Exemplos: Automaton `#DEB879`, Elemental `#FB9466`, Bestial `#A7D899`, Sentinel `#8BCADF`, Arcanist `#B6A0ED`, Duelist `#F0C48E`. |

As cores `CardTint` por espécie estão no [Catálogo](ASSET_CATALOG.md#mapa-do-atlas-e-vetores). Elas tingem gravura e moldura da carta, com variações por estado.

Fontes. [Cenário](../../scenes/Skyline.cs) · [Arena](../../scenes/Arena.cs) · [HUD](../../scenes/ExpeditionHud.tscn) · [Mana](../../scenes/ManaCrystal.cs) · [Emblemas](../../scenes/SynergyBadge.cs) · [Carta](../../scenes/SummonCard.cs) · [Shader](../../scenes/CardGlow.gdshader)

## Tipografia e interface observadas

- A HUD busca `Segoe UI`, `Noto Sans` ou `sans-serif` para texto e `Georgia`, `Cambria` ou `serif` para títulos. As cenas de carta, ficha e fases também declaram a família serifada. Os tamanhos declarados vão de 12 a 29 unidades locais. O resultado depende das fontes do sistema.
- Molduras escuras, texto claro e cores quentes em chamadas primárias orientam a leitura. O campo de ofertas mostra custo ao lado de losango, espécie e raça ou nome da marca. O estado indisponível do botão é expresso por seu estilo desabilitado. Badges de sinergia incluem texto e contagem. A ficha usa texto para atributos e descrição.
- A peça usa o centro da célula como âncora. A caixa de desenho centraliza horizontalmente e sua borda inferior nominal fica 5 unidades abaixo da âncora, sujeita à oscilação e ao arraste. Todas as 20 células de criatura terminam na linha opaca local `y = 62` considerando o limite inferior da silhueta. A sombra elíptica fica sobre a âncora.

Fontes. [HUD](../../scenes/ExpeditionHud.tscn) · [Carta](../../scenes/SummonCard.tscn) · [Ficha](../../scenes/CreatureSheet.tscn) · [Painel de fase](../../scenes/PhasePanel.tscn) · [Arena](../../scenes/Arena.cs)

## Organização observada

Os arquivos de arte versionados estão em `art/`, com o ícone do aplicativo na raiz. Os vetores de criaturas usam nomes em inglês, minúsculas e `snake_case` correspondentes ao `SpeciesId`. Os atlas usam substantivos em inglês no plural. A revisão `908937a` renomeou as grafias em português preservando o conteúdo das imagens. A pasta `scenes/` abriga UI, cenário desenhado e o shader. `balance/` determina a ordem das espécies por `AtlasColumn` e as cores de carta. Os arquivos `.import` acompanham as imagens e referenciam o cache do Godot, mantido em `.godot/`.

## Estudo de cartas e HUD

O mockup conceitual de preparação recebeu avaliação positiva como direção de composição. A mão usa três cartas ilustradas verticais, com mana e renovação acima e a ação principal no canto oposto. *Slay the Spire* serve como referência de leitura funcional da mão, do custo e dos recursos. A arte e a composição são próprias de Fable Tower. Valores e quantidade de cartas visíveis na imagem são apenas exemplos. O acabamento de molduras, tipografia, cores, ornamentos e ícones segue pendente de decisão. [Estudo de HUD](references/preparation-hud-study.png) · [Direção artística](ART_DIRECTION.md)

## Propostas para aprovação

- Usar a preparação do piso 1 e um combate cheio como referência comparativa para aprovar contraste, hierarquia, oclusão e escala. Testar também um ambiente com fontes de sistema diferentes e, após definição dos alvos, as menores dimensões de janela.
- Registrar cores por função após a validação, incluindo vida, ação disponível, indisponível, arraste, marca, sinergia e impacto. Conferir forma ou texto como segunda pista para informações críticas.
- Registrar fonte editável, origem, licença, versão e dependências ao introduzir uma peça. Manter o vínculo explícito entre `SpeciesId`, coluna e retrato em qualquer mudança do atlas compartilhado.
- Comparar a escala fracionária atual e uma alternativa de escala inteira em jogo, considerando nitidez da pixel art e o tamanho disponível para a HUD. Uma alteração do contrato do atlas ou da composição depende de aprovação e validação com desenvolvimento.

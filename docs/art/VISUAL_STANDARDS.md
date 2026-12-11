# Padrões técnicos de assets

Contratos técnicos de assets do Fable Tower. Identidade, perspectiva, critérios de aprovação e governança artística estão na [Art Bible](ART_BIBLE.md); a técnica para novos assets (2D estilizado e ilustrativo) está em [AD-002](ART_DECISIONS.md#ad-002--técnica-de-renderização-2d-estilizado-e-ilustrativo). Contratos de integração com o código estão em [system-contracts.md](../architecture/system-contracts.md). Alterações nos contratos técnicos de integração devem ser avaliadas com o Architect e o Developer.

## Regras independentes de técnica

| Regra | Definição |
| --- | --- |
| Referência primária | Master aprovado e versionado do personagem, com hash registrado na ficha de identidade. |
| Consistência | Identity Lock obrigatório: anatomia, proporções, paleta, equipamentos, escala e perspectiva coerentes com o Master (Art Bible, caps. 9 e 16). |
| Âncora | Definida na ficha de identidade individual. |
| Validação | Comparação visual e técnica com as referências aprovadas, em escala real de jogo. |

Resolução, frames, direções, rig, shaders e orçamento técnico dos novos assets serão definidos no piloto do Arqueiro da Torre (AD-002) e registrados aqui depois da aprovação.

## Contrato do runtime atual (legado pixel art)

> **Contrato do runtime atual / legado pixel art, a revisar após o piloto.** As seções a seguir, até "Tipografia e interface observadas", descrevem a implementação ART-001 (revisão `908937a`) e os pacotes pixel art já produzidos. Continuam válidas para manter e integrar esses assets; não são padrão para novos assets (AD-002).

Parâmetros dos pacotes pixel art existentes (Recruta, Mago de Fogo, Arqueiro v1/v2, VFX em sprite): frame nativo de 64 × 64 por quadro de criatura, PNG RGBA com fundo transparente e alfa binário, filtragem `Nearest`, mipmaps desativados salvo decisão técnica aprovada e paleta individual aprovada do personagem.

### Resoluções, escala e perspectiva observadas

| Elemento | Configuração atual |
| --- | --- |
| Viewport | 1920 × 1080, modo de stretch `canvas_items`. É uma resolução lógica de referência. |
| Composição | 1152 × 720, proporção 8:5. O script centraliza na área do controle-pai e usa o menor fator entre largura e altura. No viewport-base, o fator local nominal é 1,5 e a composição ocupa 1728 × 1080 antes do stretch da janela. A cena raiz tem um deslocamento autoral de (−94, −3) em relação ao viewport. |
| Tabuleiro | **Estado atual:** grade de losangos visível em preparação e combate; a Art Bible (cap. 8) pede grade oculta no combate, mudança futura. Grade jogável 4 × 4. Uma célula tem losango lógico de 144 × 68 e passo projetado de (±72, 34). O recorte de cada tile mede 144 × 84, com origem visual de (0, −8) no TileSet. |
| Criaturas | Atlas 640 × 128, célula 64 × 64. Cada célula é desenhada no tabuleiro em um quadrado de 80 × 80 unidades locais, com exceção de Bell Guardian, com 94,4 × 94,4. Essas áreas incluem margens transparentes. |
| Cartas e ficha | Carta de 159 × 202 unidades locais. Ambas reutilizam a célula de repouso em controles de retrato redimensionados. O tamanho do controle não equivale à resolução da textura. |
| Vetores | Dez arquivos de criatura com viewport nominal de 112 × 120 e escala de importação 1.0. O ícone de aplicativo mede 128 × 128. |
| Filtragem e importação | Arena em `Nearest`. Retratos e preview de editor também usam `Nearest`. Os PNGs têm compressão sem perdas, mipmaps desligados, borda alfa corrigida na importação e alfa binário no arquivo original. A escala uniforme e os fatores 1,25 e 1,475 do sprite de tabuleiro em relação ao atlas admitem passos fracionários. |

Fontes. [Projeto](../../project.godot) · [Composição](../../main.tscn) · [Escala](../../scenes/ResponsiveLayout.cs) · [TileSet](../../scenes/Arena.tscn) · [Importação de criaturas](../../art/prototype/creature-atlas.png.import) · [Importação de pisos](../../art/prototype/floor-tiles.png.import) · [Carta](../../scenes/SummonCard.tscn) · [Ficha](../../scenes/CreatureSheet.tscn)

### Paletas observadas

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

### Tipografia e interface observadas

- A HUD busca `Segoe UI`, `Noto Sans` ou `sans-serif` para texto e `Georgia`, `Cambria` ou `serif` para títulos. As cenas de carta, ficha e fases também declaram a família serifada. Os tamanhos declarados vão de 12 a 29 unidades locais. O resultado depende das fontes do sistema.
- Molduras escuras, texto claro e cores quentes em chamadas primárias orientam a leitura. O campo de ofertas mostra custo ao lado de losango, espécie e raça ou nome da marca. O estado indisponível do botão é expresso por seu estilo desabilitado. Badges de sinergia incluem texto e contagem. A ficha usa texto para atributos e descrição.
- A peça usa o centro da célula como âncora. A caixa de desenho centraliza horizontalmente e sua borda inferior nominal fica 5 unidades abaixo da âncora, sujeita à oscilação e ao arraste. Todas as 20 células de criatura terminam na linha opaca local `y = 62` considerando o limite inferior da silhueta. A sombra elíptica fica sobre a âncora.

Fontes. [HUD](../../scenes/ExpeditionHud.tscn) · [Carta](../../scenes/SummonCard.tscn) · [Ficha](../../scenes/CreatureSheet.tscn) · [Painel de fase](../../scenes/PhasePanel.tscn) · [Arena](../../scenes/Arena.cs)

## Organização e convenção de nomes

Padrão aprovado pelo Game Director em 2026-12-09 (D1 a D8). Vale para personagens, cenário, VFX e qualquer asset novo.

```
art/                              runtime: só o que o jogo carrega (READY/INTEGRATED)
  characters/<slug>/<clip>/       sheet.png · animation.json · frames/NN.png
  vfx/<efeito>/                   mesmo padrão dos clipes (destino da frente de VFX)
  environment/                    tiles e fundos futuros
  prototype/                      creature-atlas.png · floor-tiles.png (legado em uso)
art-dev/                          desenvolvimento, com .gdignore (o Godot não importa)
  characters/<slug>/              concept/ · master/ · previews/ · source/animations-vN/ · archive/
  vfx/<efeito>/  environment/     concept/ · previews/ · source/ · archive/
  archive/prototype/svg/          vetores do protótipo sem uso
docs/art/                         somente .md; exceção: imagens de referência em references/
```

| Regra | Definição |
| --- | --- |
| Caixa e idioma | kebab-case ASCII minúsculo, sem acento, com termos técnicos em inglês (`idle`, `run`, `basic-attack`, `special-attack`, `hit`, `death`, `concept`, `master`, `sheet`, `preview`, `board`). O português fica na prosa e nos nomes de exibição. `snake_case` só em código e JSON (`special_attack`) e em módulos Python. |
| Slug | `SpeciesId` em kebab-case: `tower-recruit`, `fire-mage` (este provisório até o Game Design definir o `SpeciesId`). |
| Arquivos em `art-dev/` e documentos | `<slug>-<assunto>-v<N>[-<qualificador>][-<NN>].<ext>`, versão obrigatória. Ex.: `fire-mage-master-v1.png`, `tower-recruit-run-v1-preview.gif`, `docs/art/characters/fire-mage-master-v1.md`. |
| Qualificadores | `-sheet`, `-preview` (GIF), `-board` (prancha), `-pose` e `-NN` (quadro, a partir de `00`). Sem dimensão (`-256x64`) nem estado (`-aprovado`) no nome; o estado fica no catálogo. |
| Runtime sem versão | `art/` não leva versão no caminho. Versão e hash do Master ficam em `animation.json` e no [catálogo](ASSET_CATALOG.md#localização-dos-pacotes). Uma v2 substitui a v1 no mesmo caminho e a v1 vai para `art-dev/.../archive/`. |
| Importação | Mover arquivos de `art/` junto com o `.import` ou pelo editor Godot, para preservar o UID. |

O ícone do aplicativo fica na raiz. A pasta `scenes/` abriga UI, cenário desenhado e o shader. `balance/` determina a ordem das espécies por `AtlasColumn` e as cores de carta. Os arquivos `.import` acompanham as imagens e referenciam o cache do Godot, mantido em `.godot/`.

## Estudo de cartas e HUD

Direção de cartas e HUD: caps. 12 e 13 da [Art Bible](ART_BIBLE.md). O [estudo de HUD de preparação](references/preparation-hud-study.png) é um **estudo conceitual; não fixa layout (Art Bible cap. 13)**. Seu registro histórico está em [Direção artística — histórico](ART_DIRECTION.md#baseline-histórico-do-protótipo).

## Emenda à regra A11 (teto aditivo): magia de render moderno

Aprovada pelo Game Director em 2026-12-09, em caráter experimental, para o VFX cinematográfico da Bola de Fogo ([nota](vfx/fireball-cinematic-v1.md)).

- Camadas de pixel art: o teto aditivo continua em **0,30** (regra A11 original, sem mudança).
- Camadas de magia em render moderno (brilho, rastro, vórtice, onda, fumaça, partículas): teto aditivo **0,60**.
- Flash de 1 quadro: pode chegar a **0,75**, só nesse quadro; depois vale 0,60.
- ReducedMotion: teto global **0,45**; flash a 0,5x; luzes sem pulso.
- Luz sobre criaturas: no máximo **50%** da energia da luz do chão, em cor âmbar pouco saturada (~#FFC890); desvio de matiz do alvo visado em até 15 graus.
- Branco puro só em 1 quadro e nunca sobre o rosto ou capuz do alvo. Barras de vida e silhuetas das criaturas permanecem legíveis e sem luz.
- **Extensão (2026-12-10):** o Game Director aprovou os mesmos tetos (0,60; flash 0,75 em 1 quadro; ReducedMotion 0,45) para as camadas de render moderno de **disparos físicos** (Disparo Preciso e Disparo do Caçador, [conceito](vfx/archer-shots-concept-v1.md)). O alvo artístico desses disparos continua mais baixo: até 0,50, e flash até 0,60.

## Propostas para aprovação (ART-001; revisar após o piloto)

- Usar a preparação do piso 1 e um combate cheio como referência comparativa para aprovar contraste, hierarquia, oclusão e escala. Testar também um ambiente com fontes de sistema diferentes e, após definição dos alvos, as menores dimensões de janela.
- Registrar cores por função após a validação, incluindo vida, ação disponível, indisponível, arraste, marca, sinergia e impacto. Conferir forma ou texto como segunda pista para informações críticas.
- Registrar fonte editável, origem, licença, versão e dependências ao introduzir uma peça. Manter o vínculo explícito entre `SpeciesId`, coluna e retrato em qualquer mudança do atlas compartilhado.
- Comparar a escala fracionária atual e uma alternativa de escala inteira em jogo, considerando nitidez da pixel art e o tamanho disponível para a HUD. Uma alteração do contrato do atlas ou da composição depende de aprovação e validação com desenvolvimento.

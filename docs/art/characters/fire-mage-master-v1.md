# Mago de Fogo — Master Sprite v1

> **Status (2026-12-11):** legado pixel art — referência de identidade preservada ([AD-002](../ART_DECISIONS.md#ad-002--técnica-de-renderização-2d-estilizado-e-ilustrativo)).

**APPROVED · Gate 2.** O Game Director aprovou o [Master Sprite v1](../../../art-dev/characters/fire-mage/master/fire-mage-master-v1.png) após o [Art Concept v2](fire-mage-concept-v2.md). O PNG v1 é a referência canônica de todos os quadros do Mago de Fogo. Uma alteração da referência exige autorização explícita do Game Director.

![Comparação na escala nativa, ampliada e sobre o piso da arena.](../../../art-dev/characters/fire-mage/previews/fire-mage-master-v1-board.png)

| Propriedade | Referência aprovada |
| --- | --- |
| Tela | 64 × 64 px, PNG RGBA, alfa 0 ou 255 |
| Silhueta | 1.184 pixels opacos, de (11, 7) a (51, 62), inclusive |
| Pivô e âncora no tabuleiro | (32, 60), com origem no canto superior esquerdo. Fica entre os apoios das botas, próximo ao pé dianteiro. |
| Paleta | 40 cores opacas. O PNG contém a paleta completa. O manto usa tijolo `#96332E` e `#D15B3D`, a túnica usa índigo `#3B324B` e `#544361`, o bronze alcança `#E5AF5B` e a chama alcança `#FFF2A1`. |
| SHA-256 | `e9179657f56b35ff1acfb3d4d3c5e2c0eeb8253818fd515c371b6d04b973890b` |

A vista elevada mostra o topo do cabelo, o ombro sob o manto e o corte claro do caderno junto ao quadril. Os apoios das botas ficam em alturas diferentes. A haste do cajado, à esquerda da imagem, termina em dois aros abertos em torno da brasa. À direita, o mago olha para a chama sobre a palma. Os aros se reconhecem pelo contorno e pelos vãos, com as graduações do instrumento simplificadas na escala nativa.

A prancha reproduz o PNG em escala nativa e a 5× com filtragem Nearest. A composição lateral usa os [tiles do protótipo](../../../art/prototype/floor-tiles.png) e uma área de 80 × 80 unidades para o personagem numa montagem para avaliação de contraste.

## Ficha de identidade visual · Identity Lock v1

| Característica protegida | Variação permitida com o movimento |
| --- | --- |
| Humano adulto, cachos escuros com têmporas grisalhas, pele morena e barba curta. O cabelo tem volume acima da testa. | Cabeça e pescoço podem acompanhar a ação. Preservar a largura da cabeça, o volume dos cachos e o recorte das têmporas nas partes visíveis. |
| Ombros cobertos pelo manto assimétrico de ponta longa, vermelho-tijolo sobre túnica índigo. As pernas ficam parcialmente cobertas e as botas aparecem abaixo da barra. | O manto pode seguir o giro do tronco e a túnica pode abrir espaço para o passo. Manter o comprimento de cada peça e a diagonal do manto sobre o peito. |
| Cajado de madeira na mão direita, à esquerda de quem vê. Dois aros de bronze envolvem uma brasa. Na mão esquerda, palma aberta e pequena chama em repouso. | O cajado acompanha o punho como uma peça rígida. Os vãos entre os aros mudam com a projeção. A chama pode oscilar e mudar de forma conforme a pose aprovada. |
| Caderno de couro preso à cintura no lado da mão livre, com borda clara das páginas. | O caderno acompanha o quadril. A manga ou a túnica podem encobri-lo parcialmente. |
| Na pose de referência a figura ocupa 56 px de altura, do cabelo à bota dianteira. A câmera mostra o topo do cabelo e dos ombros e separa em profundidade as duas botas. | Flexão de joelhos, inclinação do tronco e encurtamento pela perspectiva alteram a altura aparente. Manter escala corporal, vista elevada em ¾, lateralidade e pivô em todos os quadros. |

**Paleta canônica.** Os 40 valores RGB abaixo vêm de pixels com alfa 255 do PNG v1. Para escolher luz e sombra de um material, amostrar a região correspondente no Master.

```text
#201A26 #211D2E #302336 #342327 #361E26 #3B324B #40344F #41282C
#493236 #542128 #544361 #563323 #613831 #624043 #715C79 #76282B
#78524E #7B4E2B #834933 #922D26 #96332E #9C7570 #A3713B #A85F3B
#B44735 #BDA3A0 #C78248 #C89046 #CC4129 #D15B3D #E3A25D #E5AF5B
#E7CEBE #E97D46 #F0C486 #FA6724 #FF9C29 #FFCD44 #FFDA88 #FFF2A1
```

## Produção

O Artist forneceu a [prancha aprovada](../../../art-dev/characters/fire-mage/concept/fire-mage-concept-v2.png) diretamente à ferramenta integrada ImageGen. A preparação com System.Drawing usou recorte de alfa, amostragem na grade nativa, redução de paleta e ajustes de pixels nas têmporas, aros, caderno, tecidos e chama. Dimensões, distribuição do alfa, contagem de cores e hash foram conferidos no PNG entregue. Licença específica do arquivo não registrada.

<details>
<summary>Prompt de produção</summary>

Edit the supplied approved concept plate into one tiny detailed 64-by-64 medieval tactics game character sprite, all on genuine transparent alpha. Use the entire reference for identity; output only the single full-body scholar from the left portion, no object detail inset. Restage him in a more pronounced elevated oblique 3/4 camera like a strategy game unit on a diamond board. Show the top of his dark curly hair, clear grey temples, top planes of both shoulders and book, shortened robe and offset visible feet. A warm brown human face with cropped salt-and-pepper beard in profile 3/4 looking down toward his open palm to the viewer right. Faithful asymmetric large BRICK-RED mantle slung over the viewer-left shoulder cutting a long point over the indigo robe, ivory lining, brown boots and a closed small leather notebook with ivory pages at hip viewer right. Viewer-left hand grips dark wood vertical staff showing OPEN armillary hoops made of bronze slanting in two directions around an ember with visible gaps; viewer-right open palm held to side underneath a restrained floating orange flame with golden core, tiny gap. Frame the entire figure centered, full silhouette with generous air around it. Very small coarse crisp pixel art, true square pixel clusters, polished readable strategy-game miniature like magnification of a native 48x55 pixel figure placed inside a 64x64 canvas. No large head caricature, no tiny particle clutter, no painterly strokes, no writing, no scenery, no floor, no shadow, no other object. Limited ramp of colors, selective colored dark edges, legible shadows in grouped masses. Use natural adult proportions, sufficient contrast in materials and outer contour.

</details>

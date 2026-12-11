# Arqueiro da Torre — Master Sprite v1

> **Status (2026-12-11):** legado pixel art — referência de identidade preservada ([AD-002](../ART_DECISIONS.md#ad-002--técnica-de-renderização-2d-estilizado-e-ilustrativo)).

**HISTÓRICO · aprovação anterior do Gate 2.** O Game Director aprovou o [Master Sprite v1](../../../art-dev/characters/tower-archer/master/tower-archer-master-v1.png) após o [Art Concept v1](tower-archer-concept-v1.md). A [Master Sprite v2 e seu Identity Lock](tower-archer-master-v2.md) são a referência canônica vigente de aparência, postura e equipamentos. As medidas e decisões abaixo documentam a v1.

**Histórico da revisão.** Master v1 e [candidata v3](../archive/tower-archer-master-v3-candidate.md) serviram como referências de identidade durante a reconstrução da postura. O Game Director escolheu a Guarda Escalonada entre os três estudos de Combat Ready Idle e aprovou sua consolidação como Master v2. O pacote de animações produzido com a v1 está documentado no [registro v1](tower-archer-animations-v1.md).

![Arqueiro ampliado cinco vezes, em tamanho nativo e sobre os tiles da arena entre o Recruta e o Mago.](../../../art-dev/characters/tower-archer/previews/tower-archer-master-v1-board.png)

| Propriedade | Referência v1 |
| --- | --- |
| Tela | 64 × 64 px, PNG RGBA de 8 bits por canal. Alfa 0 ou 255. |
| Silhueta | 1.108 pixels opacos em uma região conexa de oito vizinhos. Limites inclusivos de (11, 4) a (52, 61), com 42 × 58 px. |
| Âncora de chão e pivô de alinhamento propostos | (35, 56), medidos a partir do canto superior esquerdo, com X para a direita e Y para baixo. O ponto fica entre a bota dianteira, à esquerda da imagem, e a bota recuada, à direita. |
| Paleta | 31 cores opacas. Couro castanho `#855039`, madeira clara `#DDA057`, camisa verde-petróleo `#48605B`, pelo do focinho `#F4D8AB` e laço verde `#7C8961`. |
| SHA-256 | `777e5ac07557bbe5bd9ffeaea40164d441314b0923a36363c23e3607395ed871` |

## Leitura na escala de jogo

O arco de freixo fica à esquerda do corpo. A empunhadura cruza a palma e o antebraço passa à frente da corda. A silhueta fecha dois vãos transparentes entre madeira e corda, um acima da mão e outro abaixo. A marca escura do olho, o focinho claro e os dois pincéis pretos projetados acima da cabeça identificam o caracal. A trança cruza o colete até o laço verde. O topo dos ombros e da aljava e o desnível entre as botas sustentam a vista elevada em ¾.

Na comparação a 1×, o crescente se lê entre a espada oblíqua do Recruta e o cajado vertical do Mago. As três figuras usam a mesma escala de pixels. No colete, o remendo recebe um par de pontos claros. Na aljava, as penas formam um grupo curto junto ao quadril. A ampliação a 5× na prancha usa vizinho mais próximo. A composição utiliza os [tiles do piso do protótipo](../../../art/prototype/floor-tiles.png).

## Ficha de identidade visual · Identity Lock v1

| Traço protegido | Variação permitida em movimento |
| --- | --- |
| Caracal humanoide adulto e esguio. Focinho curto de pelagem clara, marcas escuras em volta dos olhos e duas orelhas altas com pincéis pretos. | O giro da cabeça altera quanto se vê do focinho e da orelha distante. Os pincéis acompanham as orelhas. Preservar o perfil felino e a proporção entre cabeça, focinho e tronco. |
| Trança única cor de carvão sobre o peito, alcançando a cintura e presa por uma tira verde. | A trança pode oscilar e passar à frente do colete. Manter a raiz, o comprimento e o laço na extremidade. |
| Colete curto de couro castanho com remendo costurado no peito, camisa verde-petróleo de mangas enroladas, protetor de couro no antebraço do arco, calça carvão e botas curtas. | Ombros e mangas acompanham a ação dos braços. A costura acompanha o painel do colete e pode ficar oculta pelo braço ou pela trança. O protetor acompanha sempre o antebraço do arco. |
| Arco de freixo claro com empunhadura escura. Na pose canônica a mão que o sustenta aparece à esquerda da imagem. Aljava curta junto ao quadril desse lado, com penas claras acima da abertura. | O arco gira com a mão e a tensão altera a curva das lâminas e a posição da corda. Conservar o vínculo entre pontas, corda e empunhadura e a lateralidade de arco e aljava. A mão livre pode deixar a cintura. |
| Escala de repouso de 58 px das pontas das orelhas à sola dianteira. Tronco centrado entre as botas, pés separados em profundidade. Vista elevada em ¾ compatível com o tabuleiro. | A passada, o giro e a flexão alteram a caixa aparente. Preservar proporções, altura de câmera, contato com o chão e escala do corpo na tela de 64 × 64 px. |
| Massas ocres no rosto, castanhas no couro, verde-petróleo nas mangas e carvão na trança e nas pernas. Focinho e arco concentram os acentos claros. | A distribuição de luz e sombra acompanha o volume de cada material usando os tons abaixo. Manter a grade nativa e a nitidez dos contornos. |

**Paleta canônica.** Os 31 valores RGB abaixo foram lidos dos pixels de alfa 255 do Master v1. Para cada material, amostrar sua região no PNG.

```text
#17151E #23353A #28232B #31353C #32222A #34464A #352D34 #3D2D31
#47434A #48605B #493B42 #4D2E2B #503E42 #555F43 #5C4B4D #5F5660
#638076 #693C2D #774B38 #7C8961 #855039 #94795D #A16540 #B88669
#BE7A47 #C1A480 #DCAB84 #DDA057 #F0B86C #F4D8AB #FAE9C9
```

## Origem e acabamento

O Artist forneceu a [prancha aprovada do Arqueiro](../../../art-dev/characters/tower-archer/concept/tower-archer-concept-v1.png) diretamente à ferramenta integrada ImageGen para preparar a figura isolada. A finalização em System.Drawing e JavaScript reamostrou a figura na grade de 64 × 64 px, binarizou o alfa e limitou as cores às rampas dos materiais. Ajustes locais definiram o olhar, as bordas das orelhas, os gomos da trança, a costura, as penas da aljava e os pontos de luz do arco. A validação releu o PNG salvo e mediu o alfa, os limites, a paleta e o hash. Licença específica do arquivo sem registro.

<details>
<summary>Prompt de produção</summary>

Edit this approved Fable Tower character concept into the single full-body pixel sprite of the archer on the LEFT of the supplied plate. Transparent alpha with absolutely no ground shadow. Preserve the SAME specific caracal man, long charcoal braid tied at waist level in faded green, ochre pelt with pale muzzle, two distinct pointed tall ears tipped with single black tufts, smug side glance facing viewer right. Sleeves rolled up on deep petrol teal shirt, simple short chestnut patched leather waistcoat, straight charcoal trousers and brown worn ankle boots. Little hip quiver carrying three cream-fletched arrows. Make a strong ELEVATED OBLIQUE THREE-QUARTER view from above, showing crown, shoulders, roll of quiver and tops of offset boots. Draw the actual unit at low definition, around 42 pixels wide and 56 pixels tall, on an imagined true 64 square-pixel grid, then nearest upsample. Use chunky deliberate pixel clusters, no smooth transitions, controlled palette of about 28 color swatches, crisp stepped outlines and natural adult proportions, like a medieval strategy board unit. Enlarge head slightly enough to read the caracal muzzle, eyebrow and tufted ears. Pose with planted feet widely balanced and offset in depth, free hand hooked into belt. In the OTHER hand extended to viewer left, hold ONE single clean readable medium-sized pale ash wooden bow offset away from the silhouette. Give the bow two similar-length halves, central hand grip, clear continuous curved wooden stave and one visible continuous string between the two tips across open space. Camera sees the bow crescent fully; both string & stave separated at least 3 native pixels except near tips. No arrow nocked or shooting pose. One adult humanoid ONLY. No framing, portrait inset, props outside character, UI, labels, text, scenery, feet shadow, glow or dither. All equipment and both ears and boots completely inside frame.

</details>

# Arqueiro da Torre — Master Sprite v2

> **Status (2026-12-11):** legado pixel art — referência de identidade preservada ([AD-002](../ART_DECISIONS.md#ad-002--técnica-de-renderização-2d-estilizado-e-ilustrativo)) e **referência de pose do piloto 2D ilustrativo** do Arqueiro da Torre ([AD-003](../ART_DECISIONS.md#ad-003--pose-de-referência-do-piloto-do-arqueiro-da-torre)).

**APPROVED · Gate 2.** O Game Director aprovou a **Guarda Escalonada** como Combat Ready Idle. O PNG abaixo é a referência canônica de aparência e a pose de partida e retorno do personagem. Uma alteração dessa referência requer autorização explícita do Game Director.

![Master oficial v2 em tamanho nativo](../../../art-dev/characters/tower-archer/master/tower-archer-master-v2.png)

| Propriedade | Valor canônico |
| --- | --- |
| Arquivo | [tower-archer-master-v2.png](../../../art-dev/characters/tower-archer/master/tower-archer-master-v2.png) |
| SHA-256 | `1b56eda1c6f310191da407bdece9102c97e9ba49c8b8598138eca95098648e01` |
| Formato | PNG RGBA, 64 × 64 px, 8 bits por canal. Alfa binário, 0 ou 255. |
| Silhueta | 990 pixels opacos, conexos por oito vizinhos. Caixa inclusiva de (18, 5) a (60, 60), com 43 × 56 px. |
| Pivô e âncora de chão | (35, 56), em coordenadas nativas desde o canto superior esquerdo, X para a direita e Y para baixo. Alinhar os quadros por esse ponto no tabuleiro. |
| Perspectiva | ¾ elevada. O topo da cabeça, os ombros, a boca da aljava e o desnível entre as botas situam o personagem sobre o piso. |
| Amostragem | Grade nativa de 64 × 64. Em ampliações, usar Nearest Neighbor. |

## Postura canônica

As botas ocupam profundidades diferentes, com peso repartido e joelhos discretamente flexionados. O peito se volta para o adversário e o olhar segue para o alto e a direita do tabuleiro. O braço do arco fica semiflexionado à frente do tronco. A mão livre fica visível sobre o ventre. A corda forma um segmento reto entre as pontas do arco em repouso. As flechas permanecem na aljava.

**Lateralidade na imagem.** A mão do arco aparece à direita, com o protetor de couro nesse antebraço. A aljava curta ocupa o quadril do mesmo lado. A mão do disparo aparece à esquerda e pode alcançar as penas pela frente do ventre. Conservar essas relações ao articular os membros. A [prancha aprovada](../../../art-dev/characters/tower-archer/master/combat-ready-v2/master-candidate-v1-review.png) mostra a candidata idêntica à v2 a 5×, a 1× e sobre o piso.

## Identity Lock v2

| Traço protegido | Variação admitida em movimento |
| --- | --- |
| Caracal humanoide adulto e esguio. Rosto ocre, focinho curto e claro, marcas escuras ao redor dos olhos, duas orelhas altas com pincéis pretos. | Cabeça e orelhas podem girar e revelar planos diferentes. Manter o perfil felino, as proporções e a direção do olhar coerentes com a ação. |
| Trança única cor de carvão sobre o peito, com tira verde à altura da cintura. | A trança pode oscilar e cobrir parte do colete. Preservar raiz, comprimento e laço. |
| Colete curto de couro castanho com remendo costurado, camisa verde-petróleo de mangas enroladas, protetor no antebraço do arco, calça carvão e botas curtas. | Dobras, ombros e costura acompanham o corpo. As partes sobrepostas voltam a ocupar sua posição na Guarda Escalonada. |
| Arco de freixo claro, empunhadura escura e corda contínua. Aljava de couro com penas claras e borda escura no quadril à direita da imagem. | O arco acompanha a mão e a corda muda de forma consoante o movimento. Manter a empunhadura ligada à palma e as penas distinguíveis da madeira na escala nativa. |
| Cabeça, tronco e pernas mantêm a escala e o volume da v2. A luz incide de cima e da esquerda, com sombras agrupadas e contorno seletivo. | Flexão, rotação e transferência de peso podem mudar a caixa da silhueta. Conservar a altura da câmera, os apoios e a leitura dos materiais. |

### Paleta de 31 cores

Valores RGB dos pixels opacos do PNG oficial. As mangas usam a família do verde-petróleo `#48605B`, o couro usa castanhos como `#855039`, a madeira clara recebe `#DDA057`, o focinho recebe `#F4D8AB` e a tira verde da trança usa `#7C8961`.

```text
#17151E #23353A #28232B #31353C #32222A #34464A #352D34 #3D2D31
#47434A #48605B #493B42 #4D2E2B #503E42 #555F43 #5C4B4D #5F5660
#638076 #693C2D #774B38 #7C8961 #855039 #94795D #A16540 #B88669
#BE7A47 #C1A480 #DCAB84 #DDA057 #F0B86C #F4D8AB #FAE9C9
```

## Origem e versão

O Artist recompôs os materiais e os traços da [Master v1 histórica](tower-archer-master-v1.md) na grade nativa. O Game Director escolheu a [proposta 1](../../../art-dev/characters/tower-archer/master/combat-ready-v2/proposal-1.png). O acabamento alterou 29 pixels da aljava para distinguir as penas da lâmina inferior. O Animator revisou a candidata no piso e confirmou a continuidade da pose escolhida. O PNG promovido a v2 é idêntico, byte a byte, à [candidata aprovada](../../../art-dev/characters/tower-archer/master/combat-ready-v2/master-candidate-v1.png).

O estudo e o acabamento utilizaram ferramentas determinísticas em Python. As referências externas orientaram a postura e a linguagem corporal; a origem e a licença específica dessas imagens não foram informadas. As decisões e os gates constam no [registro de continuidade](tower-archer-neutral-idle-continuity.md).

# Arqueiro da Torre · Combat Ready Idle

**PROPOSED · Gate 2.** Três estudos estáticos de 64 × 64 aguardam escolha pelo Game Director. A [prancha](combat-ready-study-v2-board.png) mostra cada opção a 5× com Nearest Neighbor, a 1× e sobre o piso da arena. O Master oficial continua sendo a [v1](../tower-archer-master-v1.png).

| Estudo | Estrutura e avaliação conjunta de Artist e Animator |
| --- | --- |
| [1 · Escalonada](proposal-1.png) | Peso repartido entre pés em profundidades diferentes. A mão livre aparece sobre o ventre, separada da empunhadura. Recomendada pela clareza do gesto inicial e pela possibilidade de retornar aos mesmos apoios. No piso a 1×, as penas da aljava têm luminosidade próxima à madeira. |
| [2 · Ancorada](proposal-2.png) | Base compacta, peso recuado e cotovelo próximo às costelas. A diagonal mais larga à frente da cintura deixa a guarda sustentável. A mão livre recolhida deverá continuar visível sobre o colete ao alcançar a aljava. |
| [3 · Passo à frente](proposal-3.png) | O peito se projeta sobre o apoio dianteiro, com mais espaço entre os braços. É a opção de maior intenção ofensiva. A arma já começa mais alta, o que reduz o contraste disponível para a elevação. |

A produção articulou e recompôs traços do Master v1 e desenhou apoios, dedos e aljava na paleta nativa. As referências externas orientaram a linguagem corporal. A [continuidade](../../../../../docs/art/characters/tower-archer-neutral-idle-continuity.md) identifica sua origem e as decisões de lateralidade. Os três sprites utilizam as 31 cores canônicas. O Animator avaliou a continuidade a partir das poses estáticas.

| PNG | SHA-256 |
| --- | --- |
| proposal-1.png | `e18bbe453210a66d6fbf0ac9d366571b704fb41297d0ee111611fea5917aac3e` |
| proposal-2.png | `6e873465e7e5132974792fcc64cbd593970b0ba32000b310a97fb32f16323908` |
| proposal-3.png | `ef5f58f641b71bf91e7532df988307b8df747cdfe5a2a49bcd1db09f394a96b5` |
| combat-ready-study-v2-board.png | `bf8f99ae3e43f503a233a86fe78a28551ec2aac2b2466535875a44a62de36c35` |

O [exportador do estudo](../../source/combat-ready-v2/combat_ready_study_v2.py) confere o hash canônico do Master v1 e usa criação exclusiva para os quatro PNGs no diretório deste estudo.

## Master candidata · Guarda Escalonada

O Game Director aprovou a proposta 1. A candidata abaixo mantém a pose aprovada e ajusta localmente 29 pixels da aljava para separar as penas claras da madeira no tabuleiro. O Animator revisou a candidata a 1× e no piso, confirmando a leitura dos apoios, das mãos, da empunhadura e da corda em repouso.

- [Master candidata 64 × 64](master-candidate-v1.png)
- [Comparação Master v1 / pose aprovada / candidata, ampliação 5× e tabuleiro](master-candidate-v1-review.png)
- Status: **PROPOSED · aguarda aprovação final do Game Director**. A Master oficial continua v1.
- SHA-256 candidata: `1b56eda1c6f310191da407bdece9102c97e9ba49c8b8598138eca95098648e01`.
- SHA-256 prancha: `8a18eae2e4d4880797f7c13edafd1b11ddd20c3099f7cb3f3e3f7015766fecd3`.

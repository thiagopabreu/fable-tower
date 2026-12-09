# J2.4 — Roteiro para comparar composições

**Status:** PROPOSED. O [protocolo J1](playtest-protocol.md) define como fixar a seed, registrar a partida e medir o combate. As fichas abaixo usam o [catálogo e os custos conferidos na J2.2](j2-synergy-compositions.md). A referência histórica fixada neste roteiro usa o [bônus de ataque por proximidade da J1](design-decisions.md#piece-synergy-system). A [expedição atual](synergy-system.md) conta duas espécies distintas sem considerar distância. O primeiro efeito para essa regra, seus valores e destinatários aguardam aprovação.

## Estado comum para as três fichas

1. Use como referência J1 o commit `2b36d8ffec8de686512049a76229fbdb409df4ca`, Godot 4.7.2 .NET e SDK .NET 10. Configure **Reproducibility → Expedition Seed** na raiz **Tower** da cena principal e registre a plataforma. Comece em `1711` como seed candidata. Registre a seed efetivamente usada em cada ficha.
2. Refaça o mesmo percurso com o Bastion inicial vivo e escolha descoberta ao vencer, até encontrar um andar cuja mão permita recrutar **Watcher, Bastion ou Moon Wolf**, em pelo menos 3 de mana e com os mesmos inimigos nas três repetições. Registre o andar e a sequência de compras, rerolls, posições e recompensas até esse ponto. Descoberta sorteia uma espécie e a seed candidata não garante acesso a Watcher nem a mão desejada. Se o estado não puder ser reproduzido, procure outra seed ou marque o conjunto como indisponível para comparação controlada.
3. Antes da compra final, copie para **cada ficha** a versão, seed, andar, mana, ofertas em ordem com marcas, inimigos com espécie, célula e HP inicial, e aliados com espécie, HP, marca e célula. Use duas casas aliadas adjacentes da frente, numeradas da esquerda para a direita. Preserve o mesmo Bastion inicial, com o mesmo HP e marca, em **frente 2**. A segunda unidade vai para **frente 3**. Compre somente a unidade indicada para a ficha e não faça rerolls depois do estado comum.

## Fichas de formação

| Ficha | Campos da partida | Formação e compra | Expectativa de ativação |
| --- | --- | --- | --- |
| A · Par de espécies | Versão, seed, andar, mana, ofertas/marcas e inimigos do estado comum. Anote a marca do Watcher comprado. | Bastion em frente 2 e Watcher em frente 3. Watcher custa 3 de mana. | J1: os dois vizinhos qualificam por Automaton no início. J2 em estudo: duas espécies Automaton atingem o limiar. |
| B · Duplicata | Registre os mesmos campos do estado comum. Anote a marca do segundo Bastion. | Bastion inicial em frente 2 e outro Bastion em frente 3. Custo de 2. | J1: a duplicata adjacente qualifica por Automaton e Sentinel, com um único bônus por unidade. J2 em estudo: uma espécie só, limiar não atingido. |
| C · Composição alternativa | Registre os mesmos campos do estado comum. Anote a marca do Moon Wolf. | Bastion em frente 2 e Moon Wolf em frente 3. Custo de 2. | J1: sem característica comum. J2 em estudo: nenhuma característica chega ao limiar. |

## Registro por combate

Inicie o cronômetro em **Start battle** e pare no resultado, antes de escolher recompensa. Anote o motivo da compra, o custo e a mana restante, a duração e o desfecho, as baixas por espécie e o HP de cada sobrevivente. Se o HP estiver ilegível, registre a limitação. Na preparação e após uma mudança observável em combate, pergunte quais unidades o jogador acha que recebem o efeito e por quê. Anote o que viu e sua interpretação antes de explicar a regra. Registre também divergências de versão, seed, sequência de ações, marcas, HP inicial, andar, inimigos ou posições.

**Exemplo preenchido · ficha A.** Valores, ofertas e resposta do jogador são fictícios. A ficha mostra como registrar uma sessão e não demonstra que a seed produz esse estado.

| Campo | Exemplo ilustrativo |
| --- | --- |
| Versão e partida | J1 `2b36d8ffec8de686512049a76229fbdb409df4ca`, Windows, Godot 4.7.2 .NET, SDK .NET 10, seed `1711`, piso 2, após uma descoberta; caminho até o piso: sem compra ou reroll no primeiro piso, vitória e escolha de descoberta. |
| Ofertas e inimigos antes da compra | Watcher sem marca, Bastion Vital, Moon Wolf Swift. Um Wraith na célula (1,0), com 48 HP inicial anotados como valor fictício. |
| Compra e formação | Comprei Watcher para compartilhar Automaton com Bastion. Gastei 3 de 4 de mana. Bastion inicial sem marca em frente 2, 65/88 HP; Watcher sem marca em frente 3, HP inicial cheio. |
| Duração, baixas e HP restante | Vitória aos 18,2 s. Nenhuma baixa aliada. Bastion com 31/88 HP e Watcher com 44 HP restantes. |
| Sinal e interpretação | Na preparação, a ficha indicava Automaton. O jogador apontou Bastion e Watcher como beneficiários. Em combate, atribuiu o sumiço do sinal à distância quando os dois se separaram, antes da explicação. |
| Limite da comparação | A ficha A, quando comparada com B ou C, inclui diferenças de preço, espécie e marca. O resultado descreve uma formação inteira. |

Mesmo com o estado comum conferido, A/B/C mostram diferenças entre formações e não isolam o efeito de sinergia sobre duração, baixas ou HP. Se o percurso anterior, a composição inimiga ou o estado inicial variar, marque o par de registros como **comparação não controlada** e não agregue seus resultados. Para testar a mudança de regra quando uma variante J2 aprovada estiver disponível, repita **cada formação** nas duas versões com o mesmo estado de partida, e registre as diferenças de implementação e os sinais efetivamente disponíveis. Duração em relógio só é diretamente comparável no mesmo ambiente.

# J2.2 — Composições candidatas para sinergias

Este inventário usa o [catálogo versionado de aliados](../../balance/AlliedCreatures.tres) e as [regras da expedição](../../balance/GameRules.tres). Os pares compartilham raça ou classe no catálogo atual. A [regra atual](synergy-system.md) conta espécies distintas sem requisito de distância. Os cenários abaixo indicam quais formações podem ser montadas, sem prever resultados de combate. As comparações com a regra de proximidade se referem à versão histórica da J1.

## Elenco jogável

| Espécie | Raça | Classe | Mana por compra | Disponibilidade |
| --- | --- | --- | ---: | --- |
| Bastion | Automaton | Sentinel | 2 | Uma unidade já em campo na abertura e duas cópias no baralho inicial |
| Salamander | Elemental | Arcanist | 2 | Uma cópia no baralho inicial |
| Moon Wolf | Bestial | Duelist | 2 | Uma cópia no baralho inicial |
| Oracle | Elemental | Arcanist | 3 | Descoberta |
| Watcher | Automaton | Arcanist | 3 | Descoberta |
| Fenrir | Bestial | Duelist | 3 | Descoberta |

Abrir com uma espécie no baralho não garante sua oferta na primeira mão. A recompensa de descoberta sorteia uma espécie ainda indisponível, adiciona-a ao baralho e prepara o próximo andar, cuja mão é sorteada. Para recrutar, a espécie precisa aparecer como oferta e o jogador precisa ter mana e uma casa livre. Uma vitória seguida de descoberta dá 2 de mana ao avançar; a escolha de mana dá 1 adicional, mas não adiciona espécie. [Compra, mão e avanço](../../expedition/ExpeditionRun.cs)

## Pares por classe e raça

Cada par ocupa **duas das oito casas aliadas**. A coluna final inclui o Bastion inicial vivo, usado como integrante do par quando aplicável. Se um Bastion comprado ocupar a vaga do par e o inicial continuar em campo, ficam três casas ocupadas. Os custos somam compras das duas espécies, sem rerolls, e são de recrutamento acumulado. As compras podem ocorrer em andares diferentes se as unidades sobreviverem.

| Par | Classe comum | Raça comum | Acesso durante a expedição | Mana para montar | Casas com Bastion inicial vivo |
| --- | --- | --- | --- | --- | ---: |
| Bastion + Watcher | — | Automaton | Preservar o Bastion inicial, descobrir Watcher e comprá-lo quando ofertado. | 3 com Bastion inicial; 5 se comprar ambos | 2 |
| Salamander + Oracle | Arcanist | Elemental | Comprar Salamander do baralho inicial e Oracle após sua descoberta, quando ofertados. | 5 | 3 |
| Salamander + Watcher | Arcanist | — | Comprar Salamander do baralho inicial e Watcher após sua descoberta, quando ofertados. | 5 | 3 |
| Oracle + Watcher | Arcanist | — | Descobrir ambas em avanços distintos e comprar cada uma quando ofertada. | 6 | 3 |
| Moon Wolf + Fenrir | Duelist | Bestial | Comprar Moon Wolf do baralho inicial e Fenrir após sua descoberta, quando ofertados. | 5 | 3 |

Entre as três espécies do baralho inicial não há par de espécies distintas com raça ou classe em comum. O cenário com menor custo de compra é preservar Bastion e adicionar Watcher por 3 de mana. Ainda depende de descoberta, oferta e mana. Entre os cinco pares, Salamander + Oracle e Moon Wolf + Fenrir compartilham duas características. Isolar uma só em um estudo J2 exige declarar quais efeitos ficam habilitados no cenário.

## Recorte proposto para comparação

**PROPOSED.** Usar primeiro o catálogo atual, em um andar previamente escolhido após a descoberta de Watcher. Manter o Bastion inicial nas três formações e alternar apenas a segunda casa. Comparar **Bastion + Watcher** (Automaton, duas espécies; compra de 3), **Bastion + Bastion** (Automaton, uma espécie; compra de 2) e **Bastion + Moon Wolf** (sem característica comum; compra de 2). São duas casas ocupadas em cada caso. Sob o limiar J2, apenas o primeiro caso qualifica Automaton. Na versão histórica da J1, a duplicata adjacente ativava o bônus de ataque por proximidade.

Fixar versão, seed, andar, inimigos, posições e marcas. Registrar ofertas, custo, mana inicial e restante e as diferenças de atributos entre as espécies. A compra de Watcher custa 1 a mais e as unidades têm atributos e classes diferentes. Por isso, duração e HP restante descrevem a composição inteira, sem isolar o efeito da sinergia. Para comparar a mudança de regra, confrontar a mesma formação e condições entre J1 e uma futura variante J2, seguindo o [protocolo J1](playtest-protocol.md).

### Humano e Guerreiro

O catálogo atual não tem espécies aliadas com essas etiquetas. O [Recruta da Torre](creature-concepts/recruta-da-torre.md) tem identidade Humano / Guerreiro aprovada como conceito, sem implementação ou acesso confirmado. Os 2 de mana e a presença em ofertas iniciais são hipóteses; quantidade de cópias e baralho inicial seguem em aberto. Um Recruta sozinho ou duplicado conta como uma espécie em cada característica.

Para avaliar os dois efeitos isoladamente, é preciso ofertar e posicionar o Recruta com outra espécie aliada Humana e outra Guerreira como parceiras nos cenários correspondentes. Uma única segunda espécie com ambas as etiquetas serviria para testar ativação simultânea, mas não separaria as condições por si só. Cada comparação em par ocuparia duas casas; custo e acesso dependem de parceiros e ofertas aprovados. O catálogo atual permite preparar as comparações de composição enquanto esses requisitos permanecem em aberto.

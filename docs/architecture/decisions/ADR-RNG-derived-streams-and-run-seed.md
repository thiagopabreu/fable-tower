# ADR-RNG — RNG por streams derivados e seed por run

- Data: 2026-12-11
- Status: IMPLEMENTED no protótipo, conforme as decisões aprovadas 057, 070, 078, 079 e 081.
- Escopo: geração de números aleatórios da expedição. Nenhuma regra de combate ou de balanceamento é alterada por este ADR.

## Contexto

O Game Director exige seeds estáveis: a mesma seed com as mesmas ações produz os mesmos resultados (decisão 057), com fluxos de sorteio separados por subsistema. Cada run passa a usar uma seed diferente, aleatória por padrão, exibida e registrada, e que pode ser fixada manualmente para reproduzir uma run, um playtest ou um teste automatizado (decisão 070). A seed é um inteiro não negativo (decisão 078). A criatura inicial é sorteada pela seed em um fluxo próprio (decisões 072 e 079).

## Decisão (direção aprovada)

1. **Stream por subsistema.** Cada subsistema sorteia em um `RngStream` próprio, derivado da seed da run. O consumo de um stream não altera os demais, de modo que ações do jogador que mudam a quantidade de sorteios em um subsistema não deslocam os resultados dos outros.
2. **Derivação.** `RunSeed.Derive` obtém cada stream a partir da seed da run usando SplitMix64, com constantes explícitas no código. A derivação não usa `GetHashCode` nem outro mecanismo cujo resultado dependa da versão da plataforma.
3. **Gerador próprio.** Um `RunRandom` próprio fornece os sorteios da run, em vez de depender do gerador padrão da Godot ou do .NET.
4. **Seed por run.** Cada run recebe uma seed numérica, não negativa; o padrão é aleatório, e o valor pode ser fixado manualmente.

`RunSeed.Derive` combina seed, stream e sal. Abertura usa `Opening`, baralho usa `Deck` e o contador de reembaralhamentos. Encontro, recarga inicial, nó e baú usam o andar no sal. Loot separa o sorteio de cada inimigo pela posição na ordem de criação. [Streams](../../../expedition/RngStream.cs) · [Run](../../../expedition/ExpeditionRun.cs)

## Razões

- **Estabilidade entre versões da Godot.** Um gerador e uma derivação próprios, sem `GetHashCode`, reduzem a dependência da versão da Godot ou do runtime para os sorteios.
- **Independência de ações do jogador.** Com um stream por subsistema, uma compra, um uso de Runa ou uma ordem de nós diferentes não alteram o sorteio dos demais subsistemas.
- **Reprodutibilidade.** Seed fixada a mão e registrada permite repetir uma run, um playtest e um teste automatizado.

## Consequências

- **Seeds antigas deixam de reproduzir** (decisão 081). Os cenários automatizados usam resultados da implementação atual.
- A **extração prévia de `ExpeditionRun`** (refatoração sem mudança de comportamento) é pré-requisito aprovado pelo Game Director; este ADR não a detalha.
- A HUD exibe a seed efetiva e registra a criação no log. Uma seed manual vale também em Restart. Campo vazio volta ao sorteio automático.

## Em aberto

- Formato persistente para histórico de ações e política de compatibilidade de replay entre versões.

## Referências

- Decisões 057, 070, 072, 078, 079 e 081 em [design-decisions.md](../../game-design/design-decisions.md).
- [ADR-DECK](ADR-DECK-fixed-hand-ethereal-runes-and-decision-pause.md).

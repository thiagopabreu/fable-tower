# ADR-DECK — Mão fixa de 7 com pilha e descarte, Runas etéreas e pausa de decisão

- Data: 2026-12-11
- Status: PROPOSED — o Game Director aprovou a direção (decisões 053 a 056, 064 a 066, 071, 073 a 076 e 081 em [design-decisions.md](../../game-design/design-decisions.md)); a implementação ainda não existe e esta redação depende de revisão do Architect.
- Escopo: modelo de deck e mão da preparação, uso das Runas e pausa de decisão na mira. Não define valores de balanceamento nem interface.

## Contexto

A mão de 3 ofertas é substituída por uma mão que tem sempre 7 cartas (criaturas e Runas), retiradas de uma pilha de compra com uma pilha de descarte (decisões 064 e 055). Sem reroll (066) e sem marcas (067). As Runas são cartas de magia universais, etéreas: depois de usadas, saem do deck pelo resto da expedição (065). A baixa de uma criatura não toca o deck (071). A câmera lenta durante a mira é uma pausa de decisão e não uma regra de tempo (054). Os números 7 e 15 (deck inicial) são hipóteses a simular.

## Decisão (direção aprovada)

1. **`DeckState`.** Um estado de deck com pilha de compra, pilha de descarte e mão. A criatura invocada vai ao descarte e a carta é considerada usada; um baú acrescenta uma carta ao descarte.
2. **Reposição da mão.** A mão é reposta até 7 cartas após cada ação de preparação e ao fim do combate.
3. **Reembaralhamento só na preparação.** Quando a pilha de compra acaba, o descarte é reembaralhado, somente na preparação e nunca no meio do combate.
4. **Baixa não toca o deck.** Se a criatura morre, o deck não muda: a carta já está no descarte e volta no reembaralhamento normal. Isso substitui a regra de que a baixa remove uma cópia (decisão 004).
5. **Runas etéreas.** Uma Runa usada, em combate ou na preparação (073), é removida do deck pelo resto da expedição e não volta no reembaralhamento nem no combate seguinte.
6. **Pausa de decisão por ausência de delta.** Durante a mira, a simulação não avança porque a apresentação não entrega delta de tempo à simulação; a pausa é apresentação e não regra de tempo. Não há nova `ExpeditionPhase`.
7. **Custos e alvo.** Cancelar a mira antes de confirmar não gasta nada; conjurar sem nenhum alvo válido gasta mana e a carta (decisão 076, com a fronteira entre os dois casos a confirmar).

Este ADR não fixa a API de `DeckState`, o formato de persistência nem a ordem exata dos sorteios; o stream de embaralhamento segue o [ADR-RNG](ADR-RNG-derived-streams-and-run-seed.md).

## Razões

- Um deck com descarte permite que a gestão da mão faça parte da preparação, sem reroll.
- Separar o reembaralhamento da simulação mantém o combate determinístico (decisão 057).
- Uma pausa por ausência de delta evita uma nova fase da expedição e mantém a mira como detalhe de apresentação.
- Com a baixa fora do deck, o custo de uma baixa fica restrito à criatura em campo e à vida persistente (decisão 071).

## Consequências

- O modelo de deck do protótipo (reutilizável, com perda de cópia na baixa) e a mão de 3 ofertas deixam de ser a regra final; o código só muda na implementação.
- Efeitos de Runa acumulam sem renovar (074) e a lentidão afeta o ataque em andamento (075); o impacto técnico em tempos e projéteis fica para a implementação.
- Runas são finitas, e a fonte de novas Runas (baús, Mercador ou eventos) está em aberto.

## Em aberto

- Conteúdo da mão quando compra e descarte somam menos de 7 cartas.
- Composição das criaturas do deck inicial e teto de acúmulo dos efeitos das Runas, a simular.
- Interface (7 cartas, moedas, consumíveis).
- Os arquivos existentes de arquitetura e `system-contracts.md` serão atualizados depois da implementação (tarefa T14), não por este ADR.

## Referências

- Decisões 053 a 056, 064 a 067, 071, 073 a 076 e 081 em [design-decisions.md](../../game-design/design-decisions.md).
- [ADR-RNG](ADR-RNG-derived-streams-and-run-seed.md).

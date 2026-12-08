# Política Kanban operacional

## Parâmetros configuráveis

Os valores padrão e suas chaves estão centralizados em `tools/project-management/PlanningPolicy.psd1`; edite essa configuração em um só lugar. Esta tabela documenta o significado operacional; nenhum scheduler ou Agentic Loop consome os parâmetros nesta etapa.

| Chave | Padrão | Significado |
| --- | ---: | --- |
| `BacklogReviewIntervalDays` | 7 | Revisar e repriorizar o backlog em ciclo semanal. |
| `ReadyCapacity` | 7 | Limite de cards em Ready, inclusive durante o replanejamento. |
| `ReadyRefillBatchMax` | 3 | Tamanho máximo do lote de reposição automática quando Ready estiver vazio. |
| `InProgressWipLimit` | 3 | Máximo simultâneo em In Progress. |
| `InReviewWipLimit` | 2 | Máximo simultâneo em In Review, incluindo validação que aguarda Reviewer. |

Estes são limites de política configuráveis, não constantes de código. Qualquer implementação futura deve ler uma única configuração versionada e validar os valores; não deve replicar os padrões em componentes.

## Revisão e preparação do backlog

Revisar o backlog semanalmente ou quando surgir uma decisão aprovada, risco, dependência, bloqueio ou evidência nova. Remover duplicatas, esclarecer escopo e dependências, e preservar em Backlog tudo que ainda não esteja preparado. O documento define processo; o GitHub Project continua sendo a fonte oficial dos itens de trabalho.

Uma tarefa só entra em Ready quando o contrato da issue e seus metadados obrigatórios estão completos, critérios de aceitação são verificáveis, autonomia está autorizada e não há bloqueio ou decisão pendente que impeça início.

Durante o replanejamento semanal ou motivado por uma decisão estratégica, o Project Manager pode promover tarefas prioritárias mesmo com cards em Ready. Antes de promover, confira o limite de sete cards, a conclusão das dependências e a [Definition of Ready](definitions-of-ready-and-done.md). A promoção prepara a fila. O Orchestrator continua responsável pela seleção e pelo despacho.

## Priorização

Aplicar prioridade aprovada P0-P3 considerando nesta ordem: objetivos aprovados e necessidade atual; risco e urgência; dependências e desbloqueio de outras tarefas; custo de atraso e capacidade disponível. Não deduzir objetivos de produto, prazos ou importância estratégica. Se uma tarefa em In Review ou validação for dependência que desbloqueia trabalho, priorizar sua conclusão antes de iniciar trabalho novo.

Dar preferência a concluir tarefas em andamento, especialmente itens que liberam dependências, antes de iniciar tarefas adicionais. Não deixar a fila de revisão acumular enquanto inicia trabalho independente.

## Fluxo e limites de WIP

- Manter no máximo `ReadyCapacity` itens em Ready. No início, preparar até 7.
- A reposição automática de Ready ocorre somente quando a fila estiver vazia, em lote de no máximo 3 e dentro da capacidade. As promoções de replanejamento seguem os critérios da seção de revisão e preparação.
- Não iniciar uma tarefa se `InProgressWipLimit` já estiver ocupado.
- Não encaminhar para revisão se `InReviewWipLimit` já estiver ocupado; terminar a revisão existente antes.
- Nunca ultrapassar limites de WIP, mesmo quando houver itens elegíveis sobrando. A capacidade não é autorização para ampliar escopo.
- Não selecionar tarefa com dependência pendente, desconhecida, cancelada ou fora do projeto autorizado. A conclusão segue o [contrato de tarefas](task-contract.md), incluindo merge confirmado quando houver PRs de fechamento vinculados.
- Revalidar estado, dependências e limites no momento de seleção. Uma consulta de elegibilidade não reserva a tarefa nem substitui coordenação do Orchestrator.

## Distinção entre política e automação

No piloto, com Ready vazio e depois de confirmar autorização, vaga e ausência de reconciliação pendente dentro da guarda, o Orchestrator solicita ao Project Manager uma reposição de até três cards. O Project Manager prepara as tarefas pela Definition of Ready. O Orchestrator relê o quadro antes de selecionar. Se não houver cards aptos ou a reposição não puder ser confirmada, encerrar o ciclo sem despacho. A integração operacional dessa chamada está na [#23](https://github.com/thiagopabreu/fable-tower/issues/23).

O Project Manager acompanha o fluxo e prepara a fila no replanejamento. O Orchestrator controla distribuição e execução. A reposição automática é uma regra para automação futura. Nesta etapa, a política é aplicada operacionalmente e o projeto ainda aguarda scheduler, reserva distribuída e Agentic Loop.

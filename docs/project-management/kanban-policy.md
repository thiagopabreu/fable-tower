# Política Kanban operacional

## Parâmetros configuráveis

Os valores padrão e suas chaves estão centralizados em `tools/project-management/PlanningPolicy.psd1`; edite essa configuração em um só lugar. Esta tabela documenta o significado operacional; nenhum scheduler ou Agentic Loop consome os parâmetros nesta etapa.

| Chave | Padrão | Significado |
| --- | ---: | --- |
| `BacklogReviewIntervalDays` | 7 | Revisar e repriorizar o backlog em ciclo semanal. |
| `ReadyCapacity` | 7 | Capacidade inicial e limite superior de tarefas preparadas em Ready. |
| `ReadyRefillBatchMax` | 3 | Quando Ready estiver vazio, preparar um novo lote de até 3, limitado pela capacidade disponível. |
| `InProgressWipLimit` | 3 | Máximo simultâneo em In Progress. |
| `InReviewWipLimit` | 2 | Máximo simultâneo em In Review, incluindo validação que aguarda Reviewer. |

Estes são limites de política configuráveis, não constantes de código. Qualquer implementação futura deve ler uma única configuração versionada e validar os valores; não deve replicar os padrões em componentes.

## Revisão e preparação do backlog

Revisar o backlog semanalmente ou quando surgir uma decisão aprovada, risco, dependência, bloqueio ou evidência nova. Remover duplicatas, esclarecer escopo e dependências, e preservar em Backlog tudo que ainda não esteja preparado. O documento define processo; o GitHub Project continua sendo a fonte oficial dos itens de trabalho.

Uma tarefa só entra em Ready quando o contrato da issue e seus metadados obrigatórios estão completos, critérios de aceitação são verificáveis, autonomia está autorizada e não há bloqueio ou decisão pendente que impeça início.

## Priorização

Aplicar prioridade aprovada P0-P3 considerando nesta ordem: objetivos aprovados e necessidade atual; risco e urgência; dependências e desbloqueio de outras tarefas; custo de atraso e capacidade disponível. Não deduzir objetivos de produto, prazos ou importância estratégica. Se uma tarefa em In Review ou validação for dependência que desbloqueia trabalho, priorizar sua conclusão antes de iniciar trabalho novo.

Dar preferência a concluir tarefas em andamento, especialmente itens que liberam dependências, antes de iniciar tarefas adicionais. Não deixar a fila de revisão acumular enquanto inicia trabalho independente.

## Fluxo e limites de WIP

- Manter no máximo `ReadyCapacity` itens em Ready. No início, preparar até 7.
- Repor Ready somente quando a fila estiver vazia, em lote de no máximo 3 e sem exceder a capacidade.
- Não iniciar uma tarefa se `InProgressWipLimit` já estiver ocupado.
- Não encaminhar para revisão se `InReviewWipLimit` já estiver ocupado; terminar a revisão existente antes.
- Nunca ultrapassar limites de WIP, mesmo quando houver itens elegíveis sobrando. A capacidade não é autorização para ampliar escopo.
- Não selecionar tarefa com dependência pendente, desconhecida, cancelada ou fora do projeto autorizado. A conclusão segue o [contrato de tarefas](task-contract.md), incluindo merge confirmado quando houver PRs de fechamento vinculados.
- Revalidar estado, dependências e limites no momento de seleção. Uma consulta de elegibilidade não reserva a tarefa nem substitui coordenação do Orchestrator.

## Distinção entre política e automação

O Project Manager acompanha o fluxo e recomenda a próxima ação. O Orchestrator controla distribuição e execução. Nesta etapa os parâmetros são documentados para aplicação operacional; não há reposição automática, scheduler, reserva distribuída ou Agentic Loop.

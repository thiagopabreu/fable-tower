# ADR-I2.1 — Reserva local e recuperação de tarefas

- Data: 2026-12-07
- Status: APPROVED — direção arquitetural com condições
- Decisão: o Product Owner aprovou a direção abaixo sob condição de verificação do contrato e das limitações. A avaliação supervisionada, a implementação e a ativação do piloto têm autorizações próprias.

## Contexto e problema

GitHub Projects fornece planejamento e consulta de elegibilidade, mas `Execution ID` é informativo e `Eligible` não reserva atomicamente. Consultas simultâneas em worktrees podem selecionar a mesma issue ou ultrapassar limites WIP. GitHub Status e issue status também podem divergir devido a falhas parciais e automações. A próxima etapa precisa definir exclusividade, leases, tentativas, WIP e recuperação sem perder trabalho local.

## Direção aprovada

Adotar um arquivo SQLite local, por Project e fora das worktrees e pastas sincronizadas, como coordenador de exclusividade entre processos participantes no mesmo host. Usar a chave global `(host GitHub, issue node ID)`, UUID de instância, UUID de execução por tentativa, `request_id` idempotente com hash do payload e fence crescente por issue. Aquisição, alocação WIP, histórico e outbox são uma única transação `BEGIN IMMEDIATE`; não manter transações abertas durante rede. Começar com rollback journal. Considerar WAL após medir contenção, validar o volume local e comprovar a correção de WAL-reset no SQLite carregado (3.51.3 ou linha corrigida, como 3.44.6/3.50.7).

Expiração revoga lease e coloca tentativa em quarentena. Nunca presumir que isso encerrou o agente. Isolar tentativa anterior, registrar diffs, commits e PRs existentes, obter evidência de quiescência ou isolamento verificável e só então liberar nova execução. Escritas externas privilegiadas devem passar por mediador que valide fence atual. Instância com acesso direto à shell/GitHub pode continuar produzindo efeitos após expiração, limitação que o banco sozinho não resolve.

O GitHub Project continua sendo a fonte oficial do planejamento e a representação visual do estado operacional. O Task Reservation Service é a autoridade sobre reservas e admissão local. O Orchestrator coordena as mudanças de estado relacionadas à execução. WIP combina snapshot remoto completo com ocupações locais, deduplicadas por `(lane, task_key)`. Em transição, enquanto snapshot remoto ainda ocupa origem e a reserva local representa destino, contar a mesma tarefa nas duas colunas. Transições por item ficam bloqueadas enquanto há timeout ou escrita remota inconclusiva, mesmo após leitura posterior inconclusiva, evitando que uma requisição atrasada sobrescreva decisão nova. Dispatcher único serializa outbox por item, aplica campos, relê cada campo e marca apenas confirmações observadas. Falha parcial permanece pendente e bloqueia admissão afetada.

Planejar no serviço um `database_epoch` para identificar restauração de backup. Parar clientes antes de restaurar. Gerar novo UUID de época a cada restauração, invalidar credenciais e replays da época anterior e reconciliar outbox e sessões antes de reabrir aquisição. Gravar `launch_intent` durável antes do efeito de iniciar o worker. Crash entre intent e confirmação não autoriza relançamento automático sem provar que o primeiro launch não ocorreu.

Valores iniciais aprovados: lease 30 minutos, heartbeat 60 segundos, In Progress WIP 3, In Review WIP 2 e máximo 3 tentativas automáticas. Os limites WIP já estão em `tools/project-management/PlanningPolicy.psd1`; lease, heartbeat e tentativas deverão ser adicionados ali durante futura implementação, sem duplicação. Tentativa automática não inclui retry técnico idempotente nem rodada de correção/revisão.

## Alternativas consideradas

- Campo remoto `Execution ID` como lock: não tem compare-and-swap e duas atualizações concorrentes não são exclusivas.
- Lock file ou mutex de processo: recuperação, durabilidade ou escopo insuficientes para coordenar processos e worktrees.
- Serviço PostgreSQL/Redis: adiciona operação persistente de infraestrutura. PostgreSQL passa a ser candidato para múltiplos hosts. Redis exige estratégia adicional de durabilidade, histórico e operação.
- Daemon local com SQLite: pode centralizar supervisão e IPC se os testes mostrarem necessidade. Impõe disponibilidade e gerenciamento de mais um processo.
- Usar apenas API GitHub: sem transação sobre leitura de elegibilidade, WIP e mutation; falha parcial requer reconciliação.
- SQLite em filesystem compartilhado ou rede: recusado, pois locks e WAL têm garantias distintas, e WAL requer processos no mesmo host.

## Sessões e supervisão

Codex CLI local 0.173.0 expõe `exec --json` e `resume`; app-server documenta `threadId`, `turnId`, `turn/interrupt` e `turn/completed`. Estes IDs identificam thread/turn, não comprovam quiescência de todos os processos ou ferramentas. Orca local 1.4.295 anuncia capabilities `orcad.managed-stop-fence.v1`, `orchestration.worker-stop-verdict.v1`, `orchestration.worker-turn-stop-reports.v1` e `agent-session.status-feed.v1`; hooks Codex instalados/gerenciados aparecem no status. CLI inclui `orchestration worker-start`, `worker-show/read/list`, `worker-stop --dispatch` e `worker-abandon`. `closed_agent_terminal` confirma emissão do comando, `stop_unknown` não comprova saída, helper deixado aberto continua executando e `worker-abandon` preserva recursos sem afirmar parada. `orca_session_id` só surge após primeiro reporte terminal, chats podem manter ID após `/clear` e terminal troca ID; `agent wait` aceita request ID do host e pode reportar `shared`, `unproven`, `fenced` ou `timed_out`.

Esses sinais aumentam a viabilidade de supervisão, mas não equiparam automaticamente fence Orca a lease/fence do banco nem provam encerramento de toda árvore. Não foram iniciados ou parados processos para validar o ciclo de vida. Implementação futura deve realizar PoC entre supervisor próprio e worker Orca supervisionado, mapear IDs e validar descendentes e resultado de parada. No Windows, avaliar Job Objects sem breakaway, associação antes da execução e teste de processos descendentes/delegados; PID sozinho é insuficiente. [Windows Job Objects](https://learn.microsoft.com/en-us/windows/win32/procthread/job-objects)

O adaptador Codex/Orca deve tratar identificadores nativos como metadados opcionais, com supervisor próprio, descoberta periódica e estados desconhecidos em quarentena. Não assumir heartbeat nativo.

## Consequências

Positivas: coordenação transacional e local entre worktrees, histórico auditável, WIP sujeito a uma admissão serializada, retries idempotentes e reconciliação explícita de falha parcial. Não requer servidor adicional.

Negativas e limitações: somente um writer SQLite por vez, sem coordenação entre hosts; snapshot remoto tem janela de corrida com operadores/automação não coordenados; outbox não torna GitHub e SQLite uma transação distribuída; fencing só previne efeitos quando todos passam pelo mediador; supervisão de agente é dependente do runtime e pode ser inconclusiva. Em estado remoto incerto, capacidade pode ficar bloqueada até intervenção humana.

## Sistemas e documentos afetados

Futuro serviço local, adaptadores GitHub/Codex/Orca, `PlanningPolicy.psd1` e fluxo do Orchestrator. Não altera gameplay. O contrato detalhado está em [task-reservation-contract.md](../task-reservation-contract.md). A API do GitHub Projects trabalha via GraphQL e requer escopos apropriados para mutations. [GitHub Projects API](https://docs.github.com/en/issues/planning-and-tracking-with-projects/automating-your-project/using-the-api-to-manage-projects) · [SQLite WAL](https://sqlite.org/wal.html) · [SQLite transactions](https://sqlite.org/lang_transaction.html) · [Codex app-server](https://learn.chatgpt.com/docs/app-server)

## Decisões técnicas pendentes

| Decisão | Evidência exigida |
| --- | --- |
| Biblioteca e build SQLite, caminho canônico e permissões | Confirmar suporte no ambiente alvo, identidade única da base e acesso entre worktrees. Começar com journal de rollback. |
| Relógio e política efetiva | Confirmar relógio monotônico compatível entre processos, suspensão e mudança de boot. Fechar nomes e validação dos parâmetros em `PlanningPolicy.psd1`. |
| Autoridade de escrita, idade do snapshot e resultado remoto ambíguo | Definir como limitar operadores, automações e credenciais ao fluxo coordenado, prazo de validade do snapshot e evidência mínima de liquidação de efeito em trânsito. |
| Supervisor, Git e efeitos privilegiados | Escolher supervisor de referência. Antes do piloto, demonstrar contenção de processo e descendentes e impedir que permissões dos executores contornem o mediador ou alterem refs compartilhadas. |
| Backup, migração e restauração | Especificar procedimento operacional e validar restauração com nova época, reconciliação e preservação do histórico. |

## Condições de implementação e piloto

A verificação documental confirmou compatibilidade com as políticas vigentes e a incorporação das sugestões do Reviewer. A autorização explícita para iniciar a implementação deverá confirmar o escopo do MVP, o responsável pelas escritas e o plano para fechar as pendências técnicas. Para ativar o piloto, aplicar os seguintes critérios.

1. Testes multiprocesso provam aquisição única, fencing crescente, atomicidade de alocação/transição WIP e limites simultâneos 3/2.
2. Injeção de crashes antes/depois do commit e durante lançamento confirma receipts, `launch_intent`, restore por `database_epoch` e ausência de relaunch cego.
3. Heartbeat atrasado, lease vencida, clock skew, lock contention e retry limitado preservam estados sem ressurreição.
4. Testes de rede cobrem timeout antes/depois de mutation, partial field update, read-back, duplicação, rate limit e requisição atrasada; estados ambíguos bloqueiam dispatch.
5. Testes de supervisão provam fence de stop contra trabalhador e descendentes, reportando estado desconhecido sem declarar encerramento.
6. Recovery conserva inventário e conteúdo de worktrees, commits e PRs sem operações destrutivas.
7. Confirmar o fluxo verificável de I1, as automações do Project, o orçamento de execução aprovado e a contenção efetiva de escritas pelos adaptadores.
8. Piloto limitado a tarefas internas reversíveis, baixo risco e revisão humana antes do merge, conforme planejamento aprovado. Autorização supervisionada não torna a tarefa elegível a `Eligible` nem substitui o caminho de despacho supervisionado pelo Orchestrator.

## Condições de reavaliação

Reavaliar ao coordenar múltiplos hosts, ativar escritores remotos não supervisionados, observar throughput de escrita acima da capacidade SQLite, mudar o runtime de agente, provar que WAL não é seguro/útil, ou demonstrar que outro mecanismo fornece CAS, fencing e recuperação com menor custo operacional.

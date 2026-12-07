# Task Reservation Service — contrato I2.1

**Direção arquitetural aprovada com condições · 2026-12-07.** O Product Owner aprovou a direção registrada no [ADR I2.1](decisions/ADR-I2.1-task-reservation.md). A implementação e a ativação do piloto exigem autorizações próprias.

## Escopo e autoridade

O Task Reservation Service é a autoridade sobre reservas, tentativas, leases e admissão de WIP no domínio coordenado local. O Orchestrator coordena as mudanças de estado relacionadas à execução e decide despacho e recuperação. O GitHub Project é a fonte oficial do planejamento e a representação visual do estado operacional. O adaptador GitHub espelha as transições autorizadas e reconcilia divergências. O supervisor observa o ciclo de vida dos executores. O Project Manager acompanha e recomenda, e o Reviewer verifica a entrega.

A aquisição usa a política de [Kanban](../project-management/kanban-policy.md), o [fluxo de estados](../project-management/workflow.md), o [contrato da tarefa](../project-management/task-contract.md) e a [integração GitHub](../project-management/github-integration.md). A consulta `Eligible` oferece candidatos. Revalidar contrato, elegibilidade, dependências e permissões antes de adquirir e antes do lançamento, observando fechamento e merge exigidos pelo contrato. O despacho supervisionado valida a autorização humana explícita pelo Orchestrator, fora de `Eligible`. Fila e IDs ausentes ou ambíguos suspendem o despacho.

## Compatibilidade com as políticas vigentes

- **Preparação e seleção.** Aplicar a [Definition of Ready](../project-management/definitions-of-ready-and-done.md#definition-of-ready) e o contrato da issue. Reutilizar `ValidateContract` para o corpo e `Eligible` para obter candidatos autônomos. Depois da aquisição, aplicar as validações subjacentes reconhecendo o Status e o `Execution ID` da própria concessão. Em despacho supervisionado, o Orchestrator verifica a autorização humana fora do seletor.
- **Kanban.** Usar os limites vigentes de execução e revisão. Preparação, reposição e priorização de Ready seguem a política de planejamento. O serviço altera a ocupação somente pelas transições autorizadas.
- **Conclusão.** Reutilizar as verificações de `Update` e aplicar a [Definition of Done](../project-management/definitions-of-ready-and-done.md#definition-of-done), incluindo evidências, revisão, aprovação e integração exigidas. A integração atual permite projetar `Done` com issue aberta quando as condições aplicáveis estiverem satisfeitas. Para liberar dependentes, verificar também `CLOSED/COMPLETED` e merge confirmado de PR de fechamento quando vinculado. Fechamento da issue e merge seguem seus fluxos autorizados.
- **Permissões e projeção.** Descobrir IDs de campos e opções, preservar dry-run e exigir autorização explícita de escrita remota. O Orchestrator aplica fluxo, WIP e aprovação ao coordenar `Update`.

## Escopo do MVP

**Obrigatório.** Um host e um SQLite compartilhado pelas worktrees, configurações centralizadas, identidade, reserva atômica, renovação, expiração, fencing, histórico, admissão e handoff com WIP, recuperação com preservação de Git, outbox e reconciliação. Uma integração de referência com GitHub Projects e um supervisor de referência com observação de ciclo de vida e contenção verificável são suficientes para o MVP.

**Evoluções.** Coordenação multi-host, adaptadores adicionais Codex/Orca, WAL após evidência de benefício e compatibilidade, automação de Ready, scheduler e Agentic Loop.

## Armazenamento e identidade

Usar um único SQLite para o Project autorizado no host, em caminho absoluto canônico sob `%LOCALAPPDATA%\FableTower\reservations\`, fora do OneDrive, rede e worktrees. Provisionar uma vez pelo coordenador e fazer clientes rejeitarem base ausente ou divergente. Verificar caminho real, identidade do Project, época, esquema, política e permissões. A garantia pressupõe que todos os participantes usem a mesma base e o mesmo protocolo.

O volume inicial favorece o journal de rollback. Avaliar WAL mediante medição de contenção e verificação do filesystem e do SQLite efetivamente carregado, incluindo a correção de WAL-reset. SQLite serializa escritores. Obter o lock com `BEGIN IMMEDIATE` **antes** de ler posse, WIP e relógio e manter a transação curta. Configurar espera e retries limitados com jitter para contenção, consultar recibo após commit ambíguo e suspender mutações em falha de integridade ou durabilidade. Git, rede e processo rodam fora da transação. [Transações](https://sqlite.org/lang_transaction.html) · [WAL](https://sqlite.org/wal.html)

| Entidade | Campos e restrições essenciais |
| --- | --- |
| Base | `project_id`, versão de esquema e política e `database_epoch` UUID. Restaurar com clientes parados, girar a época e reconciliar antes de reabrir. |
| Tarefa | Chave global `(host GitHub canônico, issue node ID)`. Persistir Project node ID e item node ID como vínculo, repositório e número como referência humana e `current_fence` monotônico durável, mesmo após fechar a reserva. Reanexar cartão atualiza o vínculo. Identidade provisória ausente no GitHub fica fora do despacho. |
| Instância | UUID novo por instância lógica de executor/supervisor. Papel, runtime, host/boot, PID e início do processo, sessão, turno, dispatch, handle e worktree são correlação conforme disponibilidade. Uma sessão retomada pode representar outra instância. |
| Reserva | Chave única por tarefa enquanto houver posse ou quarentena, fase execução/revisão, dono, identificador de tentativa, época, fence, estado, prazos e último heartbeat. |
| Tentativa e eventos | `execution_id` UUID único por concessão, ordem por tarefa, fase, modo, estado de origem, agente, motivo, timestamps, evidências, intenção/recibo de lançamento e referências Git. Histórico de eventos de concessão, resultado e recuperação preservado. |
| Ocupação | Chave `(coluna, tarefa)`, fontes local/remota, snapshot e estado de transição. Independente da existência de lease. |
| Projeção e outbox | Snapshot paginado de tarefas e WIP com instante de observação, status, contrato, dependências e metadados necessários. Evento por item com revisão monotônica, fase, valores esperados/desejados, resultado por campo e estado de envio. |
| Recibo de operação | `request_id` UUID, tipo, autor, hash canônico dos argumentos, resultado durável e época. Repetição idêntica retorna recibo sem novo efeito, com validade atual consultável. Reutilização com argumentos diferentes retorna conflito. |

Credencial da concessão `(tarefa, época, instância, execution_id, fence)`. Incrementar fence sob lock a cada concessão, incluindo revisão. Validar a credencial completa e `agora < expiração` em cada operação do titular. Persistir decisões e eventos junto com a mutação correspondente. Identidade rastreável não substitui autenticação e restrição de acesso ao coordenador.

## Parâmetros e tempo

| Origem | Parâmetro | Valor inicial |
| --- | --- | ---: |
| Política Kanban via [PlanningPolicy.psd1](../../tools/project-management/PlanningPolicy.psd1) | `InProgressWipLimit` | 3 |
| Mesma política | `InReviewWipLimit` | 2 |
| I2.1, chave proposta para a mesma configuração | Lease | 30 min |
| I2.1, chave proposta para a mesma configuração | Heartbeat | 60 s |
| I2.1, chave proposta para a mesma configuração | Máximo de tentativas automáticas | 3 |

O supervisor renova apenas enquanto observa uma execução correspondente e autorizada. Amostrar tempo após o lock. No limite exato de expiração a reserva já perdeu validade. Propor prazo em relógio monotônico do host com semântica testada de suspensão, persistindo boot e UTC para auditoria. Mudar boot, perder a referência monotônica ou detectar descontinuidade não explicada suspende a admissão, os heartbeats e os efeitos mediados das concessões afetadas até reconciliação. Fixar prazos e versão de política na concessão. Manter uma única revisão ativa de política e snapshot no banco. Na aquisição, comparar sob lock a revisão do cliente à ativa. Publicar snapshots completos por troca condicional da revisão de leitura de origem, preservando ocupações locais. Uma leitura concorrente superada deve ser descartada e refeita. Atualizar política de forma coordenada. Redução de WIP abaixo da ocupação atual pausa admissões até normalizar.

Cada concessão automática de execução consome uma tentativa, inclusive lançamento ambíguo ou falho. Heartbeat, replay, retries de banco/rede e concessão de revisão não consomem esse orçamento. A terceira tentativa pode terminar normalmente. Após o terceiro insucesso, encaminhar a `Blocked` quando houver impedimento e escalar ao Orchestrator. Um novo ciclo ou exceção requer decisão explícita auditada, preservando o contador histórico. O limite de rodadas de correção e revisão segue o roteamento.

## Operações

Todas as mutações recebem autor e `request_id`. As operações do executor recebem a credencial da concessão. Informar conflito de versão, dados insuficientes, inelegibilidade, WIP cheio, tentativa esgotada, lease vencida/obsoleta, erro temporário de contenção e incidente de durabilidade como resultados distintos.

| Operação | Contrato |
| --- | --- |
| `RegisterInstance` | Registra UUID e capacidades observadas de supervisão. IDs externos são opcionais. |
| `AcquireExecution` | Recebe tarefa, instância, modo, evidência de aprovação quando aplicável e revisão de snapshot. Em uma transação, valida candidato, posse, estado/versão, orçamento e capacidade, incrementa fence, grava tentativa, reserva, ocupação, recibo e outbox. Retorna concessão após commit. |
| `ArmLaunch` | Valida concessão vigente e revalidação recente da mesma revisão confirmada por releitura de `Status`, `Attempts` e `Execution ID`. A revalidação após aquisição admite apenas o novo estado e o ID próprios com os demais critérios ainda válidos. Grava intenção com chave de correlação, worktree/branch e adaptador antes do lançamento. O supervisor usa um único envio coordenado. Recibo local repetido não autoriza um segundo envio. |
| `ConfirmStart` | Associa recibo do runtime à intenção e à instância. Só ativa lease ainda vigente. `Reserved` e `LaunchPending` usam o prazo inicial sem extensão por ausência de observação do worker. Evidência tardia de processo iniciado alimenta recuperação, sem restaurar autoridade. |
| `Heartbeat` | Valida estado observado pelo supervisor, época, credencial e prazo. Atualiza prazo absoluto a partir do relógio comum. Rejeita vencidas, revogadas e antigas. |
| `Finish` | Registra resultado e evidência do titular vigente e encerra suas permissões. Requer saída comprovada para encaminhar ou liberar ocupação. Com posse encerrada e processo incerto, mantém quarentena. |
| `Handoff` e `ClaimReview` | O Orchestrator encaminha resultado registrado para `In Review` quando houver vaga. A aquisição da revisão usa a ocupação já existente, com novo titular, fence e prazo. O mesmo protocolo de projeção e lançamento vale para o Reviewer. A devolução para correção só reserva execução quando houver vaga. Revisão aguardando ou devolução com fila cheia mantém a coluna atual. |
| `Expire` | Sob lock, confere prazo e versão, revoga e registra quarentena uma vez. Mantém ocupação. Heartbeat, finalização e expiração são serializados. |
| `Recover` | O Orchestrator registra quiescência ou isolamento comprovado, inventário e decisão. Libera a quarentena e encaminha via transição permitida, respeitando tentativas, aprovações e estado remoto. Evidência insuficiente mantém bloqueio. |
| `Reconcile` e `GetStatus` | Reconciliador autorizado registra resultados observados por campo e divergências. Consulta retorna titularidade, prazos, WIP, idade da leitura, pendências e quarentenas. |

## Estados e ocupação

Máquina da concessão `Reserved → LaunchPending → Running → Closed`. `Reserved`, `LaunchPending` e `Running` podem ir a `Quarantined` por expiração, revogação ou parada inconclusiva. `Quarantined → Closed` requer recuperação autorizada. `Closed` guarda resultado definitivo. Nova tentativa tem nova concessão. Lançamento sem recibo permanece incerto até prova positiva do resultado.

A posição operacional da tarefa segue o fluxo do Project. `Ready → In Progress` reserva execução. Execução concluída pode ficar em `In Progress` sem titular enquanto espera vaga de revisão. `In Review` ocupa WIP mesmo antes do Reviewer e entre concessões de revisão. `In Review → In Progress` requer vaga de execução e decisão de devolução. Saídas para `Awaiting Approval`, `Blocked`, `Ready`, `Cancelled` e `Done` seguem as transições e condições do fluxo vigente. A expiração em revisão mantém a vaga de revisão. `Done` exige validação, aprovação e integração conforme a tarefa.

Contar a união de ocupações locais com itens do snapshot remoto completo, deduplicando por `(coluna, tarefa)`. Isso inclui trabalho manual conhecido e itens aguardando revisão ou recuperação. A alocação do destino e a transição da origem são atômicas no SQLite. A origem ainda visível no Project continua contando até confirmação remota e atualização da observação, mesmo que o destino local já conte. Leitura parcial, antiga ou conflito relevante suspende admissões afetadas. O piloto exige que operadores e automações respeitem um único fluxo de escrita das colunas controladas. Um escritor fora desse fluxo pode violar o WIP remoto. Se as duas colunas estiverem cheias e cada fila aguardar espaço na outra, escalar ao Orchestrator. A resolução exige concluir trabalho ou aplicar uma transição permitida com evidência e autorização, mantendo os limites.

## Sincronização com GitHub Projects

1. Ler Project completo e guardar revisão local da leitura, IDs resolvidos e estado esperado por campo. Validar escopo e permissões da configuração autorizada.
2. Gravar a intenção na mesma transação que muda a reserva ou a ocupação. O dispatcher autorizado serializa envio por item, confirma a revisão local corrente e compara valores externos observados aos esperados. Reusar o planejamento de campos da integração atual, com Status por último, e registrar o resultado de cada campo. `Execution ID` espelha a tentativa pertinente, e `Attempts` projeta o contador conforme a política. Preservar campos alheios à transição. Limpar `Execution ID` somente após revogar a posse e reconciliar a execução e seus efeitos em trânsito. Verificar que o valor observado corresponde ao ID confirmado dessa execução e confirmar a limpeza por releitura.
3. Confirmar mediante resposta e releitura. Após erro parcial, registrar os campos confirmados, o campo incerto e os ainda sem envio. Após falha conclusiva sem efeito ou confirmação de liquidação do envio, reler e retomar apenas campos pendentes da revisão corrente. Timeout com escrita possivelmente em trânsito bloqueia novas projeções e lançamentos do item. Uma releitura isolada mostrando o valor anterior não prova que a escrita deixou de poder chegar.
4. Se um humano, workflow ou outra integração alterar os campos esperados, bloquear e reconciliar com o Orchestrator. O mesmo vale para um `Execution ID` desconhecido ou uma issue removida/reanexada enquanto houver intenção pendente. Liberar capacidade da origem após confirmar o estado remoto e atualizar a leitura utilizada pela admissão.

O banco protege as transições locais. A API opera por campo e a integração atual pode retornar `partial_field_update`. O piloto requer exclusão de envios concorrentes e uma regra conservadora de intervenção diante de efeito remoto inconclusivo. Registrar o estado em trânsito antes de enviar. Após queda do dispatcher, reconciliar o envio antigo antes de substituir seu trabalho. A expiração de um lock do dispatcher não comprova a liquidação do envio. Reprocessar um evento obsoleto ou limpar ID por proximidade de nome pode sobrescrever a execução atual. [API de Projects](https://docs.github.com/en/issues/planning-and-tracking-with-projects/automating-your-project/using-the-api-to-manage-projects)

## Supervisão, recuperação e Git

- **Codex CLI 0.173.0.** A ajuda local confirma `exec --json` e `resume` por ID. A documentação descreve `thread.started/thread_id`, eventos do turno, `threadId/turnId` e `turn/interrupt` com `turn/completed` no App Server, apresentado como experimental na ajuda local. Encerramento de turno e encerramento de processos são sinais distintos. [Codex não interativo](https://learn.chatgpt.com/docs/non-interactive-mode) · [Codex App Server](https://learn.chatgpt.com/docs/app-server)
- **Orca 1.4.295.** O runtime local respondeu pronto e anunciou capacidades de fence, veredito de parada e eventos de sessão. O status registrou hooks Codex gerenciados. A ajuda lista IDs de sessão, handles de terminal e `orchestration worker-start/show/read/list/stop/abandon`. `worker-stop` atua por Dispatch supervisionado. `closed_agent_terminal` indica que Orca pediu o fechamento, e `stop_unknown` sinaliza ausência de prova de saída. Helpers mantidos abertos podem seguir ativos. `worker-abandon` cerca o Dispatch sem afirmar parada. Um terminal pode ter ID de sessão apenas após reportar e `agent wait` pode devolver `unproven`, `shared`, `fenced` ou timeout. Fonte local: `orca status --json`, `orca agent hooks status --json` e ajudas de `agent list/wait` e `orchestration worker-*`.
- **Capacidades a validar.** Comparar, em teste autorizado, supervisor de `codex exec` e adaptador Orca. Verificar correlação, progresso/parada após reconexão, filhos e lançamentos delegados. No Windows, avaliar Job Objects com associação antes da execução e sem escape configurado. Nenhum ciclo de lançamento/parada foi exercitado nesta etapa. IDs nativos e eventos são evidência suplementar. O projeto ainda precisa comprovar contenção e fonte de heartbeat, inclusive para agentes ou subagentes cujo ciclo o supervisor não observa. [Windows Job Objects](https://learn.microsoft.com/en-us/windows/win32/procthread/job-objects)

Fencing protege efeitos que passam pelo coordenador. O mediador valida a credencial e registra intenções de efeitos externos antes do envio. Revogação concorrente deixa qualquer efeito em trânsito sujeito à reconciliação, que deve terminar antes de nova execução. Restringir efetivamente escritas remotas e Git compartilhado aos caminhos controlados. Acesso direto dos workers a credenciais, outros worktrees ou refs compartilhadas invalida a garantia. Supervisão inconclusiva, PID reutilizado ou queda após lançamento sem recibo mantêm o bloqueio até evidência de quiescência ou isolamento e resolução dos efeitos em trânsito.

Reservar branch e worktree exclusivas por tentativa de execução. Fazer inventário em leitura de arquivos modificados, preparados e não rastreados, HEAD, commits, branch remota e PRs. Preservar área original, referências e PRs, inclusive na recuperação de uma entrega parcialmente publicada. O Orchestrator escolhe a retomada autorizada ou reaproveitamento de commits com referência à tentativa de origem. Na dúvida, encaminhar decisão humana. Reset, limpeza, rebase, force push, mudança de PR e merge exigem fluxo e autorização próprios.

## Invariantes obrigatórias

1. **Posse única e commit indivisível.** Uma concessão ou quarentena por tarefa. Concessão, tentativa, ocupação WIP e intenção de sincronização são confirmadas na mesma transação. Replay preserva o recibo sem criar concessão nova.
2. **Autoridade com prazo.** Operações do titular só avançam com época, instância, tentativa, fence e lease vigentes. Perda da referência temporal suspende admissões, renovações e efeitos afetados. Expiração revoga a posse e mantém a tarefa em quarentena até recuperação autorizada.
3. **WIP consistente.** Uma única revisão ativa de política e snapshot completo. A admissão e a transferência serializam a contagem por coluna, inclusive revisão em espera, ocupação em quarentena e divergência temporária de origem e destino. Impasse bilateral é escalado sem alocar vaga além do limite.
4. **Efeitos mediados e reconciliados.** O lançamento exige read-back da revisão vigente. Efeitos antigos que ainda não saíram são rejeitados. Efeitos possivelmente em trânsito impedem novo despacho até liquidação verificável. Revisões antigas da outbox ficam impedidas de sobrescrever a atual.
5. **Recuperação auditável.** Preservar diffs, commits e PRs. Exigir prova de parada ou isolamento e resolução dos efeitos incertos antes de nova tentativa. Respeitar o máximo configurável de três tentativas automáticas e preservar o histórico.

## Cenários e critérios de aceitação

| Invariante | Teste proposto em processos separados |
| --- | --- |
| Uma concessão titular ou quarentena por tarefa, mesmo com duas worktrees | Disputar a mesma issue usando barreira. Um grant, um evento de tentativa e um fence. Validar identidade após reanexar o cartão. |
| Limites transacionais por coluna, incluindo espera e divergência temporária | Disputar últimas vagas 3/2; entregar com revisão cheia; devolver revisão com execução cheia; simular ambas as colunas cheias e aguardando uma à outra; testar duas projeções atrasadas, itens manuais e leitura incompleta. |
| Prazo e fencing revogam autoridade antiga | Concorrer heartbeat, finish e dois reapers na fronteira do prazo. Testar lock prolongado, suspensão, reinício, relógio alterado, token antigo e restauração de backup com época nova. |
| Commit e replay preservam atomicidade | Injetar crash antes/depois do commit, repetir RequestId e tentar reutilizá-lo com payload distinto. Forçar contenção, disco cheio e falha de schema. Confirmar que quarta concessão automática é bloqueada. |
| Lançamento ambíguo e efeito remoto incerto preservam bloqueio | Derrubar supervisor entre intenção, lançamento e recibo. Simular timeout antes/depois da mutação, efeito atrasado, erro entre campos, rate limit, conflito humano e oscilação de workflow. |
| Recuperação preserva trabalho e verifica efeitos | Usar tentativa com árvore parcialmente viva, sessão desconectada e PID reutilizado. Verificar worktree suja, commits, push parcial e PR existente, com e sem prova de isolamento. |

## Critérios de autorização

A direção foi aprovada com condições pelo Product Owner e passou por verificação documental independente. Para autorizar o início da implementação, definir os responsáveis pelas escritas, a estratégia de recuperação e o escopo dos ensaios e obter autorização explícita. As escolhas e evidências ainda pendentes estão registradas no ADR. A sequência proposta começa pelas transações e testes locais, seguida pelo adaptador GitHub e pela prova controlada de supervisão.

Para autorizar ativação, demonstrar os cenários acima no ambiente alvo, confirmar o fluxo I1 e as automações do Project e demonstrar o bloqueio de escritas fora do mediador, a contenção do processo e de seus descendentes e o comportamento após parada inconclusiva. O piloto exige orçamento aprovado, tarefas internas reversíveis e de baixo risco e revisão humana antes do merge, conforme o planejamento aprovado no checkout de origem.

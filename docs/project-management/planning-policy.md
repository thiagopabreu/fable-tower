# Política de planejamento

## Princípios

- O GitHub Project **Fable Tower - Development** é a fonte oficial do planejamento operacional. Não manter backlog paralelo em Markdown.
- Planejar incrementalmente: manter poucas tarefas bem preparadas, priorizar o fluxo de valor e limitar trabalho em andamento sem impor cerimônias fixas.
- Scrumban é uma referência de fluxo, não um calendário de cerimônias. Replanejar quando houver nova evidência, bloqueio, mudança aprovada de prioridade ou alteração de dependência.
- Separar fatos, hipóteses, propostas e decisões aprovadas. Não transformar perguntas abertas do GDD em escopo aprovado.
- Tornar cada tarefa pequena o bastante para ter um agente responsável, dependências visíveis e critérios verificáveis.
- O Project Manager prepara e prioriza; o Orchestrator escolhe e coordena a execução; o Governor fiscaliza regras e permissões; o Product Owner/Game Director decide objetivos estratégicos e mudanças de escopo.

As regras de capacidade e WIP ficam em [Política Kanban](kanban-policy.md); os critérios de escalonamento ficam em [Política de aprovação](approval-policy.md).

## Decisões aprovadas em 7 de dezembro de 2026

O Product Owner aprovou o roadmap macro e o planejamento da semana de 7 a 13 de dezembro, com os ajustes abaixo. O planejamento usa Rolling Wave Planning com Kanban. As próximas entregas são detalhadas conforme suas dependências amadurecem. O GitHub Project continua sendo a fonte oficial para o backlog e a fila Ready.

### Direção e milestones

| Frente | Sequência aprovada |
| --- | --- |
| Infraestrutura de produção | **I1** — entrada e conclusão verificáveis com templates e validações. **I2** — reserva e controle da execução. **I3** — piloto controlado com integração ao Orchestrator, Agentic Loop, scheduler e monitoramento e controle de consumo. |
| Desenvolvimento do jogo | **J1** — estabilização do protótipo e referência reproduzível para playtest. **J2** — sinergias e composição, com as mecânicas amadurecidas pelo Game Designer dentro dos requisitos aprovados. Magias em combate permanecem como iniciativa futura. |

A infraestrutura tem prioridade estratégica temporária. A distribuição inicial de esforço é de **70% para infraestrutura e 30% para o jogo**, sujeita a revisão. A meta aprovada é validar o fluxo de execução autônoma controlada **até 30 de dezembro de 2026**. A preparação de I2 pode avançar em paralelo a I1. A validação do piloto depende do fluxo verificável de I1 e dos controles comprovados de I2.

### Inicialização da infraestrutura e reconciliação

- O **Project Manager** especifica os requisitos dos templates de issue e PR, da Definition of Ready e da Definition of Done. O **Developer** implementa os templates e os validadores sob coordenação do **Orchestrator**.
- O Product Owner autorizou **I1.1 a I1.5** como atividades excepcionais de inicialização, com rastreamento temporário por branches e Pull Requests enquanto a publicação do backlog estiver bloqueada. A exceção cobre esse conjunto de atividades.
- A publicação de issues e milestones aguarda templates e validadores integrados à `main`, conferência das automações do Project pelo operador e reconciliação pelo Project Manager. Na reconciliação, conferir o que foi efetivamente integrado e validado nos PRs, identificar trabalho ainda em andamento e ajustar o planejamento às evidências antes de preparar os itens restantes. Usar os PRs como registro das entregas de inicialização e evitar duplicatas no Project.

### Reserva e condições do piloto

- **I2.1 tem início supervisionado aprovado.** O Architect deve avaliar a proposta técnica de reserva atômica, SQLite compartilhado como opção, identificação de instâncias, heartbeat, expiração, recuperação e controle de concorrência e WIP. A autorização cobre a avaliação e a proposta técnica. A implementação segue as aprovações aplicáveis.
- O piloto inicial fica limitado a tarefas internas, reversíveis e de baixo risco, com revisão humana antes do merge. O orçamento definitivo de execução será estabelecido antes da ativação do piloto. A execução autônoma paralela depende da validação prévia do mecanismo de reserva.

### Revisão aprovada para o piloto sequencial

O Product Owner adiou a implementação do Task Reservation Service em .NET. A milestone I2 e as issues #11 a #18 ficam como evolução futura, com as dependências preservadas. A avaliação de contenção da #10 segue aplicável ao piloto. O parecer da #9 e o contrato I2.1 ficam como referências para retomar I2.

I3 passa a seguir esta ordem: confirmar capacidades nativas do Orca e do Codex, garantir um único despachante, definir o Agentic Loop sequencial, estabelecer paradas e recuperação de falhas, aplicar agendamento e limites e validar um piloto supervisionado de 30 minutos. A ampliação gradual para a janela das 09h às 12h depende da evidência do piloto e de autorização própria. A meta de validação permanece em 30 de dezembro de 2026.

O Orchestrator é o único despachante autorizado. O piloto admite uma tarefa em execução por vez e usa primeiro os recursos nativos e os scripts, contratos e validadores existentes. Scripts determinísticos podem complementar os controles necessários. O limite de uma execução vale para o piloto. A [política Kanban](kanban-policy.md) distingue as promoções prioritárias durante o replanejamento da reposição automática de até três cards quando Ready estiver vazio. As duas seguem o limite de sete cards. As frentes J1 e J2 seguem no planejamento.

O piloto inicial dura até **30 minutos** e admite **um executor e um Reviewer por vez**, dentro da guarda e das regras de WIP. O escopo permanece limitado a tarefas internas, reversíveis e de baixo risco, com orçamento aprovado antes da ativação e **merge exclusivamente humano**. O fim da janela ou uma parada inconclusiva impede novo despacho até a reconciliação da tarefa em curso. A evolução para execução paralela segue condicionada à validação da reserva.

O teto do piloto é de **duas tentativas totais de execução por tarefa**. Conferir o total em `Attempts` e a evidência da tentativa antes de autorizar novo lançamento. Uma correção que inicie outra execução conta para o mesmo teto. A consulta de um recibo ou a repetição idempotente da mesma tentativa preserva a contagem. Ao atingir o teto, impedir outro lançamento da tarefa, preservar o histórico, os recibos, o trabalho e as evidências disponíveis e encaminhar o caso ao Orchestrator. A [#23](https://github.com/thiagopabreu/fable-tower/issues/23) aplica esse controle junto com parada e reconciliação.

O parecer consultivo encontrou Run, Dispatch supervisionado, consulta e parada de workers e agendamento na CLI do Orca, além de saída JSON e sandbox explícito no Codex. A execução manual do Orca pode ignorar o precheck do agendamento, então a proposta aplica a mesma guarda na entrada manual e agendada. O Architect recomenda testar uma guarda de instância local compartilhada entre worktrees e um registro mínimo para reconciliar o trabalhador após queda. O fim do turno ou o pedido de fechamento do terminal ainda requer evidência de término do processo e de seus descendentes. O parecer foi obtido em leitura. A contenção e a ausência de sobreposição ainda precisam ser demonstradas.

O Product Owner autorizou o início da avaliação da [issue #20](https://github.com/thiagopabreu/fable-tower/issues/20), incluindo testes controlados e não destrutivos dos recursos nativos, e manteve a autorização supervisionada da [issue #10](https://github.com/thiagopabreu/fable-tower/issues/10). Também aprovou formalmente a entrega documental da [issue #9](https://github.com/thiagopabreu/fable-tower/issues/9), integrada pelo [PR #19](https://github.com/thiagopabreu/fable-tower/pull/19). O adiamento da implementação em .NET continua em vigor.

O Product Owner autorizou o início supervisionado da [issue #21](https://github.com/thiagopabreu/fable-tower/issues/21) após a validação da dependência #20. Priorizar mecanismos nativos comprovados do Orca para controlar a entrada do despachante. Se forem insuficientes, avaliar scripts determinísticos simples dentro do escopo aprovado. A autorização exclui a implementação do Task Reservation Service em .NET, cuja retomada exige decisão própria.

### MVP autônomo iniciado manualmente

Em 8 de dezembro de 2026, o Product Owner retirou o agendamento automático do caminho crítico. O Product Owner inicia o ciclo manualmente. Depois da ativação autorizada, o Orchestrator conduz a operação dentro dos limites aprovados sem supervisão constante. A guarda existente é obrigatória para a admissão. A #31 registra evidência experimental e a lacuna de imposição técnica, enquanto a #24 deve comprovar que a entrada operacional escolhida aplica a guarda independentemente de instruções no prompt. Os requisitos exclusivos de agendamento ficam adiados. O caminho do MVP passa por #23, #24 e #25, com a base já provisionada na #30.

O primeiro ciclo prioriza tarefas reais do jogo, elegíveis, reversíveis e de baixo risco. Cada unidade de trabalho na mesma issue deve ter escopo, artefatos, responsável, identificador de execução e worktree registrados antes da atribuição. Especialistas distintos podem atuar na mesma issue por unidades independentes. Dentro do WIP e da guarda vigentes, qualquer sobreposição de arquivos, refs ou responsabilidades exige serialização. Se a exclusividade e a separação de escopo não forem verificáveis, executar uma unidade por vez. A mesma unidade só pode ter uma atribuição ativa. Preservar os limites de tentativas e de sessão do piloto.

Para este MVP, a decisão anterior de merge exclusivamente humano cede à integração automática elegível por PR conforme a [política de aprovação](approval-policy.md), após validação do fluxo e autorização de ativação. Tarefas que exigem decisão humana ficam em Awaiting Approval. O Orchestrator pode continuar com tarefas independentes depois de registrar a pendência e reconciliar a execução anterior, respeitando guarda e WIP.

## Preparação e priorização

Uma tarefa entra em **Ready** somente quando seu objetivo, escopo, entregáveis, critérios de aceitação, validação, restrições e dependências estão definidos; o agente, a autonomia e os demais metadados obrigatórios estão preenchidos; e não há decisão ou impedimento pendente que inviabilize o início.

Para seleção automática, Status, Priority, Agent, Department, Complexity, Autonomy e Risk devem estar definidos com opções válidas; Attempts e datas podem ficar vazios quando ainda não definidos.

Prioridade P0–P3 deve refletir impacto e urgência relativos no contexto do projeto. Não presumir prazos ou metas que não foram aprovados. Usar Milestone para agrupamento por entrega aprovada, Parent issue para hierarquia e Labels para classificação complementar, sem repetir texto desnecessário da issue.

## Responsabilidades e limites

| Papel | Responsabilidade operacional |
| --- | --- |
| Project Manager | Define o que precisa ser feito e sua prioridade; prepara tarefas; gerencia roadmap, dependências, riscos, bloqueios e acompanhamento. |
| Orchestrator | Seleciona tarefas elegíveis, distribui atividades, coordena execução e trata falhas operacionais. |
| Governor | Fiscaliza conformidade, regras e limites de permissão; identifica violações. |
| Product Owner / Game Director | Aprova objetivos estratégicos, mudanças de escopo e decisões de produto que exijam intervenção humana. |
| Especialistas | Executam o trabalho dentro da disciplina, tarefa, permissões e critérios recebidos. |

O Project Manager não implementa funcionalidades, altera código ou assets do jogo, realiza merge nem modifica regras de outros agentes. Instruções de agentes descrevem responsabilidades; não constituem, por si, controles técnicos de segurança.

> **Estado do Governor:** o inventário local não contém perfil, configuração ou definição operacional do Governor. O papel descrito nesta política é somente uma fronteira de responsabilidade solicitada; não indica um agente ativo nem um controle técnico. Nenhuma definição do Governor foi criada ou alterada nesta etapa.

## Elegibilidade para seleção automática

Uma tarefa só pode ser indicada como elegível quando todos os itens abaixo forem verdadeiros:

1. Status `Ready`.
2. Autonomy `Autonomous`.
3. Agent definido.
4. Critérios de aceitação presentes e verificáveis no corpo da issue.
5. Dependências identificadas e concluídas conforme o [contrato de tarefas](task-contract.md): Status `Done`, issue fechada com motivo `COMPLETED` e merge confirmado se houver PRs de fechamento vinculados.
6. Execution ID vazio, indicando ausência de reserva registrada.
7. Nenhum bloqueio identificado; status `Blocked` ou bloqueio explícito impede seleção.
8. Os dados obrigatórios podem ser lidos e interpretados sem ambiguidade.

A falta de qualquer informação impede seleção automática e deve ser reportada como motivo de inelegibilidade. A consulta não cria uma reserva e não elimina condições de corrida: até existir reserva distribuída atômica, a lista é apenas uma fotografia e o Orchestrator precisa revalidar antes de iniciar trabalho.

## Replanejamento e relatórios

Replanejar em resposta a eventos verificáveis: conclusão/validação de tarefas, dependências bloqueadas ou liberadas, risco novo, falha operacional, evidência de playtest ou decisão aprovada. Relatórios devem mostrar estado, mudanças relevantes, bloqueios, dependências, riscos e decisões humanas pendentes, com links para issues do Project.

Não executar o planejamento real do jogo apenas por existir esta política; cada item operacional requer definição e autoridade apropriadas.

## Propostas de integração com as instruções existentes

As seguintes alterações são propostas para avaliação posterior; este documento não altera perfis nem regras de governança:

- **Orchestrator:** consultar a lista de elegíveis do Project como entrada operacional, revalidar status/dependências/Execution ID imediatamente antes de distribuir, atualizar os estados e registrar motivos de falha. Não interpretar a consulta como reserva atômica.
- **Governor:** fiscalizar limites de owner/repositório/projeto, permissões efetivas, dry-run e ausência de credenciais em logs; tratar instruções de agentes como política, não como controle técnico; sinalizar que a seleção não protege contra concorrência até existir reserva distribuída.

As mudanças requerem revisão nos arquivos de governança correspondentes e não foram realizadas nesta entrega.

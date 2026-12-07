# Política de planejamento

## Princípios

- O GitHub Project **Fable Tower - Development** é a fonte oficial do planejamento operacional. Não manter backlog paralelo em Markdown.
- Planejar incrementalmente: manter poucas tarefas bem preparadas, priorizar o fluxo de valor e limitar trabalho em andamento sem impor cerimônias fixas.
- Scrumban é uma referência de fluxo, não um calendário de cerimônias. Replanejar quando houver nova evidência, bloqueio, mudança aprovada de prioridade ou alteração de dependência.
- Separar fatos, hipóteses, propostas e decisões aprovadas. Não transformar perguntas abertas do GDD em escopo aprovado.
- Tornar cada tarefa pequena o bastante para ter um agente responsável, dependências visíveis e critérios verificáveis.
- O Project Manager prepara e prioriza; o Orchestrator escolhe e coordena a execução; o Governor fiscaliza regras e permissões; o Product Owner/Game Director decide objetivos estratégicos e mudanças de escopo.

As regras de capacidade e WIP ficam em [Política Kanban](kanban-policy.md); os critérios de escalonamento ficam em [Política de aprovação](approval-policy.md).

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

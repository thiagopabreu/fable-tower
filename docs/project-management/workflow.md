# Fluxo de trabalho

## Estados

O campo Status do GitHub Project usa: `Backlog`, `Ready`, `In Progress`, `In Review`, `Awaiting Approval`, `Blocked`, `Done` e `Cancelled`.

| Estado atual | Transições permitidas | Condição |
| --- | --- | --- |
| Backlog | Ready, Cancelled | Ready exige tarefa preparada; Cancelled exige motivo registrado. |
| Ready | In Progress, Backlog, Blocked, Cancelled | Orchestrator seleciona e inicia; voltar a Backlog quando faltar preparação; Blocked requer motivo. |
| In Progress | In Review, Awaiting Approval, Blocked, Ready, Cancelled | Implementação concluída encaminha à validação; aprovação humana pendente vai a Awaiting Approval; cancelar ou devolver exige motivo. |
| In Review | In Progress, Awaiting Approval, Done, Blocked, Cancelled | Reprovação/alterações devolvem a In Progress; aprovação humana pendente aguarda; Done só após validação e integração exigidas. |
| Awaiting Approval | Done, In Progress, Blocked, Cancelled | Aprovação aceita permite concluir; mudanças solicitadas voltam a In Progress; decisão pendente mantém o estado. |
| Blocked | Backlog, Ready, In Progress, In Review, Awaiting Approval, Cancelled | Remover o bloqueio, restaurar o estado adequado ao trabalho e registrar a causa resolvida; não avançar automaticamente sem revalidação. |
| Done | — | Estado terminal operacional. Reabertura requer avaliação explícita e registro do motivo; preferir issue corretiva vinculada quando se tratar de novo trabalho. |
| Cancelled | — | Estado terminal. Novo escopo requer nova issue; não reabrir automaticamente. |

A tabela de transições é uma política operacional manual nesta etapa. `Update` aceita valores válidos de Status sem impor transições, WIP ou aprovação; antes de alterar Status, o Orchestrator deve conferir a transição e a capacidade da coluna de destino. A consulta `Eligible` não faz essa conferência e não reserva a tarefa.

Toda transição deve preservar histórico do Project e registrar contexto necessário na issue. Um agente executor não deve alterar prioridade ou escopo unilateralmente; encaminhar mudanças relevantes ao Project Manager e, quando estratégicas, ao Product Owner/Game Director.

## Revisão, aprovação e conclusão

Um Pull Request aberto pode justificar `In Review`; ele não torna a tarefa `Done`. Se a tarefa exigir integração, só pode ir a `Done` após validação, aprovação requerida e integração efetiva. Se não houver PR ou integração no escopo, ainda são necessários os critérios de aceitação e a validação definidos na issue.

`Awaiting Approval` representa decisão humana explicitamente exigida pela issue ou pela governança. A aprovação deve ser registrada antes de concluir. Falhas de critério retornam a `In Progress`; bloqueios conhecidos usam `Blocked`, com descrição e dependência associadas.

## Automações do GitHub Projects

A validação da [issue #2](validation-evidence.md) mostrou que fechar uma issue como `NOT_PLANNED` pôde sobrescrever `Cancelled` com `Done`. A primeira leitura do teste também encontrou a issue já fechada como `COMPLETED`, sem evidência suficiente para identificar a causa. Confirme as regras ativas em **Project → Workflows** antes de usar o fluxo com tarefas reais. As recomendações abaixo exigem ação do operador e não foram aplicadas nesta entrega.

| Automação | Configuração recomendada | Motivo |
| --- | --- | --- |
| **Item closed** | Desativar a regra que grava `Done` no fechamento. | Uma issue fechada pode estar cancelada ou ter sido encerrada antes da validação. |
| **Pull request merged** | Desativar a promoção automática a `Done`. | O merge de um PR, por exemplo de uma entrega parcial, não confirma toda a aprovação ou integração da tarefa. |
| **Auto-close issue** | Desativar o fechamento por mudança de Status. | Mover um cartão pode encerrar a issue antes da validação ou registrar um motivo de fechamento incompatível. |
| **Sync with issue status** | Manter a sincronização desativada e revisar os demais workflows separadamente. | A sincronização acopla os dois estados. Desativá-la não desliga as demais automações. |
| **Item reopened** / **Pull request linked to issue** | Desativar mudanças automáticas de Status. | Reabertura ou vínculo de PR não revalidam dependências, capacidade, aprovação ou critérios da tarefa. |
| **Item added to project** | Se usada, limitar a inicialização a `Backlog` e evitar sobrescrever a inicialização da integração. | Adicionar um item não significa que o contrato passou pela preparação para `Ready`. |
| **Auto-add to project** / **Auto-archive items** | Caso sejam necessários, usar filtros restritos de entrada e arquivar após conferência dos estados terminais. | Adição não implica prontidão. Arquivar mantém o histórico e os campos, mas pode ocultar divergências das vistas de operação. |

Até o operador revisar essas regras, releia o estado e o motivo de fechamento da issue junto com o Status do Project após fechar, reabrir ou integrar. Para cancelamento, confira `CLOSED/NOT_PLANNED` e `Cancelled`; se o fechamento sobrescrever o campo, corrija o Status e releia. Se a evidência de entrega for incompleta ou contraditória, mantenha as tarefas dependentes fora do despacho e reconcilie a conclusão antes de continuar.

Referências do GitHub: [automações nativas](https://docs.github.com/en/issues/planning-and-tracking-with-projects/automating-your-project/using-the-built-in-automations), [sincronização de estados](https://docs.github.com/en/issues/tracking-your-work-with-issues/learning-about-issues/about-issue-statuses) e [arquivamento automático](https://docs.github.com/en/issues/planning-and-tracking-with-projects/automating-your-project/archiving-items-automatically).

### Incidente de publicação de 7 de dezembro de 2026

Na primeira publicação do backlog, as issues #6 a #13 foram fechadas como `COMPLETED` logo após serem adicionadas ao Project. A trilha registra mudança de Status pelo bot de automação. A issue #13 chegou a `Done` sem execução, validação ou integração da entrega. A publicação foi interrompida. O operador revisou as automações e testou a reabertura da #6 antes de autorizar a recuperação do lote. [Histórico da #6](https://github.com/thiagopabreu/fable-tower/issues/6) · [Histórico da #13](https://github.com/thiagopabreu/fable-tower/issues/13)

Após criar, reabrir ou atualizar uma issue ou card, releia o estado e o motivo no GitHub e o Status e os metadados esperados no Project. Antes de avançar o lote, confirme também os vínculos relevantes, como milestone e dependências. Se uma mudança automática divergir do resultado esperado, suspenda as escritas, preserve números de issues e RequestIds e registre a evidência da releitura. Ao retomar com autorização, reconcilie os itens existentes antes de criar os seguintes.

## Eventos que podem disparar replanejamento

- Critério de aceitação validado ou reprovado.
- Dependência concluída, alterada ou bloqueada.
- Novo risco ou bloqueio comprovado.
- Falha operacional ou tentativas excedidas.
- Aprovação, rejeição ou mudança de escopo pelo Product Owner.
- Evidência nova de teste/playtest que afete prioridades.

## Dependências futuras

Esta etapa fornece consultas determinísticas e seleção informativa. Não implementa scheduler, reserva distribuída nem Agentic Loop. Uma execução futura deverá definir aquisição/liberação atômica da reserva, expiração e recuperação de reservas órfãs, concorrência, idempotência das tentativas e trilha de eventos antes de executar tarefas automaticamente.

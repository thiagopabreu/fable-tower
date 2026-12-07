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

Toda transição deve preservar histórico do Project e registrar contexto necessário na issue. Um agente executor não deve alterar prioridade ou escopo unilateralmente; encaminhar mudanças relevantes ao Project Manager e, quando estratégicas, ao Product Owner/Game Director.

## Revisão, aprovação e conclusão

Um Pull Request aberto pode justificar `In Review`; ele não torna a tarefa `Done`. Se a tarefa exigir integração, só pode ir a `Done` após validação, aprovação requerida e integração efetiva. Se não houver PR ou integração no escopo, ainda são necessários os critérios de aceitação e a validação definidos na issue.

`Awaiting Approval` representa decisão humana explicitamente exigida pela issue ou pela governança. A aprovação deve ser registrada antes de concluir. Falhas de critério retornam a `In Progress`; bloqueios conhecidos usam `Blocked`, com descrição e dependência associadas.

## Eventos que podem disparar replanejamento

- Critério de aceitação validado ou reprovado.
- Dependência concluída, alterada ou bloqueada.
- Novo risco ou bloqueio comprovado.
- Falha operacional ou tentativas excedidas.
- Aprovação, rejeição ou mudança de escopo pelo Product Owner.
- Evidência nova de teste/playtest que afete prioridades.

## Dependências futuras

Esta etapa fornece consultas determinísticas e seleção informativa. Não implementa scheduler, reserva distribuída nem Agentic Loop. Uma execução futura deverá definir aquisição/liberação atômica da reserva, expiração e recuperação de reservas órfãs, concorrência, idempotência das tentativas e trilha de eventos antes de executar tarefas automaticamente.

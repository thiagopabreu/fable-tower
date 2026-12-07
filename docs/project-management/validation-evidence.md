# Evidências da validação da integração

Validação controlada executada em 2026-12-07 em `thiagopabreu/fable-tower`, Project **Fable Tower - Development** (`PVT_kwHOAtdYOM4Bu9BT`). A autorização cobriu somente a issue abaixo; não foi despachada a um especialista e não houve tarefa de desenvolvimento.

## Issue autorizada

- Título: `[VALIDATION] Project Manager GitHub Integration`
- URL: <https://github.com/thiagopabreu/fable-tower/issues/2>
- RequestId: `3c07bf2f-9c1b-49ce-9455-851312d9dd00`
- Resultado final observado: issue `CLOSED`, motivo `NOT_PLANNED`, Project Status `Cancelled`.
- Contagem ao final: exatamente uma issue com esse título.

## Resultados observados

| Verificação | Resultado |
| --- | --- |
| Dry-run de Create | Plano JSON confirmou criação, associação ao Project e campos iniciais sem mutação. |
| Create aplicado | Criou issue #2, adicionou ao Project e preencheu Status `Backlog`, Priority `P3`, Agent `Project Manager`, Department `Management`, Complexity `XS`, Autonomy `Autonomous`, Risk `Low` e Attempts `0`. |
| List e Get | Retornaram a issue, conteúdo do contrato, campos e associação ao Project. |
| Update | Mudou Status para `Ready` e Priority para `P2`; alteração de Agent também foi aplicada e restaurada para o teste negativo. |
| Eligible completo | Incluiu #2 quando a issue estava aberta, em `Ready`, sem Execution ID, com contrato válido, Agent e dependências concluídas/vazias. |
| Eligible sem Agent | Excluiu #2 com motivo `agent_missing_or_invalid`; o Agent foi restaurado ao final do teste. |
| Idempotência | Repetir Create com a mesma RequestId foi no-op (`issueCreated=false`, `membershipAdded=false`), preservou `Ready`/`P2` e a consulta confirmou uma issue com o título exato. |
| Encerramento | `gh issue close --reason "not planned"` fechou a issue; leitura final confirmou `CLOSED`/`NOT_PLANNED` e Status `Cancelled`. |

Fechar a issue acionou automação do Project que definiu Status `Done`. O campo foi então atualizado para `Cancelled` pela camada e confirmado novamente por Get e `gh issue view`. Portanto, ao cancelar issue no Project, confira o Status depois do fechamento.

Na primeira leitura do teste, antes da elegibilidade positiva, a issue apareceu como `CLOSED`/`COMPLETED`; ela foi reaberta na mesma issue para completar os casos elegível e inelegível. O histórico não permite atribuir com segurança a causa desse primeiro fechamento. A validação terminou com o estado solicitado `CLOSED`/`NOT_PLANNED` e Status `Cancelled`.

## Verificações locais

- GitHub CLI `2.106.0`; autenticação válida, acesso ADMIN ao repositório e permissão de atualização no Project.
- `Validate` confirmou repositório, projeto, ID e 23 campos/opções existentes.
- Testes simulados: **66 PASS**, zero chamadas remotas.
- Sintaxe dos scripts PowerShell analisada com o parser do Windows PowerShell 5.1; `PlanningPolicy.psd1` carregado sem erro.
- Testes de parâmetros inválidos, falhas simuladas, paginação, ausência de itens, dry-run, contratos/dependências e campos ausentes cobertos pela suíte simulada.

Esta evidência registra a issue de validação da infraestrutura; não representa planejamento real do jogo.

## Revalidação antes do Pull Request

- `Validate`, `List`, `Get` e `Eligible` em leitura confirmaram os 23 campos, a issue #2 em `Cancelled` e `CLOSED/NOT_PLANNED` e zero tarefas elegíveis.
- A suíte simulada passou em 73 verificações, com zero chamadas remotas. Incluiu dependências com PR aberto, fechado sem merge e mesclado, motivo de fechamento ausente, referências de PR incompletas, cursores alternantes e exemplos cercados de código.
- O build .NET concluiu com zero avisos e erros. A importação Godot .NET em modo headless e a cena de integração `PrototypeBaseline.tscn` passaram.

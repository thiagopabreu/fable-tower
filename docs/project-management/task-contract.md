# Contrato de tarefas GitHub Issues

Cada issue operacional deve conter apenas contexto de execução suficiente. Prioridade, status, agente, complexidade, autonomia, risco, tentativas e datas ficam nos campos do GitHub Project; não copiar esses metadados para o corpo.

## Estrutura do corpo

```markdown
## Objetivo
Resultado observável que a tarefa deve produzir.

## Contexto
Fatos, decisões aprovadas e links necessários para entender a necessidade.

## Escopo
Trabalho autorizado e limites concretos desta tarefa.

## Fora de escopo
Nenhum

## Entregáveis
Arquivos, artefatos ou resultados que serão apresentados.

## Critérios de aceitação
- [ ] Condição verificável, com resultado esperado.
- [ ] Condição verificável, com resultado esperado.

## Dependências
Nenhuma

## Estratégia de validação
Verificações e evidências necessarias para cada criterio.

## Restrições
Permissões, arquivos, integrações e limites operacionais.

## Aprovação humana
Nenhuma

## Bloqueios
Nenhum
```

As onze seções do modelo devem aparecer uma vez e conter informação. Para ser elegível, a integração exige os formatos exatos: critérios em checklists `- [ ] ...`; Dependências igual a `Nenhuma` ou linhas `- #123`; Bloqueios igual a `Nenhum`; Aprovação humana igual a `Nenhuma`. Use `Nenhum` em Fora de escopo quando não houver exclusões. O seletor falha fechado quando qualquer seção estiver ausente, repetida ou vazia.

Uma dependência declarada no corpo ou pelo vínculo nativo deve pertencer ao repositório e Project, ter Status `Done` e estar `CLOSED` com motivo `COMPLETED`. Se o GitHub listar PRs de fechamento vinculados, pelo menos um precisa estar confirmado como mesclado. Um item arquivado ainda pode satisfazer essas condições. Sem vínculo, o seletor não consegue inferir se havia integração obrigatória. O Orchestrator confere a validação, as aprovações e a integração exigida antes do despacho.

## Metadados no Project

Preencher os campos existentes conforme a tarefa:

- `Status`, `Priority`, `Agent`, `Department`, `Complexity`, `Autonomy`, `Risk`.
- `Attempts` e `Execution ID` para acompanhamento e reserva registrada.
- `Start Date` e `Target Date` apenas quando definidos.
- Milestone, Parent issue, Linked pull requests e Labels nativos quando aplicáveis.

Não criar campos duplicados. Datas não são compromissos de produto sem aprovação apropriada. `Execution ID` é metadado de rastreio, não um mecanismo atômico de lock.

## Critério de prontidão

Uma issue pode avançar a `Ready` quando o corpo tem as seções completas; critérios são verificáveis; dependências e decisões prévias estão resolvidas ou claramente encadeadas; metadados obrigatórios estão preenchidos; e autonomia corresponde ao nível de intervenção humana autorizado.

A ausência de critério, agente, autonomia, dependência clara ou informação interpretável impede seleção automática. Questões de produto ou escopo sem decisão aprovada devem permanecer fora de `Ready` até resolução.

# Política de revisão e aprovação

## Revisão elegível ao Reviewer

O Reviewer pode aprovar qualidade e conformidade de uma entrega quando todos os seguintes pontos forem verdadeiros:

- A tarefa atende um objetivo e escopo já aprovados, sem ampliação ou interpretação nova de produto.
- Complexidade deve ser `XS` ou `S`, risco `Low` e autonomia `Autonomous` para aprovação pelo Reviewer.
- A mudança permanece dentro de contratos e arquitetura aprovados; não altera contrato compartilhado, regras de gameplay ou governança.
- Todos os critérios de aceitação estão verificáveis e acompanhados de evidências, com testes/validações passando conforme a estratégia definida.
- Dependências estão concluídas, nenhum bloqueio permanece e não existem divergências ou informações ambíguas.

O Reviewer retorna resultado por critério, evidências, problemas e recomendação. Validação reprovada significa falha comprovada: corrigir e validar novamente, sem permitir que Reviewer ou decisor humano a converta em Done. Evidência ausente, inconclusiva ou conflitante impede aprovação pelo Reviewer e exige esclarecimento; se uma decisão humana for necessária, registrar em Awaiting Approval. A aprovação do Reviewer significa somente que a entrega passou pela revisão delegada; não concede permissão de merge nem substitui controles do repositório.

## Quando exigir aprovação humana

Encaminhar para aprovação do Product Owner/Game Director quando houver qualquer um destes casos:

- Complexidade `M`, `L` ou `XL`, risco `Medium` ou `High`, ou autonomia `Supervised`/`Manual` exigem aprovação humana.
- Mudança de objetivo, escopo, prioridade estratégica, regra de gameplay, roadmap ou decisão de produto.
- Impacto arquitetural significativo, alteração de contrato compartilhado, migração ou decisão técnica com efeitos amplos.
- Desvio dos critérios aprovados, efeitos colaterais não previstos, impacto relevante em dados ou segurança, ou risco fora da tolerância aprovada.
- Evidência de validação ausente, inconclusiva ou conflitante; critério subjetivo; dependências sem estado verificável; ou qualquer informação obrigatória ausente.
- O contrato da tarefa exige explicitamente decisão humana ou a política de governança exige-a.

Há duas decisões distintas: aprovação prévia de objetivo/escopo e autorização de início; e aprovação da entrega após validação. Complexidade `M`/`L`/`XL`, risco `Medium`/`High` e autonomia `Supervised`/`Manual` exigem decisão humana antes de qualquer despacho supervisionado. Essas faixas nunca são selecionadas automaticamente, mesmo após aprovação: `Eligible` bloqueia M/L/XL e Medium/High e exige `Autonomous` e `Aprovação humana: Nenhuma`. Após aprovação humana explícita, qualquer despacho supervisionado/manual ocorre fora do seletor e depende de coordenação do Orchestrator. O seletor não detecta impacto arquitetural, escopo ambíguo ou outras condições inferidas do corpo; o Orchestrator deve verificar essas condições antes de despachar. Se uma necessidade de aprovação só surgir durante a validação, registrar `Awaiting Approval` e obter decisão humana antes de concluir.

Após a execução, o Reviewer pode aprovar a qualidade da entrega somente dentro dos critérios da seção anterior. Uma validação reprovada exige correção e nova validação, ou `Blocked` se houver impedimento. Nem aprovação do Reviewer nem aprovação humana converte uma falha em `Done`. Evidência ausente ou inconclusiva é uma questão de decisão/esclarecimento e pode ir a `Awaiting Approval`; não se aplica a uma falha comprovada.

Na ausência de informação suficiente para classificar escopo, risco, autonomia, arquitetura ou validação, não presumir aprovação do Reviewer: manter fora de `Ready` ou usar `Awaiting Approval`, conforme o momento da decisão, e pedir decisão humana. A aprovação humana deve registrar decisão e evidência na issue antes de avançar.

## Limites de autoridade

Reviewer verifica a entrega e recomenda aprovar, corrigir ou escalar. Project Manager identifica o tipo de aprovação e prepara o pedido, sem conceder aprovação de produto. Orchestrator coordena a execução e atualiza estados operacionais. Product Owner/Game Director decide as questões humanas indicadas.

Nenhuma aprovação do Reviewer autoriza merge, publicação, deploy ou ampliação de permissão. Essas operações seguem controles do repositório e exigem autorização própria quando aplicável. `Done` só é permitido depois que critérios, aprovação requerida e integração exigida estiverem efetivamente concluídos.

# Definition of Ready e Definition of Done

## Definition of Ready

Uma issue está pronta para entrar em `Ready` quando todos os itens aplicáveis forem atendidos. Os metadados operacionais pertencem aos campos do GitHub Project.

- [ ] O objetivo descreve um resultado observável e o contexto registra decisões aprovadas e referências necessárias.
- [ ] Escopo, exclusões, entregáveis e restrições definem limites autorizados e interpretáveis.
- [ ] Cada critério de aceitação descreve uma condição verificável e seu resultado esperado.
- [ ] A estratégia de validação associa verificações e evidências aos critérios.
- [ ] Dependências estão resolvidas ou claramente encadeadas. Registre `Nenhuma` quando não houver dependências. Os bloqueios conhecidos estão resolvidos.
- [ ] Aprovações de produto, escopo e início exigidas foram obtidas e registradas.
- [ ] `Status`, `Priority`, `Agent`, `Department`, `Complexity`, `Autonomy` e `Risk` estão preenchidos com opções válidas no Project.
- [ ] A autonomia corresponde à intervenção humana autorizada e não há decisão pendente que impeça o início.

## Definition of Done

Uma tarefa só pode ser concluída depois de atender aos critérios abaixo. Aprovação do Reviewer não substitui aprovação humana nem autoriza merge.

- [ ] Todos os critérios de aceitação foram validados, marcados na issue e acompanhados de evidências.
- [ ] As verificações proporcionais ao impacto, definidas na estratégia de validação, foram executadas, passaram e tiveram seus resultados registrados. Os checks obrigatórios da CI estão aprovados.
- [ ] Revisão independente foi concluída quando aplicável, sem achados bloqueadores pendentes.
- [ ] Aprovações humanas exigidas pela issue ou pela política foram registradas antes da conclusão.
- [ ] Dependências e integração exigida foram confirmadas; PR aberto ou merge isolado não comprova a conclusão integral.
- [ ] O Project registra o estado final e a issue contém contexto e evidências suficientes para auditoria.

### Validação proporcional ao impacto

| Alteração | Evidência esperada |
| --- | --- |
| Documentação | Conferir consistência, referências e escopo. Registrar a revisão. |
| Scripts | Executar testes específicos dos comportamentos alterados e dos contratos afetados. |
| Infraestrutura | Executar ensaios operacionais correspondentes à mudança em ambiente autorizado. |
| Código do jogo | Compilar e executar os testes pertinentes aos sistemas afetados. |
| Alterações transversais | Executar validação abrangente das áreas afetadas e de suas integrações. |

Quando uma entrega atingir mais de uma categoria, combinar as verificações aplicáveis. Todos os checks obrigatórios da CI continuam exigidos, inclusive para alterações exclusivamente documentais.

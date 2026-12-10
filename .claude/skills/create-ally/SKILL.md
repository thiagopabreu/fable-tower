---
name: create-ally
description: Criar ou retomar a produção completa de uma criatura aliada do Fable Tower, desde a concepção funcional e artística até a implementação em Godot/C#, integração, testes e aprovação do Game Director. Usar para novos aliados e continuação de aliados em produção, não para tarefas genéricas do projeto.
---
# Criação de criatura aliada

## Entrada e autoridade
Receber uma ideia, nome, função, referência ou criatura parcialmente produzida. O resultado esperado é um aliado jogável, documentado, validado e aprovado. Trabalhar no repositório autorizado, sem exigir conectores novos.
Consultar AGENTS.md, agents/task-routing.md, instruções dos especialistas e documentação relevante em docs. O agente principal atua como Orchestrator conforme a governança existente. Não alterar políticas, agentes, permissões, modelos, GitHub Project ou ativar operação autônoma. Usar somente agentes nativos autorizados e disponíveis; reportar incompatibilidades de runtime, sem simular agentes ou contornar a política.

## Fluxo
1. Identificar criatura, objetivo, contexto, assets, regras e implementações existentes. Localizar estado anterior e decisões aprovadas. Classificar subtarefas e dependências conforme task-routing. Não reiniciar etapas válidas.
2. Acionar Game Designer para especificação funcional conforme [game-design.md](references/game-design.md). Apresentar ao Game Director e aguardar aprovação explícita G1 antes de produção definitiva dependente.
3. Acionar Artist para executar [art-production.md](references/art-production.md), preservando os quatro gates A1–A4. Consultar Animator apenas quando necessário, pela matriz vigente.
4. Acionar Architect quando houver necessidade de planejamento ou contratos técnicos; Developer para implementação autorizada conforme [implementation.md](references/implementation.md). Permitir trabalho independente em paralelo após G1, com placeholders claramente identificados, sem antecipar decisões pendentes ou editar arquivos concorrentes. Solicitar aprovação T1 somente para decisões técnicas que a governança exige aprovar. Aprovação funcional não concede permissões adicionais de escrita.
5. Integrar assets aprovados, comportamento e eventos no Godot. Validar conforme implementation.md, solicitar Reviewer independente quando exigido. Apresentar evidências e solicitar aprovação final F1. Não declarar integração ou conclusão sem evidência.

## Runtime de agentes
Antes de iniciar, verificar em `.claude/agents/` quais especialistas existem. Se um agente exigido (ex.: Reviewer, auxiliares) não existir, informar o Game Director e pedir autorização para a alternativa (ex.: agente de uso geral instruído a seguir `agents/<agente>.md`) em vez de prosseguir silenciosamente ou simular o papel.

## Registro
- Ficha funcional: `docs/game-design/creature-concepts/<id>.md` (modelo: `recruta-da-torre.md`).
- Decisões: `docs/game-design/design-decisions.md`.
- Arte: `docs/art/ASSET_CATALOG.md`, `docs/art/characters/<id>-*.md` e `docs/art/ART_DECISIONS.md`.

## Continuidade e gates
Manter registro conciso nos locais acima, ou em outro já adotado e autorizado: identificador da criatura, escopo, referências, versões, gates com decisão explícita e versão aprovada, entregas, dependências, testes, bloqueios e próxima ação. Se escrita não autorizada, manter registro na resposta. Não criar backlog paralelo.
Ao receber nova mensagem, distinguir aprovação, rejeição, correção ou nova solicitação. Aprovação vale apenas para a entrega e versão identificadas. Correções invalidam somente decisões e resultados efetivamente afetados; preservar os demais. Quando G1, A3 ou A4 mudarem depois de a implementação ou a integração já existir, comparar a nova versão com o código, os dados e os testes, listar as divergências e reabrir somente as etapas afetadas antes de solicitar F1. Não interpretar silêncio como aprovação. Executar até o próximo gate ou impedimento real, sem pedir confirmações redundantes. Trabalho independente autorizado pode continuar durante espera; não atravessar gate pendente. Limitar correção/revisão automática a duas rodadas conforme política.

## Comunicação
Em cada gate, apresentar entrega, evidência, decisões relevantes, pendências e pergunta objetiva de aprovação. Ao concluir, informar arquivos, agentes acionados, testes reais, revisão, limitações e status. Não realizar commits, pushes ou merges sem autorização. Não inventar requisitos, arquivos, testes ou resultados.

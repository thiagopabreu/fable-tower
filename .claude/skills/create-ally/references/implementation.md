# Desenvolvimento e integração

## Planejamento
Inspecionar implementações equivalentes e padrões Godot/C# do projeto. Reutilizar recursos, cenas, componentes, sistemas e contratos existentes. Identificar arquivos, dependências, riscos, testes e sequência incremental. Acionar Architect quando houver decisões arquiteturais ou contratos novos; não introduzir abstrações ou dependências desnecessárias. Respeitar aprovação exigida para mudanças de contratos compartilhados e arquitetura. Não alterar sistemas fora do escopo.

## Pontos de integração atuais
Conferir no código antes de usar, porque podem ter mudado:
- **Dados da criatura:** entrada em `balance/AlliedCreatures.tres`, com `CreatureDefinition` e `TimedAttackDefinition`. Incluir atributos, Ataque, Poder, mana e o escalonamento da habilidade.
- **Visuais:** recurso `balance/<Nome>Visuals.tres` (`CreatureVisuals`), no padrão de `RecrutaVisuals.tres` e `FireMageVisuals.tres`. Os eventos vêm do `animation.json` e são validados por `scenes/CreatureAnimationPlayback.cs`.
- **Disponibilidade no jogo:** `StartingAllyIds` e `StartingDeck` em `balance/GameRules.tres`, além da descoberta em `expedition/ExpeditionRun.cs`.
- **Regras de combate e sinergias:** `combat/CombatSimulation.cs` e `combat/CombatSynergies.cs`.
- **UI:** `scenes/CreatureSheet.cs` e `scenes/ExpeditionHud.cs`.
- **Testes:** cenários em `tests/`, executados pelo CI (`.github/workflows/test.yml`) por meio de `PrototypeBaseline.tscn` e das cenas de cenário. Mapear cada critério de aceitação do G1 a um teste ou a uma justificativa.

## Contrato entre disciplinas
Para cada ação, manter uma referência comum à versão aprovada da ficha funcional e do plano artístico: ID da ação, estado, duração funcional, evento semântico (início, execução, impacto, fim, cancelamento conforme aplicável), origem do evento, timing visual, animação, VFX, pivot/âncora e critério de teste. Definir fonte de autoridade conforme arquitetura existente. Evitar dano duplicado, eventos órfãos e dependência acidental da taxa de frames. Não impor eventos ou APIs inexistentes. Game Designer decide regras; Artist/Animator decidem apresentação; Architect decide contratos técnicos dentro de sua autoridade; Developer implementa. Encaminhar conflitos ao Orchestrator e ao Game Director quando afetarem decisões aprovadas.

## Implementação
Developer implementa somente regras aprovadas e escopo autorizado. Criar dados, recursos, comportamento, habilidades e registro da criatura conforme padrões reais. Usar placeholders apenas quando autorizados, identificados e isolados; não tratá-los como arte final. Validar incrementalmente. Integrar pacote artístico A4 aprovado: importação, escala, filtros, animações, direções, pivots, VFX e eventos conforme contratos existentes. Verificar disponibilidade da criatura no fluxo real do jogo, sem inventar menus ou mecanismos de obtenção.

## Validação e F1
- Compilar C# e executar testes existentes e novos quando aplicáveis; registrar comandos e resultados.
- Verificar em Godot a criatura no contexto real ou cenário de teste autorizado: criação, seleção/obtenção quando aplicável, ações, alvos, efeitos, timing, estados, cancelamento, animações e VFX, morte/remoção quando pertinente, ausência de erros e regressões relevantes.
- Conferir atributos e comportamento com G1, identidade e assets com A4, eventos com contrato aprovado. Avaliar balanceamento e legibilidade; distinguir evidência de hipótese.
- Revisar diff, preservar alterações anteriores, confirmar ausência de mudanças fora do escopo. Acionar Reviewer independente quando exigido pela governança; não simular revisão. Respeitar limite de duas rodadas automáticas de correção/revisão.
- Se não houver acesso ao runtime, ferramenta, teste ou agente necessário, registrar exatamente o que não foi verificado e manter entrega parcial/bloqueada. Não marcar INTEGRATED sem verificação real.
- Apresentar ao Game Director resultado, previews/evidências disponíveis, testes, parecer, limitações e solicitar F1. Encerrar somente após critérios satisfeitos e aprovação explícita; não realizar merge ou push sem autorização.

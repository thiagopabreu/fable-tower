# Convenções de código

ARCH-001 · Convenções encontradas no protótipo e propostas para futuras mudanças. As restrições aprovadas estão no [AGENTS.md](../../AGENTS.md) e no [perfil do Architect](../../agents/architect.md).

## Convenções observadas

| Aspecto | Base existente |
| --- | --- |
| Projeto e formatação | Um projeto C# com `ImplicitUsings` e `RootNamespace` definido. Os arquivos analisados declaram classes e enums no namespace global. A `.editorconfig` fixa UTF-8. Há tabs em `expedition/` e `combat/`, e espaços em grande parte de `scenes/`. [Projeto](../../Fable%20Tower.csproj#L1-L8) · [.editorconfig](../../.editorconfig) · [ExpeditionController](../../expedition/ExpeditionController.cs#L1-L25) · [Arena](../../scenes/Arena.cs#L1-L22) |
| Nomes | Tipos, métodos, propriedades e signals em PascalCase. Campos privados em camelCase. Métodos do ciclo de vida seguem a assinatura Godot, como `_Ready`, `_Process` e `_Draw`. [ExpeditionHud](../../scenes/ExpeditionHud.cs#L1-L43) · [BoardInteraction](../../scenes/BoardInteraction.cs#L1-L48) |
| Tipos Godot | Scripts que estendem Nodes, Resources e `RefCounted` são `partial`. Resources editáveis usam `[GlobalClass]` e `[Export]`. Tipos de suporte do domínio usam C# comum quando cabível. [GameRules](../../balance/GameRules.cs#L1-L35) · [CreatureState](../../combat/CreatureState.cs#L1-L23) · [BoardLayout](../../combat/BoardLayout.cs#L1-L19) |
| Cena e configuração | `[Export]` conecta referências maiores no inspetor. Busca relativa com `GetNode<T>` resolve filhos internos em `_Ready`. Conexões persistentes estão em cenas e cartas dinâmicas são conectadas em `BindCard`. [main.tscn](../../main.tscn#L23-L28) · [ExpeditionHud](../../scenes/ExpeditionHud.cs#L24-L50) |
| Idiomas | Identificadores e mensagens do jogo em inglês. Há comentários XML em português. Preservar o texto existente quando a mudança estiver fora do escopo de conteúdo. [ExpeditionRun](../../expedition/ExpeditionRun.cs#L163-L208) · [PhasePanel](../../scenes/PhasePanel.cs#L30-L57) |

## Diretrizes propostas · PROPOSED

- **Escopo local.** Acompanhar o estilo do arquivo tocado, preservar a organização por responsabilidade e adotar novas abstrações quando resolverem um caso concreto. Mudanças de namespace, contratos, formatação em massa ou ferramentas de análise precisam de justificativa própria.
- **Composição.** Manter dependências de cena visíveis por exportação tipada ou caminho relativo de um filho local. Em ajustes de `.tscn`, revisar nomes, tipos, NodePaths e signals que a cena principal e os testes usam. Validar os dois pontos de entrada em headless. [Contratos de composição](system-contracts.md#composição-e-ciclo-de-vida)
- **Comunicação.** Para intenção de interface, usar os signals da composição. Para consultas ou comandos locais com destinatário conhecido, manter chamadas diretas. Documentar quem emite, recebe e controla a duração da inscrição quando o sinal cruzar o tempo de vida de uma cena. [Padrões observados](design-patterns.md#padrões-observados)
- **Estado e configurações.** Tratar Resources de balanceamento como configuração de uso compartilhado durante uma tentativa. Manter mutação de unidades e coleções nas operações que controlam a regra. Quando um Resource visual precisar de mutação individual, seguir o exemplo do material local à carta ou da duplicação de estilo. [ExpeditionRun](../../expedition/ExpeditionRun.cs#L35-L72) · [SummonCard](../../scenes/SummonCard.cs#L17-L29) · [SummonCard.tscn](../../scenes/SummonCard.tscn#L101-L104)
- **Regras.** Usar as validações e consultas existentes onde forem adequadas. Preservar a ordem de processamento, a sequência de RNG, o passo fixo e o significado de célula, formação e posição no combate em mudanças de estrutura. Qualquer alteração de regra requer alinhamento com Game Design. [Mecânicas](../game-design/mechanics.md#automatic-combat) · [Contratos de combate](system-contracts.md#simulação-e-estado)
- **Apresentação.** Conferir os [contratos de arte e entrada](system-contracts.md#contratos-de-arte-e-entrada) (atlas, projeção, input) e a sincronização de efeitos antes de mover um desenho de lugar ou representar o mesmo estado em outro Node. Esses contratos são do runtime atual e estão sujeitos a revisão após o piloto 2D ilustrativo ([ADR-ART-2D](decisions/ADR-ART-2D-illustrative-transition.md)). Quando editar textos que explicam regras, comparar seu significado com a operação de domínio e o GDD. [Art Bible](../art/ART_BIBLE.md) · [Padrões visuais](../art/VISUAL_STANDARDS.md) · [Diretrizes de animação](../art/ANIMATION_GUIDELINES.md)
- **Desempenho.** Partir do cenário reproduzível e do custo medido. Se houver caminho executado por quadro, conferir frequência, coleções transitórias e Nodes criados. Comparar com a mesma formação, seed, resolução e hardware. [Hipóteses de desempenho](technical-debt.md#riscos-potenciais)

## Verificação para futuras alterações

A CI executa os comandos abaixo a partir da raiz. A cena de integração sinaliza falha com código de saída 1 e sucesso com `PASS`. Para mudanças em regras, exercitar um cenário determinístico que cubra o comportamento afetado. Para wiring, entrada ou UI, usar os checks de integração existentes e acrescentar verificação direcionada quando houver lacuna. [Workflow](../../.github/workflows/test.yml#L33-L38) · [Runner](../../tests/PrototypeBaseline.cs#L13-L45)

```sh
dotnet build "Fable Tower.csproj"
godot --headless --path . --editor --import
godot --headless --path . res://tests/PrototypeBaseline.tscn
```

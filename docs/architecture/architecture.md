# Arquitetura do Fable Tower

ARCH-001 · Arquitetura da cena principal e da expedição após a integração do baralho, das Runas e dos nós de recompensa.

## Arquitetura atual

O jogo é uma aplicação 2D de uma cena principal. A árvore de cenas compõe apresentação, entrada e Resources. O controlador cria uma expedição em memória e comanda sua progressão. A expedição é uma classe C# que delega o combate a uma simulação com passo fixo. A separação da simulação em relação à árvore de cenas permite exercitá-la em headless. Os modelos ainda usam tipos e objetos da Godot. [project.godot](../../project.godot#L11-L15) · [main.tscn](../../main.tscn#L3-L42) · [ExpeditionRun.cs](../../expedition/ExpeditionRun.cs#L22-L72)

| Diretório ou arquivo | Papel |
| --- | --- |
| `project.godot`, `Fable Tower.csproj`, `main.tscn` | Configuração da aplicação e compilação, cena de entrada e composição de dependências. |
| `expedition/` | Ciclo de vida, estado da tentativa, economia, baralho, encontros, nós de recompensa e fases. |
| `combat/` | Grade lógica, simulação, estado individual das criaturas e rastros de ataques. |
| `balance/` | Schemas de Resources C# e valores autorais de regras, aliados e inimigos. |
| `scenes/` | Arena, entrada de tabuleiro, HUD, cartas, ficha, painéis, efeitos e layout responsivo. |
| `art/` | Atlas raster usados na execução e ilustrações vetoriais inventariadas pelo Artist. |
| `tests/`, `.github/workflows/` | Cena de integração, verificações programáticas e execução em CI Linux. |
| `docs/`, `agents/`, `.codex/` | Documentação do projeto, instruções e perfis de agentes. |

### Toolchain e projeto

- Godot **4.7.2 .NET**. `project.godot` declara as features `4.7`, `C#` e `Forward Plus`, com método de renderização configurado para `gl_compatibility`. O projeto C# referencia `Godot.NET.Sdk/4.7.2`. A CI usa `4.7.2-stable` e o ambiente local executou `4.7.2.stable.mono.official.ed1daf0bf`. [project.godot](../../project.godot#L11-L36) · [Fable Tower.csproj](../../Fable%20Tower.csproj#L1-L7) · [CI](../../.github/workflows/test.yml#L14-L32)
- .NET **10**, alvo `net10.0` e CI em `10.0.x`. Ambiente local com SDK 10.0.401 e runtime 10.0.12. A pesquisa de configuração no repositório encontrou o alvo no projeto e a série de SDK na CI. [Fable Tower.csproj](../../Fable%20Tower.csproj#L1-L7) · [CI](../../.github/workflows/test.yml#L14-L20)
- Zero Autoloads declarados. O reinício ocorre na mesma árvore, com uma nova instância de `ExpeditionRun`. O código analisado mantém o estado da tentativa em memória. [project.godot](../../project.godot) · [ExpeditionController.Restart](../../expedition/ExpeditionController.cs#L145-L157)

### Diagrama da arquitetura atual

As setas indicam instâncias, chamadas, leitura de estado ou sinais, conforme o rótulo. A seta de retorno do input é uma referência concreta de cena.

```mermaid
flowchart TD
    M["main.tscn"] -->|controlador raiz| C["ExpeditionController"]
    M -->|instancia| A["Arena"]
    M -->|instancia| H["ExpeditionHud"]
    M -->|Resources exportados| R["GameRules e rosters"]
    C -->|cria e comanda| E["ExpeditionRun"]
    E -->|consulta configuração| R
    E -->|delega passos fixos| S["CombatSimulation"]
    E -->|possui| B["BoardLayout"]
    E -->|possui| D["DeckState, Inventory e RewardNode"]
    E -->|possui| U["CreatureState e AttackTrace"]
    S -->|consulta grade| B
    S -->|atualiza| U
    C -->|fase e animação| A
    C -->|apresentação e atualização| H
    A -->|lê run| E
    H -->|lê run| E
    H -->|retratos| A
    A -->|referência exportada| I["BoardInteraction"]
    I -->|projeção, seleção e arraste| A
    I -->|signals de input| C
    H -->|signals da HUD| C
    H -->|compõe| V["SummonCard, CreatureSheet, PhasePanel e MerchantPanel"]
    V -->|PhasePanel: recompensa e reinício| C
    A -->|solicita redesenho| Y["Skyline"]
    A -->|valida, desloca e atualiza tiles| T["TileMapLayer"]
```

### Mapa dos sistemas

| Sistema | Classes ou Nodes e responsabilidades | Dependências de entrada |
| --- | --- | --- |
| Fases e ciclo de vida | `ExpeditionController` cria a tentativa, recebe intenções, decide resultado e coordena subida. `ExpeditionPhase` inclui preparação, combate, recompensa, subida, vitória, derrota e impasse. | Arena, HUD e três Resources configurados em `main.tscn`. [Controlador](../../expedition/ExpeditionController.cs#L3-L43) · [Fases](../../expedition/ExpeditionPhase.cs#L1-L4) |
| Economia, convocação e progressão | `ExpeditionRun` coordena `DeckState`, `Inventory`, abertura, encontros e nós de recompensa. `RunRandom` deriva os sorteios de cada subsistema da seed. | Resources, célula de abertura e seed. [Run](../../expedition/ExpeditionRun.cs) · [ADR-RNG](decisions/ADR-RNG-derived-streams-and-run-seed.md) |
| Grade e formação | `BoardLayout` valida dimensões e spawns e ordena vagas aliadas. `ExpeditionRun.TryPlaceAlly` aplica colocação e troca. `BoardInteraction` captura o gesto. | Grade do Resource, projeção da Arena, coordenadas do mouse. [BoardLayout](../../combat/BoardLayout.cs#L13-L40) · [Colocação](../../expedition/ExpeditionRun.cs#L173-L185) · [Entrada](../../scenes/BoardInteraction.cs#L29-L69) |
| Combate e sinergias | `CombatSimulation` calcula movimento, ocupação, alvos, alcance, proteção frontal, sinergia, recarga, dano e golpe de sino. `CreatureState` guarda stats e movimento por unidade. `AttackTrace` guarda posição e duração do efeito. | Grade, regras, listas mutáveis da run e tempo em segundos. [CombatSimulation](../../combat/CombatSimulation.cs) · [CreatureState](../../combat/CreatureState.cs) · [AttackTrace](../../combat/AttackTrace.cs) |
| Balanceamento | `GameRules` reúne economia, Runas, itens, combate e tabuleiro. `CreatureDefinition` define estatísticas, tags, metadados visuais e habilidade. `CreatureRoster` armazena espécies. `EnemyRoster` acrescenta escalas e ID do chefe. | Resources do Inspetor e subrecursos por espécie. [GameRules](../../balance/GameRules.cs) · [CreatureDefinition](../../balance/CreatureDefinition.cs) · [CreatureRoster](../../balance/CreatureRoster.cs) · [EnemyRoster](../../balance/EnemyRoster.cs) |
| Arena e cenário | `Arena` projeta a grade, valida o piso e o atlas, recorta retratos e desenha peças, barras e rastros. `Skyline` desenha o cenário e o elevador. | `TileMapLayer`, `TileSet`, `Marker2D`, atlas e estado da tentativa. [Arena.tscn](../../scenes/Arena.tscn#L26-L62) · [Arena](../../scenes/Arena.cs#L24-L87) · [Skyline](../../scenes/Skyline.cs#L5-L35) |
| HUD e feedback | `ExpeditionHud` exibe mão, mana, moedas, consumíveis, seed e sinergias. `SummonCard` mostra criatura ou Runa. `CreatureSheet` expõe stats. `PhasePanel` exibe nós, subida e resultado. `MerchantPanel` exibe estoque e compras. `SynergyBadge`, `CardEtching` e `ManaCrystal` desenham ícones e ornamentos. `ResponsiveLayout` centraliza e escala a composição. | Estado da run, retratos de `Arena`, filhos tipados de `Control`, `PackedScene`, shader e Tween. [HUD](../../scenes/ExpeditionHud.cs) · [Carta](../../scenes/SummonCard.cs) · [Ficha](../../scenes/CreatureSheet.cs) · [Painel](../../scenes/PhasePanel.cs) · [Emblema](../../scenes/SynergyBadge.cs) · [Gravura](../../scenes/CardEtching.cs) · [Cristal](../../scenes/ManaCrystal.cs) · [Layout](../../scenes/ResponsiveLayout.cs) |

### Organização de cenas, Nodes e Resources

`Tower` é o `Control` raiz. Seu filho `Composition` usa `ResponsiveLayout` e contém `Arena` e `HUD` como cenas irmãs. A arena contém piso, céu, marcador de abertura com preview de editor e captura de entrada. As criaturas do combate são `RefCounted` desenhados pela Arena. A HUD instancia cartas até o tamanho da mão configurado em `GameRules`. `CreatureSheet` e `PhasePanel` são subcenas, e o painel de fase inclui `MerchantPanel`. [Cena](../../main.tscn) · [HUD](../../scenes/ExpeditionHud.tscn) · [Painel](../../scenes/PhasePanel.tscn)

As regras e catálogos vivem em `GameRules.tres`, `AlliedCreatures.tres` e `EnemyCreatures.tres` e são atribuídos ao controlador na cena. Os recortes `AtlasTexture` são compartilhados por coluna entre carta e ficha. O material de brilho da carta é local à instância da cena e a moldura mutável é duplicada em `_Ready`. [main.tscn](../../main.tscn#L8-L28) · [Arena.Portrait](../../scenes/Arena.cs#L39-L50) · [SummonCard.tscn](../../scenes/SummonCard.tscn#L101-L104) · [SummonCard._Ready](../../scenes/SummonCard.cs#L17-L29)

## Diagnóstico arquitetural

- A composição está explícita em `main.tscn`. Os signals transportam intenções para o controlador, enquanto a UI recebe atualizações diretas e lê o estado. A simulação e as regras de formação têm entradas pequenas e podem ser exercitadas em isolamento da HUD dentro do ambiente Godot. [main.tscn](../../main.tscn#L50-L58) · [ExpeditionController.Refresh](../../expedition/ExpeditionController.cs#L38-L43) · [PrototypeBaseline](../../tests/PrototypeBaseline.cs#L167-L244)
- `ExpeditionRun` reúne criação de unidades, validação mecânica e visual do catálogo, economia, encontros, tempo de combate e texto de interface. É a classe com maior variedade de responsabilidades. `ExpeditionController` combina política de transição e curvas visuais, `Arena` combina projeção, validação e desenho, e `CombatSimulation` combina regras de combate e temporização de efeitos. O custo de mudar cada fronteira aparece no [registro de débitos](technical-debt.md). [ExpeditionRun](../../expedition/ExpeditionRun.cs) · [UpdateAscent](../../expedition/ExpeditionController.cs#L128-L143) · [Arena](../../scenes/Arena.cs) · [CombatSimulation.Strike](../../combat/CombatSimulation.cs#L184-L189)
- Existe uma dependência circular concreta `Arena ↔ BoardInteraction`. `Arena` guarda `Interaction`, e esta acessa `Run`, `Phase`, projeção e campos de arraste da Arena. O cenário também consulta o pai `Arena` e depende do redraw solicitado pela Arena. No núcleo, as dependências entre diretórios seguem `expedition → combat → balance`, com `expedition → balance` também. O retorno `UI → controlador` é fluxo de signals da cena, e os scripts de UI consultam a run, portanto há acoplamento bidirecional entre pastas `expedition` e `scenes` sem evidência de dependência de compilação entre assemblies distintos. [Arena.tscn](../../scenes/Arena.tscn#L31-L62) · [BoardInteraction](../../scenes/BoardInteraction.cs#L5-L24) · [Skyline](../../scenes/Skyline.cs#L6-L12) · [main.tscn](../../main.tscn#L50-L58)
- A fase tem um dono no controlador. A Arena mantém uma cópia para desenho e filtros de entrada. A run controla as listas e expõe coleções de leitura com referências vivas a unidades. O conteúdo acompanha as alterações da run. Os setters internos dos objetos e os setters públicos dos Resources permitem mutação dentro do assembly. [ExpeditionController](../../expedition/ExpeditionController.cs#L12-L20) · [Refresh](../../expedition/ExpeditionController.cs#L38-L43) · [ExpeditionRun](../../expedition/ExpeditionRun.cs#L5-L20) · [CreatureState](../../combat/CreatureState.cs#L3-L22)

### Testabilidade e validação

`dotnet build` compila o projeto. `scripts/Test.ps1` importa o projeto e executa os cenários padrão. A cena `ShotVfxScenario` exercita a mira, soltura, impacto e efeitos de disparos. [Script](../../scripts/Test.ps1) · [CI](../../.github/workflows/test.yml) · [Cenário de disparos](../../tests/ShotVfxScenario.cs)

A suíte carrega `main.tscn`, emite signals reais, avança o controlador manualmente em cenários e envia eventos de mouse. Também instancia runs diretamente com seed e usa fixtures para grade, combate, catálogo e chefe. Isso exercita a composição e permite caracterizar regras sem renderização gráfica. A cena de teste usa Resources, vetores e `RefCounted` da Godot e vive no mesmo projeto. Alterações de nomes de Nodes e mudanças de regra podem falhar no mesmo cenário. Os testes existentes cobrem igualdade de replay para os cenários exercitados, sem estabelecer compatibilidade entre versões da engine. [PrototypeBaseline._Ready](../../tests/PrototypeBaseline.cs#L13-L45) · [Casos de combate e catálogo](../../tests/PrototypeBaseline.cs#L167-L312) · [Mouse](../../tests/PrototypeBaseline.cs#L314-L344)

### Leitura de Game Design e Arte

- O GDD e o histórico de decisões descrevem a transição das ofertas para baralho e descarte, as Runas, os nós de recompensa e a economia de moedas. O [contrato entre sistemas](system-contracts.md) descreve como essas regras aparecem no runtime. [GDD](../game-design/game-design-document.md) · [Decisões](../game-design/design-decisions.md)
- A direção artística vigente é a [Art Bible](../art/ART_BIBLE.md): 2D estilizado e ilustrativo, com resolução, frames, direções, rig e shaders a definir no piloto do Arqueiro. Pixel art e atlas de 64 × 64 são legado preservado do runtime atual, cujos valores (projeção 144 × 68, viewport 1920 × 1080, `Nearest`) estão em [Contratos de arte e entrada](system-contracts.md#contratos-de-arte-e-entrada) e em [Padrões visuais](../art/VISUAL_STANDARDS.md). A validação visual relatada cobre piso 1 em 1280 × 720. O sinal específico do sino, movimento reduzido, dimensões mínimas e política de integração de novos assets seguem em avaliação. [Transição para 2D ilustrativo](decisions/ADR-ART-2D-illustrative-transition.md) · [Catálogo](../art/ASSET_CATALOG.md) · [Animação](../art/ANIMATION_GUIDELINES.md)
- A pasta `docs/architecture/decisions/` registra [ADR-I2.1](decisions/ADR-I2.1-task-reservation.md), [ADR-FX](decisions/ADR-FX-layer-composition.md) e [ADR-ART-2D](decisions/ADR-ART-2D-illustrative-transition.md). O [ADR-RNG](decisions/ADR-RNG-derived-streams-and-run-seed.md) cobre a reprodutibilidade e o [ADR-DECK](decisions/ADR-DECK-fixed-hand-ethereal-runes-and-decision-pause.md) cobre a mão, a exaustão de Runas e a pausa de mira. As práticas observadas estão em [Padrões de arquitetura](design-patterns.md) e as sugestões em [Convenções de código](coding-standards.md).

## Proposta de evolução incremental · PROPOSED

| Prioridade | Oportunidade | Forma de verificar o benefício |
| --- | --- | --- |
| P1 | Delimitar quais valores de balanceamento são suportados e quais condições encerram o combate sem progresso. Firmar com o Game Director o comportamento em empate ou impasse antes de recomendá-lo como regra. | Exercitar entradas inválidas e um caso sem progresso, preservar os resultados das expedições padrão nas mesmas seeds e ações. |
| P2 | Desacoplar texto de interface dos resultados de compra e avanço quando UX ou localização exigir. Delimitar, na mesma escala local, a fronteira entre resultado de combate, desenho e feedback do golpe. | Regras testadas sem depender de texto exibido, e apresentação com o mesmo momento de impacto, duração de subida e estados de fase. |
| P2 | Usar uma política compartilhada de geometria entre renderização e captura se a reprodução visual confirmar imprecisão. A decisão de clicar em toda a silhueta ou só numa área intencional segue com Arte e Design. | Cursor, realce, seleção e troca coerentes em sobreposição e na escala aprovada. |
| P3 | Medir CPU de desenho, CPU de simulação e alocações antes de mexer na atualização por quadro. Se os números justificarem, reduzir o custo no ponto medido. | Comparar amostras de preparação, combate cheio, sino e subida no hardware-alvo. |

As oportunidades podem ser avaliadas por fronteira. A alternativa de preservar a estrutura atual e só caracterizar comportamentos mantém o escopo pequeno durante o protótipo. A separação de lógica e feedback ganha valor quando houver consumidores adicionais ou novas exigências de teste. O Game Director aprovou o diagnóstico e autorizou o planejamento de migração a partir do TD-01. A execução e as alterações de contratos seguem sujeitas a aprovação. [Plano de migração incremental](implementation-plans.md)

## Decisões pendentes do Game Director

1. Quais faixas de parâmetros, tamanhos de grade e combinações de Resources fazem parte do suporte esperado? Um autor deve poder configurar uma unidade sem dano ou impedir o movimento?
2. Se ambos os lados permanecerem vivos sem progresso, qual comportamento preserva a experiência desejada? Há duração-alvo de batalha ou critério de desempate?
3. No piso final, a posição do Bell Guardian deve ser uma célula autoral, ou a regra atual de primeiro slot sorteado é a desejada?
4. Replay determinístico é ferramenta de diagnóstico da versão corrente ou compromisso de produto, incluindo replays depois de atualizações?
5. Descobertas, perdas, resultados e seeds precisam persistir entre tentativas? Quais metas de duração e taxas de sucesso orientam tuning e validação?
6. Quais plataformas, entradas, resoluções mínimas, requisitos de acessibilidade e hardware de referência devem guiar interação e desempenho?
7. Quais feedbacks do sino, clarão e elevação devem permanecer sincronizados à simulação? Quais têm prioridade de leitura e exigem variantes de movimento reduzido?
8. Quais assets, procedência e licença estão aprovados para continuidade de produção? Há previsão de novas poses, fontes empacotadas, localização ou novos tipos de ícone com impacto sobre os contratos atuais?

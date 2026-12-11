# Contratos entre sistemas

ARCH-001 · Contratos do protótipo após a integração do baralho, das Runas e dos nós de recompensa.

## Composição e entrada

| Relação | Contrato |
| --- | --- |
| Cena → controlador | `main.tscn` injeta Arena, HUD, regras e catálogos. Os filhos preparam a apresentação antes de a raiz criar a expedição. O marcador de editor define a célula de abertura. [Cena](../../main.tscn) · [Controlador](../../expedition/ExpeditionController.cs) |
| Resources → run | `RunValidator` valida catálogos, Runas, itens, abertura, descoberta, pesos de nós e estoque. A grade valida os spawns, e a Arena verifica os assets e a cobertura de tiles. [Validação](../../expedition/RunValidator.cs) · [Grade](../../combat/BoardLayout.cs) · [Arena](../../scenes/Arena.cs) |
| Cartas e HUD → controlador | Cada carta tem índice direto na mão. A HUD emite intenções de jogar, inspecionar, iniciar combate, selecionar consumível e reiniciar com seed. O controlador interpreta a fase e decide a ação. [Carta](../../scenes/SummonCard.cs) · [HUD](../../scenes/ExpeditionHud.cs) |
| Tabuleiro → controlador | A interação converte o ponteiro em posição da Arena. A escolha do alvo confirma a mira, e Escape cancela. O arraste na preparação solicita colocação ou troca pela run. [Entrada](../../scenes/BoardInteraction.cs) |
| Painéis → controlador | Abrir nó, coletar, comprar por índice de slot, sair do mercador, subir e reiniciar são ações distintas. Os painéis leem estado e mensagens; a run aplica as regras. [Painel de fase](../../scenes/PhasePanel.cs) · [Mercador](../../scenes/MerchantPanel.cs) · [Sinais](../../main.tscn) |

## Run, baralho e recompensas

- `ExpeditionRun` possui seed, mana, inventário, nó, andar, exércitos e acumulador de combate. Uma criatura inicial vem de um pool ordenado de três espécies, fora das cartas iniciais. `PlayCreature` cria a unidade na primeira vaga disponível e descarta a carta. `Settle` remove as baixas do tabuleiro sem alterar o baralho. [Run](../../expedition/ExpeditionRun.cs) · [Regras](../../balance/GameRules.tres)
- `DeckState` repõe a mão após ações na preparação e ao fim do combate. A reposição pode reembaralhar o descarte, e a mão pode ter menos de sete cartas quando as pilhas acabam. Uma Runa usada vai para a pilha de exaustas. [Baralho](../../expedition/DeckState.cs) · [Cenário](../../tests/RunDeckScenario.cs)
- `CastRune` valida fase, carta, mana e alvo. Cancelar ou clicar em alvo inválido não gasta recursos. Confirmar uma Runa sem alvos custa mana e carta, exceto quando o teto de escudo bloqueia a ação. O controlador pausa os passos de simulação durante a mira em combate. [Run](../../expedition/ExpeditionRun.cs) · [Controlador](../../expedition/ExpeditionController.cs)
- Uma vitória concede loot e, antes do andar final, cria um nó fechado. O jogador abre o nó por clique. O baú acrescenta uma espécie ainda inédita na run ao descarte, ou concede mana se o pool acabou, além de moedas. Baú e mana bônus resolvem na coleta. O mercador resolve na saída. `Advance` exige nó resolvido e concede a renda base da subida. [Nó](../../expedition/RewardNode.cs) · [Run](../../expedition/ExpeditionRun.cs) · [Cenário](../../tests/RewardScenario.cs)
- O mercador reabastece três itens fixos por visita e cobra moedas. A Ferradura pode ser comprada uma vez por run. Ataduras e Elixir exigem aliado vivo ferido fora de combate e respeitam o máximo de vida base. [Inventário](../../expedition/Inventory.cs) · [Itens](../../balance/items)
- A HUD exibe a seed efetiva e permite reiniciar com inteiro não negativo ou com campo vazio para sorteio. A seed fixada persiste nos reinícios e a criação escreve a seed efetiva no log. Reproduzir exige a mesma versão, configuração e ações, inclusive os ticks de intervenção. [Controlador](../../expedition/ExpeditionController.cs) · [ADR-RNG](decisions/ADR-RNG-derived-streams-and-run-seed.md)

## Combate e apresentação

- O combate avança em passos de 1/60 s. Projéteis e miras pendentes resolvem na mesma ordem de criação antes das ações das unidades. Movimento reserva origem e destino. `Home` indica a linha frontal, inclusive para a Ferradura. Ela aumenta a vida máxima sem curar e perde o bônus ao fim do combate. [Simulação](../../combat/CombatSimulation.cs) · [Artefatos](../../combat/CombatArtifacts.cs)
- Dano direto de Runa passa pelo escudo. Ataques sujeitos à proteção frontal sofrem mitigação antes do escudo. Efeitos acumulam e expiram por instância. O piso da lentidão é 0,5. O escudo aceita até duas instâncias e 30 pontos de absorção total. [Efeitos](../../combat/CombatEffects.cs)
- O Caçador fixa alvo e dano no início da mira (`AimStarted`). Lentidão atrasa a mira, inclusive se o atacante morre após iniciá-la. O alvo válido recebe `Released` e `Impacted` no mesmo passo ao fim da mira. Perda de alvo ou fim do combate gera `Dissipated`. O rastro da flecha é visual. Projéteis de habilidade em voo seguem à velocidade original. [Simulação](../../combat/CombatSimulation.cs) · [VFX](../../scenes/vfx/ShotVfx.cs)

## Contratos de arte e entrada

> **Estado dos contratos desta seção.** Descrevem o **runtime atual** (legado pixel art): célula de atlas 64 × 64, projeção 144 × 68 com passos 72/34, geometria de clique 46 × 75 e filtro `Nearest` na Arena. Continuam obrigatórios para todo asset já integrado. A direção do Game Director é 2D estilizado e ilustrativo ([Art Bible](../art/ART_BIBLE.md)); os parâmetros técnicos serão definidos no piloto do Arqueiro, e estes contratos ficam **sujeitos a revisão após o piloto**. Nenhum deles foi alterado. Ver [ADR-ART-2D](decisions/ADR-ART-2D-illustrative-transition.md) (PROPOSED).

- **Atlas de criatura.** `AtlasColumn` serve de identidade visual. Cada coluna usa uma célula de 64 × 64 por frame. A linha 0 serve a retrato e repouso, e a linha 1 ao ataque. `SpriteSize` é tamanho de desenho, com a geometria de clique de 46 × 75 unidades locais definida na interação. [Definição](../../balance/CreatureDefinition.cs#L5-L20) · [Arena](../../scenes/Arena.cs#L39-L50) · [Pose](../../scenes/Arena.cs#L92-L104) · [HitTest](../../scenes/BoardInteraction.cs#L12-L25)
- **Piso e coordenadas.** `Arena.Screen` projeta célula para posição local com passos de 72 e 34 e offset visual do elevador. `CellAt` aproxima a célula a partir do ponto local na preparação. O input converte a posição do mouse pelo inverso da transformação do Canvas. O TileSet define 144 × 68 de dimensão lógica e variantes de piso no atlas raster. [Projeção](../../scenes/Arena.cs#L53-L77) · [Entrada](../../scenes/BoardInteraction.cs#L29-L64) · [TileSet](../../scenes/Arena.tscn#L11-L42)
- **Feedback.** A Arena observa `HitVersion` para o clarão e a reação de acerto, `AbsorbedVersion` para o contorno de absorção e o estado dos efeitos para sinalizar os tetos nas barras. [Arena](../../scenes/Arena.cs) · [Combate](../../combat/CombatSimulation.cs)

Limites da configuração, duração e resultado em impasse, resolução e plataformas-alvo, política de replay e requisitos de feedback seguem para decisão do Game Director. [Perguntas de arquitetura](architecture.md#decisões-pendentes-do-game-director)

# Diretrizes de animação

> **Diretrizes permanentes:** ver o [cap. 10 da Art Bible](ART_BIBLE.md#10-animações) (estilo, categorias, validação) e o cap. 9 (Identity Lock a partir do Master aprovado). Parâmetros técnicos (resolução, frames, direções, rig) seguem o contrato técnico vigente em [VISUAL_STANDARDS.md](VISUAL_STANDARDS.md) e serão redefinidos no piloto do Arqueiro da Torre (AD-002). Este arquivo mantém as regras de timing ↔ gameplay, o baseline observado no legado e a [biblioteca de movimentos](animation/library.md).

## Regras de produção complementares

- Derivar toda animação do Master aprovado e da ficha de identidade individual; não usar animações derivadas como única referência de identidade.
- Priorizar edição e transformação de assets aprovados; poses-chave antes dos intermediários quando necessário; reutilizar movimentos compatíveis.
- Preservar dimensões do quadro e âncoras individuais conforme o contrato técnico vigente.
- Corrigir inconsistências localmente sempre que possível e gerar prévias animadas para avaliação.

## Timing e sincronização com gameplay

- A quantidade de frames, FPS e duração são definidos conforme as necessidades de cada movimento.
- O timing visual não modifica unilateralmente as regras de gameplay. Duração funcional, dano e intervalo de ataque pertencem ao Game Design.
- Eventos de impacto, dano e demais efeitos respeitam os contratos funcionais aprovados ([system-contracts.md](../architecture/system-contracts.md)).
- Validar consistência com o Master, continuidade entre animações, perspectiva, fluidez, transferência de peso, timing, legibilidade em escala real e sobre o tabuleiro, e integridade técnica das folhas.

## Implementação atual (baseline do legado)

> **Estado verificado no código em 2026-12-11.** Tudo o que esta seção descreve é a técnica legada (pixel art 64 × 64). A técnica futura é 2D ilustrativo (AD-002) e não está especificada aqui. Itens marcados **[V]** foram verificados em código ou JSON. Itens marcados **[I]** são inferência. Nada foi executado: o que depende de execução está listado em "Pendências de verificação".

### Dois caminhos de apresentação coexistem [V]

A decisão ocorre por espécie em `Arena` (`ValidateAssets`, `DrawPiece`): se `CreatureDefinition.Visuals != null`, a criatura usa clipes. Caso contrário, usa o atlas legado.

| Caminho | Espécies | Origem dos quadros |
| --- | --- | --- |
| Clipes (`SpriteFrames`) | `tower_recruit`, `fire_mage`, `tower_archer` (`balance/creatures/*.tres`) | `balance/RecrutaVisuals.tres`, `FireMageVisuals.tres`, `TowerArcherVisuals.tres` |
| Atlas legado (fallback) | `bell_guardian`, `crimson_eye`, `executioner`, `wraith` (sem `Visuals`) | [Atlas](../../art/prototype/creature-atlas.png): 64 × 64, alfa binário, linha 0 repouso, linha 1 ataque |

A arte vem de `art/characters/<espécie>/<clipe>/` (`sheet.png`, `frames/NN.png`, `animation.json`). Não existem `AnimationPlayer` nem `AnimatedSprite2D` em uso [V]. O `Arena` desenha com `DrawTextureRect` o quadro escolhido por `CreatureAnimationPlayback.TextureFor`. O `Arena` cria um `CreatureAnimationPlayback` por unidade e chama `Observe` a cada passagem. [Arena](../../scenes/Arena.cs) · [Playback](../../scenes/CreatureAnimationPlayback.cs) · [CreatureVisuals](../../balance/CreatureVisuals.cs)

### Contrato de dados [V]

- **`CreatureVisuals` (Resource):** `Portrait` (AtlasTexture), `Frames` (SpriteFrames), `Pivot` (Vector2, em pixels da célula 64 × 64), `Placeholder`, `DrawsArrow`.
- **Pivôs (`*Visuals.tres`):** recruta (32, 62), mago de fogo (32, 60), arqueiro (35, 56). O desenho usa `topLeft = posição − Pivot × (SpriteSize / 64)`, arredondado para a grade de pixels. Há elevação de 7 unidades no arraste.
- **Nomes dos clipes no `SpriteFrames`:** `idle`, `run`, `basic_attack`, `special_attack`, `hit`, `death`. Habilidades podem apontar para outro clipe via `AbilityDefinition.AnimationClip`. O arqueiro usa `precise_attack`.
- **Validação (`CreatureAnimationPlayback.Validate`, no carregamento da arena):**
  - Pivô finito e dentro da célula de 64.
  - Clipes obrigatórios existentes, com loop `Linear` apenas para `idle` e `run` e `None` nos demais.
  - Velocidade e duração por quadro maiores que zero.
  - Cada quadro tem textura.
  - `BasicContact` e `Ability.Contact` coincidem com o início de algum quadro, em tolerância de 1e-6 s.
  - `BasicDuration` e `Ability.Duration` coincidem com a soma das durações do clipe.
  - Se `HunterShotDuration > 0`, ela é igual à duração do clipe `special_attack`.
- **Os `animation.json` dos personagens não são lidos em runtime.** Os quadros e as durações por quadro vêm do `SpriteFrames` embutido nos `.tres`. O JSON é manifesto de produção e é consumido por testes (por exemplo `tests/CombatManaScenario.cs` lê `fire-mage/special-attack/animation.json`). Os JSONs de `art/vfx/fireball/*` são lidos em runtime por `VfxPartManifest`, com schema próprio. **[V]** para a ausência de leitores nos personagens, com base em busca textual por `animation.json`. A garantia de que `.tres` e JSON estão iguais depende apenas de testes e da disciplina de produção. **[I]**

### Schema de `animation.json` (personagens) [V]

| Campo | Observação |
| --- | --- |
| `name`, `display_name` | `name` em snake_case, igual ao clipe do `SpriteFrames`. `display_name` não aparece nos JSONs do recruta. |
| `master_sha256` | Presente no mago e no arqueiro. Não confirmado no recruta. |
| `frame_size`, `pivot` | `[64, 64]`. O `pivot` do mago de fogo (`[32, 60]`) coincide com o `.tres`. Os `pivot` dos JSONs do arqueiro e do recruta não foram conferidos contra os `.tres`. |
| `loop`, `hold_final_pose`, `preview_loop` | `loop: true` apenas em `idle` e `run`. `hold_final_pose: true` em `death` de mago e arqueiro. Esses campos aparecem só nos JSONs de mago e arqueiro. |
| `frame_files`, `durations_ms`, `duration_ms` | `duration_ms` é igual à soma de `durations_ms`. Os JSONs do arqueiro trazem também `gif_delays_ms` (só prévia). |
| `sheet` | `file`, `columns`, `rows`, `margin`, `spacing`, `order: row_major`. |
| `events[]` | `{ name, frame_index, time_ms, vfx? }`. `vfx: "external"` indica que o efeito é desenhado fora do clipe. |
| `texture_filter`, `mipmaps` | `nearest` e `false`. |
| `root_motion`, `movement` | Só no `run` do recruta: o deslocamento é aplicado ao ator no jogo. |

Os eventos são metadados de produção. Os que importam para gameplay são os de contato e soltura, e nenhum deles é lido do JSON em runtime.

### Clipes, quadros e timings (JSON) [V]

| Espécie | Clipe | Quadros | Duração (ms) | Loop | Eventos (quadro, ms) |
| --- | --- | --- | --- | --- | --- |
| Recruta | idle | 4 | 1000 | sim | nenhum |
| Recruta | run | 8 | 480 | sim | `right_foot_contact` (0, 0), `left_foot_contact` (4, 240) |
| Recruta | basic_attack | 9 | 700 | não | `contact` (5, 370) |
| Recruta | special_attack | 9 | 835 | não | `contact` (5, 455) |
| Recruta | hit | 4 | 300 | não | `hit_reaction` (0, 0) |
| Recruta | death | 7 | 775 | não | `knee_contact` (2, 140), `body_contact` (4, 340), `rest` (6, 525) |
| Mago de fogo | idle | 4 | 1000 | sim | nenhum |
| Mago de fogo | run | 6 | 760 | sim | `foot_contact_near` (0, 0), `foot_contact_far` (3, 380) |
| Mago de fogo | basic_attack | 6 | 520 | não | `visual_flame_release` (2, 200) |
| Mago de fogo | special_attack | 10 | 900 | não | `visual_fireball_release` (5, 480, `vfx: external`) |
| Mago de fogo | hit | 4 | 280 | não | `hit_reaction` (0, 0) |
| Mago de fogo | death | 6 | 720 | não, mantém a pose final | `defeat` (0, 0), `final_pose` (5, 520) |
| Arqueiro | idle | 4 | 1000 | sim | nenhum |
| Arqueiro | run | 6 | 640 | sim | `near_foot` (0, 0), `far_foot` (3, 320) |
| Arqueiro | basic_attack | 5 | 480 | não | `visual_release` (0, 0), `contact_if_validated` (2, 200) |
| Arqueiro | precise_attack | 4 | 320 | não | `visual_release` (0, 0) |
| Arqueiro | special_attack | 6 | 560 | não | `release_target_lock` (0, 0), `resolve_or_dissipate` (3, 300) |
| Arqueiro | hit | 4 | 260 | não | `confirmed_damage` (0, 0) |
| Arqueiro | death | 6 | 680 | não, mantém a pose final | `defeated` (0, 0), `knee_contact` (2, 150), `hold_pose` (5, 490) |

Durações por quadro, em ms:
- Recruta: idle 300/200/220/280. run 70/60/60/50 repetido. basic 70/85/80/90/45/70/55/90/115. special 75/85/100/150/45/80/70/100/130. hit 50/75/85/90. death 55/85/105/95/85/100/250.
- Mago de fogo: idle 320/160/200/320. run 120/150/110 repetido. basic 90/110/60/70/100/90. special 80/90/110/150/50/60/70/90/100/100. hit 55/70/95/60. death 60/100/120/140/100/200.
- Arqueiro: idle 320/180/180/320. run 100/130/90 repetido. basic 80/120/50/100/130. precise 55/65/90/110. special 90/110/100/60/90/110. hit 50/70/90/50. death 60/90/110/130/100/190.

### Reprodução [V]

- **Prioridade em `TextureFor`:** morto toca `death` e segura o último quadro. Se está em ataque (`unit.Attack` e `elapsed < Duration`), toca o clipe do ataque, com `elapsed = attack.Elapsed + afterBattle`. Se `clock − hitSince < duração do hit`, toca `hit`. Senão toca `run` ou `idle`, em loop pelo módulo da duração.
- **`run`:** vale só em combate e com `unit.IsMoving`. O deslocamento vem da simulação, e o clipe não tem root motion.
- **`hit`:** é disparado por mudança de `unit.DamageVersion`. Se houver ataque em curso, o `hit` fica enfileirado e só começa depois do ataque. O ataque não é interrompido.
- **Quadro atual:** é derivado do tempo acumulado, somando `GetFrameDuration / GetAnimationSpeed`. Nenhum nó de animação avança sozinho.

### Sincronização com simulação e VFX [V, salvo indicação]

- **A simulação é a autoridade temporal.** `TimedAttack` guarda `Contact` e `Duration` vindos dos `.tres`: `BasicContact`/`BasicDuration` no ataque comum e `Ability.Contact`/`Duration` na habilidade. O dano ou a soltura ocorre no passo em que `Elapsed ≥ Contact`.
- **A animação só acompanha esses tempos.** `Validate` impõe que o contato coincida com o início de um quadro e que a duração coincida com a soma do clipe.
- **Valores dos `.tres`, todos iguais aos eventos do JSON:**

| Espécie | Ataque comum (contato / duração, s) | Habilidade (contato / duração, s) |
| --- | --- | --- |
| Recruta | 0,37 / 0,70 | 0,455 / 0,835 |
| Mago de fogo | 0,20 / 0,52 | 0,48 / 0,90 |
| Arqueiro | 0,20 / 0,48 | 0,21 / 0,32 (`precise_attack`) |

- **Bola de Fogo (`fire_mage`)** tem `ProjectileFlight = 0,3` s. `FireballVfx.Casts` exige `Visuals != null` e `ProjectileFlight > 0`. `visual_fireball_release` está no quadro 5 (480 ms), igual a `Ability.Contact` (0,48). `FireballVfx.Validate` exige que `Contact` e `ProjectileFlight` coincidam com `ReleaseMs` e `FlightMs` dos manifestos `art/vfx/fireball/*`. A carga do VFX é guiada por `unit.Attack.Elapsed` antes da soltura. Contato mais voo (0,78 s) cabe na duração de 0,90 s.
- **Disparo do Caçador:** `TimedAttack` (construtor `HunterShot`) usa `special_attack` do arqueiro. O contato é o fim da mira e a duração é `HunterShotDuration` (0,56 s), igual ao clipe. Os eventos `release_target_lock` e `resolve_or_dissipate` do JSON não têm leitor em runtime.
- **Conteúdo de VFX:** os detalhes de `ShotVfx`, `HunterAim` e `FireballFx` ficam em `docs/art/vfx/`.
- **Pivôs do VFX:** os pontos de lançamento e de impacto são calculados com o `Pivot` do `CreatureVisuals` e a escala `SpriteSize / 64` (`FireballVfx.Frame`).

[Atlas](../../art/prototype/creature-atlas.png) · [Arena](../../scenes/Arena.cs) · [TimedAttack](../../combat/TimedAttack.cs) · [FireballVfx](../../scenes/vfx/FireballVfx.cs)

### Caminho legado por atlas (espécies sem `Visuals`) [V]

Vale para as 4 espécies inimigas. Cada espécie tem uma pose de repouso, na linha 0, e uma de ataque, na linha 1. O desenho (`Arena.DrawPiece`, ramo `else`) escolhe a pose conforme o estado de combate. O pivô é a borda inferior da caixa de desenho (`side − 5 + bob + lift`). Os recortes do atlas têm limite inferior na linha local 62 (valor da ART-001, não reverificado **[I]**). A tabela abaixo descreve esse caminho: os valores de repouso (período de cerca de 1,5 s e amplitude de 2) e a janela de 0,28 s do ataque conferem com `Arena.cs`. Os estados "Ataque especial do chefe", "Invocação e morte" e os efeitos globais seguem a ART-001 e não foram reverificados **[I]**.


| Estado                   | Frames, tempo e repetição observados                                                                                                                                                                                               | Alinhamento ou evento                                                                                                                         |
| ------------------------ | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------- |
| Repouso                  | Um frame com oscilação vertical de até 2 unidades locais. A fórmula tem período aproximado de 1,50 s e deslocamento de fase por coluna.                                                                                            | A sombra permanece na âncora. Ficha e carta exibem o mesmo frame estático.                                                                    |
| Movimento no combate     | Sem sequência de caminhada. A mesma pose se desloca com a posição atual da criatura e mantém a oscilação.                                                                                                                          | A posição de combate é projetada sobre a grade; orientação, espelhamento e direções alternativas não mudam. O design atual usa 0,65 célula/s. |
| Arraste na preparação    | Sem frames adicionais. A peça recebe elevação visual de 7 unidades e é desenhada acima das outras.                                                                                                                                 | A sombra segue a posição arrastada, com realce na origem e na casa sob o cursor enquanto elegível.                                            |
| Ataque comum             | Um frame alternativo, exibido por até aproximadamente 0,28 s após um ataque em combate. A condição lê o cooldown e exige que já tenha ocorrido um ataque. Cada ataque pode reativá-lo.                                             | Impacto e início do feedback vêm do mesmo ataque resolvido. Não há antecipação ou recuperação desenhada em frames próprios.                   |
| Dano                     | Clarão quente na criatura atingida por até 0,22 s. A trilha procedural liga atacante e alvo por aproximadamente 0,22 s, com alfa decrescente.                                                                                      | O clarão e a trilha são registrados no impacto. A barra também reflete a vida atual.                                                          |
| Ataque especial do chefe | Sem sequência visual própria. A cada terceiro ataque, os alvos secundários geram a mesma trilha e o mesmo clarão dos demais golpes.                                                                                                | A simulação aplica todos os impactos correspondentes; a ficha do chefe explica a regra em texto.                                              |
| Invocação e morte        | Sem frames próprios. A unidade invocada entra na pose comum. Uma criatura derrotada deixa de ser desenhada ao perder toda a vida; sobreviventes e baixas aparecem nos painéis.                                                     | O estado já resolvido determina a presença da peça.                                                                                           |
| Oferta marcada           | Brilho procedural de duas varreduras na chegada de nova oferta marcada, com 0,85 s, pausa de 0,20 s e segunda varredura de 0,75 s. Não se repete continuamente.                                                                    | `Tween` altera o parâmetro de progresso do shader. A marca permanece pelo texto na carta e pelo losango depois da invocação.                  |
| Ambiente e subida        | Estrelas pulsam continuamente. A subida dura 2,2 s com barra de progresso, deslocamento das correntes, travessas e cenário, e excursão de até 18 unidades da plataforma. Há escurecimento perto da chegada e dissipação posterior. | Andar, troca da variante do piso e avanço da expedição são sincronizados na chegada.                                                          |


A lógica de combate avança a 60 passos por segundo. Como as poses são escolhidas pelo estado em execução, esse valor não define FPS de animação nem duração de cada recorte. [Mecânicas](../game-design/mechanics.md) · [Simulação](../../combat/CombatSimulation.cs) · [Trilha](../../combat/AttackTrace.cs) · [Ficha](../../scenes/CreatureSheet.cs) · [Carta](../../scenes/SummonCard.cs) · [Shader](../../scenes/CardGlow.gdshader) · [Subida](../../expedition/ExpeditionController.cs) · [Cenário](../../scenes/Skyline.cs)

## Diagnóstico

- A captura do combate no piso 1 mostra mudança de pose e clarão sem sacrificar a leitura das duas equipes nessa amostra. Peças próximas se cobrem parcialmente. A leitura de vários impactos simultâneos, da morte e do sino do chefe ainda precisa de observação em movimento com a formação preenchida.
- O alinhamento vertical inferior do atlas é uniforme. A largura e a altura opacas variam entre estados, em especial nas armas, galhadas e chamas. A passagem entre as duas poses pode parecer abrupta em algumas espécies e merece teste quadro a quadro em jogo.
- A animação junta recortes de pixel art, movimento com coordenadas fracionárias e efeitos suaves em desenho procedural. A consistência de contornos e a intensidade de clarões pedem validação em outras escalas e em uma sequência de combate mais longa.

## Diretrizes propostas para aprovação (ART-001; revisar após o piloto)

1. Validar a leitura de **repouso, ataque e impacto** com o atlas atual antes de definir novas sequências. Registrar por estado a finalidade, número de frames, FPS visual, duração, loop, dimensões, pivô, direções, antecipação, recuperação e evento de sincronização.
2. Comparar um sinal visual próprio para o sino e uma confirmação curta de baixa com a apresentação atual. Aprovar o peso de cada efeito, o limite de clarão e uma variante de movimento reduzido em cenários com vários impactos.
3. Conservar a âncora de contato com o chão durante a revisão de silhuetas. Conferir transições com o sprite de repouso, sobre pisos das duas famílias e em composição com barras, ficha e cartas. Reservar direções extras e sequências de caminhada para casos em que melhorem leitura ou tenham uma necessidade confirmada.
4. Vincular o feedback de impacto a eventos reais da simulação. Qualquer antecipação do sino deve alinhar seu momento de início ao que o jogador pode inferir do terceiro ataque. Duração funcional, dano e intervalo de ataque pertencem ao Game Design. Limites de frequência dos efeitos e contagens de frames ficam em aberto até aprovação.

Ver também [Direção artística](ART_DIRECTION.md) · [Padrões visuais](VISUAL_STANDARDS.md) · [Catálogo](ASSET_CATALOG.md).
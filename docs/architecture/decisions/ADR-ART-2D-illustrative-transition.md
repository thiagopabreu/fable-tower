# ADR-ART-2D — Transição para 2D estilizado ilustrativo

- Data: 2026-12-11
- Status: PROPOSED — aguarda aprovação do Game Director e revisão independente.
- Escopo: contratos técnicos de arte e apresentação. Nenhuma regra de combate, atributo, balanceamento ou tempo de simulação é alterado. Nenhuma mudança de código é proposta por este ADR.

## Contexto

A [Art Bible](../../art/ART_BIBLE.md) v1.0 deixava a técnica de renderização pendente de piloto (cap. 19) e não impõe 64 × 64 nem isometria matemática (cap. 5). O runtime atual foi construído para pixel art detalhada: atlas de células 64 × 64, filtro `Nearest` na Arena, escala fracionária de desenho e camadas de FX com premissas de pixel art ([ADR-FX](ADR-FX-layer-composition.md)).

## Decisão do Game Director (2026-12-11)

Registrada em [ART_DECISIONS.md](../../art/ART_DECISIONS.md) (AD-002 e AD-003).

1. Técnica: 2D estilizado e ilustrativo. Pixel art e 64 × 64 deixam de ser padrão para novos assets e viram legado preservado.
2. Resolução, frames, direções, rig e shaders serão definidos no piloto do Arqueiro da Torre.
3. A referência de pose do piloto é o Master v2 Combat Ready.
4. Não há descarte nem migração automática de assets existentes.

## Contratos técnicos afetados

Todos continuam vigentes até a decisão pós-piloto. Itens marcados (I) são inferência a confirmar.

| Contrato | Evidência | Impacto provável |
|---|---|---|
| `AtlasCellSize` 64 e atlas 640 × 128 por `AtlasColumn` | `balance/CreatureDefinition.cs:5-20`; `system-contracts.md:41` | A célula única assume um tamanho. Sprites ilustrativos podem ter dimensões e proporções diferentes |
| Pivô validado contra a célula | `scenes/CreatureAnimationPlayback.cs:29-30` (`Pivot < AtlasCellSize`) | Pivô em coordenadas da célula 64. Precisa ser definido por clipe ou por recurso (I) |
| Filtro | `scenes/Arena.cs:85` (`Nearest` na Arena); `:96,:102` (`Linear` em `ShotFxLayer` e `FxLayer`) | Ilustração costuma exigir filtragem linear, mipmaps e tratamento de borda alfa. Hoje a Arena inteira é `Nearest` e os FX são `Linear` |
| Escala de desenho 1,25 (80/64) e 1,475 do Bell Guardian (94,4/64) | `docs/art/VISUAL_STANDARDS.md` | Escalas fracionárias eram risco de pixel snapping. Para ilustração deixam de ser problema, mas a escala nominal do sprite precisa ser nova |
| Arena, TileSet 144 × 68 (recorte 144 × 84, origem (0,−8)) e projeção `Arena.Screen` (72/34) | `system-contracts.md:42`; `scenes/Arena.tscn` | Tabuleiro contextual e grade oculta no combate (Art Bible cap. 8) mexem no desenho do piso e no TileSet. Fora do escopo do piloto |
| Hit area 46 × 75 | `scenes/BoardInteraction.cs`; `system-contracts.md:41` | Calibrada para o sprite 64 × 64 atual. Precisa ser reavaliada com o novo tamanho |
| Camadas de FX e teto aditivo 0,30 (pixel art) / 0,60 (render moderno) | `ADR-FX`; AD-001 | O teto 0,30 é específico de pixel art. O que vale para o estilo novo é decisão artística pendente do Game Director. A luz da Arena também ilumina sprites desenhados no item de canvas da Arena (`ADR-FX`, consequências) |
| `animation.json` e eventos (`visual_fireball_release`) | `art/**/animation.json` (25 arquivos) | (I) Verificar se o schema carrega dimensão de frame, pivô e direções por clipe ou se assume a célula |
| Testes | `tests/PrototypeBaseline.cs`, `ArcherScenario.cs`, `RecruitScenario.cs`, `FxScenario.cs`, `ShotVfxScenario.cs`, `CombatManaScenario.cs`, `FireballCapture.cs`, `ShotCapture.cs` aparecem em busca por `64`, `CellSize`, `Nearest` e escalas | (I) A dependência exata de cada teste não foi verificada. Revisar após o piloto, sem presumir regressão |
| Renderer `gl_compatibility`, viewport 1920 × 1080, stretch `canvas_items` | `project.godot:20-23,36` | Não muda por este ADR. Qualquer recurso de render moderno precisa ser validado nesse renderer, como feito em `ADR-FX` |

## Alternativas consideradas

- **Manter 64 × 64 e pixel art como padrão.** Rejeitada pela decisão do Game Director.
- **Migração total em uma etapa.** Rejeitada: a Art Bible proíbe descarte automático e os parâmetros técnicos ainda dependem de medição.
- **Convivência controlada com contratos por asset.** Recomendada (abaixo).
- **Definir agora o novo contrato (resolução, pivô, filtro).** Prematuro: os parâmetros devem sair do piloto.

## Estratégia de convivência legado × novo

1. **Legado intacto.** Os contratos atuais permanecem a regra do runtime para assets integrados (Mago, Recruta, Arqueiro v1 e protótipo). Nenhuma alteração em `AtlasCellSize`, `Arena`, TileSet ou testes durante o piloto.
2. **Piloto isolado.** Arena experimental e assets do piloto fora de `art/` de produção (`art-dev/` e cena de teste), sem substituir assets em uso (Art Bible cap. 19). A pasta exata é decisão do Developer e do Architect no plano do piloto.
3. **Contrato novo por evidência.** Só depois da avaliação do piloto pelo Game Director o Architect propõe o contrato do estilo 2D ilustrativo (dimensão e pivô por clipe, filtro por camada, escala, hit area) em um ADR sucessor.
4. **Mudança de código só depois, e incremental.** A estratégia de integração (convivência de dois formatos de sprite, ou migração em lotes) será planejada com o Developer e aprovada pelo Game Director. Este ADR não autoriza refatoração.
5. **Rastreabilidade.** Cada asset novo registra técnica e estado no catálogo. Os assets legados ficam marcados como legado, não DEPRECATED, até o Game Director decidir.

## O que o piloto deve medir

Nas condições definidas pela Art Bible (cap. 19: mesma escala, câmera, cenário, luz, ação e duração):

- **Desempenho.** Tempo de quadro médio, p95 e máximo, e chamadas de desenho, com o método da medição existente (`docs/art/vfx/fireball-cinematic-v1.md`: 1280 × 720, `gl_compatibility`, 4,79 contra 3,57 ms de linha de base na GPU de referência), mais memória de texturas.
- **Integração.** Pivô e alinhamento ao chão, sincronização do impacto com os eventos, comportamento do filtro em escala fracionária, recorte e borda alfa, e interação com as luzes e a distorção existentes.
- **Legibilidade.** Silhueta na escala real, com sobreposição de criaturas e VFX simultâneos, e hit area (46 × 75 ou nova).
- **Produção.** Esforço por clipe, retrabalho e reutilização entre animações e criaturas.
- **Contratos.** Quais itens da tabela acima precisam mudar e o custo estimado de cada mudança.
- **Critérios de aprovação do cap. 16** da Art Bible, com evidência visual registrada.

## Consequências

- Positivas: a decisão de identidade fica separada da migração técnica, e o legado é preservado sem descarte.
- Negativas: até a decisão pós-piloto, dois padrões coexistem na documentação, com risco de agentes aplicarem o padrão errado. Os documentos de arte precisam rotular claramente o que é legado.
- Pendência: decidir se o teto aditivo e as regras de FX do AD-001 valem para o estilo 2D ilustrativo.

## Sistemas afetados

Atlas de criatura, reprodução de animação, Arena e TileSet, hit area, camadas de FX, documentação de arte. Nenhum sistema de combate.

## Condições para reavaliação

- O Game Director aprova, rejeita ou ajusta os parâmetros após o piloto: abrir ADR sucessor com o novo contrato.
- O piloto mostrar que o renderer `gl_compatibility` é um bloqueio.
- Surgir necessidade de integrar um asset novo antes da decisão: tratar como exceção aprovada pelo Game Director.

# Padrões do Game Design Document — Fable Tower

This document defines how the GDD is written, organized, and maintained. The game itself is specified in [game-design-document.md](game-design-document.md). Before changing the GDD, the Game Designer must consult these standards and the relevant source records.

## 1. Princípios de documentação

| Principle | Standard |
|---|---|
| Single source of truth | Give each game rule one official definition in the GDD. Other documents may link to it and retain distinct evidence or specialist detail, but must not establish competing rules. |
| Clarity | Write objectively, with precise terms and conditions that readers can interpret consistently. |
| Consistency | Check related rules and terms across chapters. Record conflicts for the Product Owner/Game Director; do not resolve them arbitrarily. |
| Modularity | Keep each chapter responsible for a clear design domain. Place a rule where it is primarily defined and reference it elsewhere. |
| Non-redundancy | Avoid repeating official rules. Summarize only when needed for context and link to the canonical definition. |
| Traceability | Record relevant approval, rationale, and originating evidence or decision history when known. Distinguish a verified source from an inference. |
| Evolution | Treat the GDD as a living document. Prefer changes that preserve a stable structure and can be extended without reorganizing the whole document. |
| Feasibility | Consider project scope and production capacity, but do not silently change the intended game because implementation is currently limited. |
| Technical independence | Specify player-facing behavior and design intent. Keep classes, methods, frameworks, code structures, and architecture in technical documentation. |
| Testability | State rules clearly enough to validate by playtest, inspection, or another suitable method. Automated tests are optional and are not implied by this standard. |
| Governance | Do not modify or remove an approved decision without the project's authorization rules. Send product-level decisions to the Product Owner/Game Director. |
| Standardization | Use consistent terms, names, headings, status labels, and formatting. Define shared terms in the glossary. |
| Proportionality | Match detail to a rule's complexity and importance. Avoid bureaucracy, repetition, and unnecessary length. |
| Intent vs. implementation | Distinguish intended behavior, approved design, proposals, open questions, and verified implementation. One state does not imply another. |

## 2. Princípios de Game Design

Use these principles to evaluate existing and proposed mechanics. They guide analysis; they do not authorize changing an approved decision. If a mechanic appears to conflict with a principle, document the issue and present a separate proposal.

| Principle | Guideline |
|---|---|
| Player First | Prioritize the player's experience. |
| Intentional Design | Each mechanic should serve a purpose in the intended experience. |
| Meaningful Choices | Choices should produce relevant consequences. |
| Risk and Reward | Risks should have proportional rewards. |
| Easy to Learn, Hard to Master | Support initial understanding while preserving strategic depth. |
| Counterplay | Allow strategic responses to threats where appropriate. |
| Emergent Gameplay | Encourage strategies that can arise from interactions among systems. |
| Strategic Diversity | Avoid one strategy remaining dominant. |
| Fairness | Keep rules coherent, understandable, and predictable within the game's proposal. |
| Feedback | Clearly communicate actions, results, and state changes. |
| Replayability | Encourage different experiences across runs. |
| Progressive Complexity | Introduce complexity gradually. |
| Accessibility | Reduce unnecessary barriers to the experience. |
| Simplicity | Avoid complexity that adds no meaningful value. |
| Cohesion | Ensure systems contribute to a unified experience. |

## 3. Estrutura oficial do GDD

Keep these 20 chapters in this order. A chapter may state that a domain is undefined; do not fill gaps by inventing decisions. Move a rule when its primary responsibility changes, then update cross-references.

1. **Visão geral do jogo** — concept, identity, genre, platforms, audience, references, value proposition, differentiators, and conceptual scope.
2. **Pilares de Game Design** — pillars, experience identity, design objectives, non-negotiable characteristics, decision guidance, conceptual limits, and experiences to avoid.
3. **Experiência do jogador** — player fantasy, desired emotions, motivation, journey, learning curve, strategic depth, agency, decisions, and expectations.
4. **Ciclo de gameplay** — ciclos principal, secundário e meta; fluxo da partida e da expedição; fases, transições, condições de início/fim e ciclos de decisão/ação/recompensa.
5. **Mecânicas fundamentais** — player actions, core rules/interactions, positioning, summoning, card use, resources, constraints, and operating conditions.
6. **Sistemas de jogo** — responsibilities, rules, dependencies, and interactions for expedition, board building, summoning, composition, synergies, deck building, spells, mana, rewards, encounters, roguelike difficulty, events, and modifiers; include other documented systems as relevant.
7. **Sistema de combate** — combat structure and flow, automatic combat, real-time intervention, attacks, abilities, damage, defense, targeting, movement, positioning, status effects, victory/defeat/stalemate, and cross-system interactions.
8. **Personagens e entidades** — playable characters, creatures, enemies, bosses, attributes, classes, races, factions, archetypes, abilities, behaviors, and strategic identity.
9. **Progressão** — within-match/expedition and permanent progression where applicable, unlocks, creature evolution, power and difficulty curves, learning and complexity.
10. **Economia e recursos** — resource definitions, currency, mana, costs, generation/consumption, rewards, shops/trades if established, scarcity, and economic decisions.
11. **Conteúdo do jogo** — cards, creatures, spells, abilities, items, equipment, events, encounters, modifiers, categories, and criteria for new content.
12. **Mundo e design de fases** — estrutura do mundo, mapas, arenas, tabuleiros, fases, biomas, andares, exploração, estrutura da expedição, geração procedural e variedade de encontros.
13. **Narrativa e universo ficcional** — universo, contexto narrativo, história, ambientação, personagens narrativos, raças/facções como lore, conflitos, eventos e relação com o gameplay.
14. **Balanceamento** — philosophy, power/difficulty curves, strategic diversity, risk/reward, balance criteria, probabilities, tunable parameters, relevant design formulas, dominant strategies, and adjustment guidance.
15. **Interface e experiência do usuário** — HUD, menus, navigation, controls, information hierarchy, visual/action feedback, card/creature/synergy presentation, combat readability, and state communication.
16. **Direção artística** — conceptual visual identity, style, palette, character/environment identity, animation, effects, readability, and relation to gameplay. Detailed art production belongs in art documentation.
17. **Direção sonora** — auditory identity, music, effects, ambience, audio feedback/event cues, and relation to gameplay.
18. **Acessibilidade e configurações** — legibility, controls, audio/visual configuration, reduced motion, non-color-only information, personalization, and interaction barriers.
19. **Validação de Game Design** — playtest approach, hypotheses, acceptance criteria, useful metrics, experience/mechanic/balance evaluation, issue discovery, and refinement.
20. **Glossário** — official terminology, names, concepts, abbreviations, and project definitions.

## 4. Padrão de especificação de mecânicas e sistemas

Use the fields that help a reader understand and validate a mechanic. Do not require every field for trivial rules.

| Field | Purpose |
|---|---|
| Name | Official identifier. |
| Definition | What the mechanic/system is. |
| Objective | Why it exists and what experience it supports. |
| Function | How it works from the game's perspective. |
| Rules | Required conditions and behaviors. |
| Constraints | Limits and disallowed behavior. |
| Interactions | Relationship with other mechanics/systems. |
| Dependencies | Systems or conditions needed to function. |
| Exceptions | Special-case behavior. |
| Parameters | Tunable values. Identify hypotheses as such. |
| Examples | Practical cases, clearly labeled if illustrative. |
| Validation criteria | How to observe or verify the intended behavior. |
| Status | Current design decision state and, separately, implementation evidence if relevant. |

### Estados e evidências

Use the following design states and meanings. State the approved scope and source when available. A proposed concept or playable behavior must never be presented as an approved design rule solely because it appears in a prototype.

| Estado | Significado |
|---|---|
| **Proposto** | Candidate rule or direction awaiting evaluation and approval; it is not an approved design decision. |
| **Em avaliação** | Under analysis, prototyping, or playtest to assess a candidate; evaluation does not itself approve the rule. |
| **Aprovado** | The Game Director has approved the stated design scope. Details outside that scope remain open. |
| **Em validação** | An approved direction is undergoing a defined validation activity; evidence may guide refinement within the approval authority. |
| **Descontinuado** | Replaced or removed from current design; preserve its history where relevant, and do not present it as current. |

Record implementation separately as **Implementado**, **Não implementado**, or **Desconhecido**. These labels describe evidence for a build; they are not design states and do not change whether a design is approved or proposed.

When the source is incomplete, label the question as undefined/open. When sources disagree, describe both positions, link them, and route the conflict to the Product Owner/Game Director. Do not silently select a winner or fill in missing values. Preserve relevant source references after consolidation so the origin of a decision remains inspectable.

## 5. Responsabilidades documentais

| Document | Responsibility |
|---|---|
| GDD | Game vision, player experience, rules, mechanics, and game systems. |
| TDD | Software architecture, implementation, and technical decisions. |
| ADD / art documentation | Detailed art specifications and asset production standards. |
| Balance document | Large operational tables, tuning parameters, and balance-change records when their detail warrants a separate document. |
| Narrative document | Expanded story and worldbuilding when their scope warrants a separate document. |
| Design Decision Log | Historical decisions and rationale; it does not replace current GDD rules. |
| Roadmap | Approved delivery plans and milestones. |
| GitHub Projects | Operational task management. |
| AGENTS.md | Agent governance and behavior. |

Do not create a supporting document just to move a small amount of design information out of the GDD. Keep a separate document only when its responsibility is distinct or its volume would make the GDD harder to maintain. Link to detailed supporting evidence rather than copying it wholesale.

## 6. Regras de consolidação e manutenção

- Preserve approved decisions and the project's established identity.
- Evaluate every relevant source; consolidate relevant design intent, rules, and decisions into the GDD.
- Unify duplicate definitions, move misplaced material, improve unclear wording, and standardize terminology.
- Define each rule once. Use internal links instead of duplicating full specifications.
- Keep proposals, implementation facts, approved decisions, and unknowns visibly separate.
- Do not remove source documents, change gameplay, promote suggestions, or fill gaps without authorization/evidence.
- Record conflicts, obsolete descriptions, ambiguous terms, and missing decisions for review.
- Keep implementation architecture and code-level detail in technical documentation. It is acceptable to name the build used to verify prototype behavior.
- Make internal links relative to the linking file and repair them when content moves.
- Keep the GDD concise enough to maintain; preserve meaningful detail and validation conditions.
- Changes to established approved rules require the project's approval and should have traceable rationale.

## 7. Governança

The Game Designer maintains game-design specifications and consistency, and does not change approved decisions without authorization. The Product Owner/Game Director has final authority over vision, identity, scope, and strategic design decisions. Developers implement approved specifications and do not invent missing game rules. Architects decide technical architecture without changing gameplay for convenience. Artists and animators respect gameplay intent and legibility; they do not change gameplay rules. Product Managers prepare executable work from approved specifications but do not approve scope or identity changes. Reviewers check conformance independently. The Orchestrator coordinates work and routes unresolved decisions to the appropriate authority.

If these standards appear to conflict with project governance, record and route the conflict; do not modify governance documents as part of a GDD edit.

## 8. Níveis de maturidade documental

These levels indicate an order of design maturity, not a rigid production sequence. Accessibility, balance, and validation should be considered from early stages.

1. **Foundation:** game overview, pillars, player experience, and gameplay loop.
2. **Playable structure:** fundamental mechanics, game systems, combat, entities, progression, and economy.
3. **Expansion:** content, world and level design, narrative, balance, interface, and art direction.
4. **Refinement:** audio direction, accessibility, validation, and ongoing refinement.

Not every chapter must be complete during a consolidation. Explicitly record what is known, what is approved, what is proposed, and what still needs definition.

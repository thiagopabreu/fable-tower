# Fable Tower Game Design Document

**Approved — product vision.** Fable Tower is a single-player fantasy game on an isometric board that combines auto-battling, roguelike expeditions, deck building, and strategy with real-time interventions. The player builds an army and a deck while climbing the tower. Creatures fight automatically while the player uses spells to influence the outcome. The expedition connects these decisions through survivors, losses, and changing resources and card options.

Teamfight Tactics informs composition, positioning, synergies, and automated battles. Slay the Spire informs deck growth during a run, resource trade-offs, rewards, and build variety. Fable Tower develops its own rules around a persistent formation, the tower ascent, and spells played during automatic combat.

## Design status

| Status | Meaning |
| --- | --- |
| **Implemented** | Playable behavior documented at the prototype revision below. |
| **Approved** | Direction approved by the Game Director at the scope stated. Product concepts leave detailed rules, values, architecture, and implementation for later approval. |
| **Proposed** | Candidate rule or experiment awaiting evaluation. |
| **Open Decision** | A choice the Game Director still needs to make. |
| **Deferred** | A decision or feature deliberately postponed for the stated scope. |

The baseline below is **Implemented**. Survivors carry their remaining health upward, and casualties can shrink the summon deck. See [Mechanics](mechanics.md) for detailed rules and examples and [Design Decisions](design-decisions.md) for the baseline's evidence and decision history.

| Build reference | Playable prototype |
| --- | --- |
| Repository revision | `908937a` |
| Format | One expedition per run |
| Primary input | Mouse for cards, inspection, and placement |
| Setting | A tower at night, an ascending lift, and the Bell Guardian on the final floor |
| End conditions | Clear floor 10 with a living ally, or lose the entire formation |

**Implemented — subsequent prototype changes.** Revision `94cc63c` adds movement-speed validation and a combat timeout. If both sides still have living units after 3,600 simulation ticks, the run shows a stalemate result and offers a restart, with no reward or ascent. Revision `a35decb` also gives affordable summons an explicit **Formation full** state when there is no space. The rules and values below use the baseline revision unless a later change is identified. [Expedition run](../../expedition/ExpeditionRun.cs) · [Phase panel](../../scenes/PhasePanel.cs) · [Summon card](../../scenes/SummonCard.cs)

## Player experience

**Approved — design pillars.**

- **Build an army.** Recruit and position creatures around their roles, abilities, synergies, and the enemy composition. The starting formation should matter throughout the fight.
- **Build a deck during the expedition.** Develop card options as the run unfolds so different expeditions support different strategies.
- **Intervene during automatic combat.** Use real-time spells to answer threats or exploit openings. Choosing a target and moment should reward judgment with manageable input pressure.
- **Find complementary pieces.** Combine characters, cards, abilities, races, classes, and factions to support multiple viable compositions.
- **Manage risk across floors.** Preparation and combat decisions can change the formation and resources available for the next challenge.

## Expedition flow

**Approved — core loop.** Prepare for the encounter by assessing threats, survivors, and resources. Use available summon cards to recruit and arrange allies, then assess which synergies the composition and placement can activate. Commit the formation and let units fight automatically while choosing when to cast available spells. Resolve the battle and its consequences, choose rewards and develop the deck, then ascend to the next challenge when the expedition continues.

**Implemented — prototype phases.**

| Phase | Available decisions and transition |
| --- | --- |
| Preparation | Inspect creatures and offers, summon, reroll, and arrange allies. **Start battle** commits the formation. |
| Combat | Watch or inspect living creatures. The simulation resolves the fight when a side has no living units. |
| Reward | After clearing floors 1 through 9, choose to discover a species or gain bonus mana. |
| Ascent | A 2.2-second lift sequence advances the expedition one floor. On arrival, apply the reward and income, restore survivors to their formation cells, and create the next encounter and hand. |
| Victory | Defeat the Bell Guardian encounter on floor 10 with at least one ally alive. The result screen offers **New expedition**. |
| Defeat | Losing every ally ends the run. This takes precedence if both sides have no survivors. The result screen offers **New expedition**. |

A new expedition starts on floor 1 with 2 mana, one Bastion already deployed, and a draw pool of two Bastion copies, one Salamander, and one Moon Wolf. The starting Bastion occupies the arena's authored marker, adjusted to a valid allied cell. Restarting resets the run to that opening configuration.

## Board and formation

**Approved — formation design.** Summon cards turn deck options into deployed allies. Space, role coverage, placement relative to allies and enemies, and the need to protect survivors should inform recruitment. An ally that survives can keep a valuable cell occupied. An ally that falls opens a slot and may weaken the composition or its future recruitment options.

**Implemented — board rules.**

The default board is 4 × 4. Rows 0 and 1 contain the enemy starting area. Rows 2 and 3 contain eight allied formation cells, with row 2 as the frontline. Both sides can traverse the full board during combat.

During preparation, drag a living ally to an allied cell. Dropping onto an occupied allied cell swaps the two allies. A drop outside the allied area leaves the formation in place. Summons occupy the first free allied cell, scanning the frontline before the rear row and moving from left to right within each row.

`Home` is the cell assigned during preparation. It determines frontline protection throughout the battle and the survivor's placement on the next floor. Combat movement changes the creature's current position independently.

## Summoning and economy

**Implemented — summon offers.**

| Rule | Default |
| --- | --- |
| Opening mana | 2 |
| Mana cap | 20 |
| Income when advancing | 2 mana |
| Bonus mana reward | 1 additional mana, for 3 total on that ascent before applying the cap |
| Reroll cost | 1 mana |
| Offer limit | Up to 3 cards |
| Starting species cost | 2 mana per summon |
| Discoverable species cost | 3 mana per summon |

At the beginning of each floor, shuffle a copy of the summon deck and show up to three offers. The hand can contain multiple copies of one species when the deck contains duplicates. A reroll replaces the current hand with a fresh draw and can repeat a species or mark. It requires mana and at least one card in the deck.

Summoning consumes mana and the selected offer. The copy in the summon deck stays available for future draws. A purchase requires both sufficient mana and a free formation cell. Each allied casualty removes the unit and, if present, one copy of its species from the deck. An empty deck produces an empty hand.

The discovery reward randomly adds one previously undiscovered species to the deck. The current discoveries are Oracle, Watcher, and Fenrir, each available once per expedition. The added species can appear in the hand drawn on arrival. Once all three are discovered, the reward screen offers bonus mana. Each ascent grants base income regardless of the chosen reward. Survivors retain their exact remaining health and their marks.

### Marks

Each offer independently has a 25% chance to receive a mark. When marked, it has an equal chance of receiving Vital, Astral, or Swift. The same species can appear with different marks across offers.

| Mark | Effect |
| --- | --- |
| Vital | Adds 12 maximum health and starts the summoned creature with that extra health |
| Astral | Adds 2 to base attack before combat multipliers |
| Swift | Multiplies the attack interval by 0.85 |

### Deck building during an expedition

**Approved.** Building the deck is a central run decision. Summons shape which formations the player can build, and spells shape which threats and opportunities the player can address during battle. Choices should support both reliable access to core cards and specialization around a composition or spell strategy.

**Open Decision.** Define the opening pool and what acquisition, voluntary removal, and upgrades mean for summons and spells. Duplicates can improve access to a key card and dilute other options. Rarity can shape reward access, and upgrades can specialize a card's role. Each of these choices depends on how offers, draws, discards, and rewards work. The prototype already demonstrates reusable species copies and expansion by discovery. Marks belong to individual offers and deployed survivors.

| Deck model under evaluation | Benefit | Trade-off |
| --- | --- | --- |
| Unified pool with access in the relevant phase | Summons and spells compete for deck space, making the mix an explicit build choice. | Poor ratios can starve a phase of usable cards unless access is controlled. |
| Separate summon and spell decks | Each phase can have predictable access, and the summon baseline can be evaluated independently. | Two pools add management and need reward decisions that connect their builds. |
| Shared collection with separate preparation and combat selections | Acquisition can serve one build while phase-specific selection reduces unusable draws. | Selection and allocation add rules and can soften the cost of specializing. |

**Open Decision — casualties and deck loss.** The current coupling makes survival matter and can compound a setback by weakening the formation and future offers at once. Preserve it as the comparison baseline. Evaluate retaining species-copy loss, adapting it through a recoverable penalty, or moving the lasting cost to the formation and resources. Spell access, recruitment recovery, and reward design depend on this decision.

## Combat

**Implemented — automatic combat.**

The simulation advances in fixed steps of 1/60 second. Within each step, living allies act in formation-list order, followed by living enemies in their encounter order. A unit targets the nearest living opponent by current board distance. Equal distances favor the first eligible target in the opposing list.

Units move at 0.65 cells per second. When out of range, a unit can wait for an opponent moving into reach or search for a reachable attack position. The search uses orthogonal steps through free cells and considers where moving opponents will finish their steps. A moving unit reserves its origin and destination until it arrives. If there is no available route, it waits and reevaluates.

An attack requires an in-range target, a completed movement step, and a ready cooldown. Range uses Euclidean distance with an effective minimum of 1 cell. The interval in the roster is the time between attacks once a unit can attack. Enemies and newly summoned allies start with a random cooldown between 0.2 and 0.8 seconds. The deployed Bastion on floor 1 and allies returning to their formation on later floors start with a 0.4-second cooldown.

### Synergy and frontline defense

A living deployed ally gains **25% attack damage** while at least one other living ally within **1.5 cells** shares its race or class. The bonus applies once per creature even when several neighbors qualify or both tags match. Movement and casualties can change links during the fight. The HUD can show several active tags even when a creature receives a single damage multiplier.

An ally assigned to the frontline takes **15% less damage from normal attacks**, including after moving away from that row. Normal hit damage is the attacker's effective attack multiplied by 0.85 against a frontline ally. A creature falls at zero health. The Bell Guardian's secondary bell damage uses its own flat value.

**Formation example.** Salamander and Oracle share Elemental and Arcanist. If deployed on adjacent cells, both gain the attack bonus. An unmarked Salamander's effective attack is 13.75 while linked. Its attack returns to 11 if Oracle falls or moves out of the 1.5-cell radius and no other ally qualifies.

### Synergy design

**Approved — composition dimensions.** Race describes a creature's origin or nature, class describes its specialization or combat role, and faction describes its affiliation with a group or entity. A creature can have attributes in all three dimensions at once.

**Proposed.** The Game Director's direction for the current class and race exploration counts distinct living allied species across the board without a proximity requirement. The initial threshold and its rationale are recorded in the specialist proposal. Quantity, proximity, conditional activation, tiers, cross-category effects, and access to cards or abilities are design candidates. The playable proximity rule makes movement and placement affect the bonus. Global species counting shifts the emphasis to recruitment and survival while placement still affects protection and combat. [Current synergy proposal](synergy-system.md) · [Historical proximity proposal](design-decisions.md#piece-synergy-system)

**Deferred.** Faction mechanics are deferred in the current synergy exploration. The earlier expanded proximity variant is also deferred. **Open Decision.** Define activation and loss timing, who benefits, what copies receive, how categories interact, and whether the roster and board support additional tiers. [Synergy decisions](synergy-system.md#decisões-pendentes-do-game-director)

### Cards and real-time spells

**Approved — conceptual card categories.**

| Category | Design purpose |
| --- | --- |
| Summon | Adds a character to the player's formation. |
| Global spell | Can be used independently of any specific character's presence. It can still have a cost, valid target, or combat window. |
| Conditional spell | Depends on composition, active synergies, resources, or the current battle state. |
| Character-linked spell | Depends on a specific character. It can also carry a separate activation requirement. |

**Open Decision.** These labels describe what a card does and what enables it. A spell can be character-linked and conditional, and a global spell can have a formation-independent condition. A spell's area of effect is independent of its eligibility. Decide how overlapping labels and multiple requirements are presented before using them to drive card access or rewards.

**Approved — real-time intervention.** The formation handles movement and attacks automatically. The player uses available spell cards during combat to influence key moments. The formation remains the main source of sustained combat power, and the player needs time to read the situation and choose a target.

**Proposed.** Effects to evaluate include direct or area damage, defense, healing and support, crowd control, and buffs or debuffs. Compare unit, cell, and area targeting with a preview of valid targets and affected pieces. Telegraph preparation and impact, show costs and unavailable reasons, and communicate outcomes clearly alongside attack and synergy cues. Compare immediate and timed casts, with explicit handling for canceling, losing a target, or interrupting a cast. The first exploration proposes global spells, a separate deck, hand selection with the formation known, and time slowdown while aiming. Composition-gated and signature spells are **Deferred** for that exploration. [Spell exploration](ideas-to-study.md#sistema-de-magias-durante-o-combate)

**Open Decision.** A shared resource makes spending on summons compete with casting and can punish an already weak formation. A dedicated combat resource isolates spell pacing and adds another budget to read. A limited hand or limited uses can bound intervention with fewer resource rules and offer less flexibility within a fight. Decide availability, costs, use limits, timing, and resource recovery together. Healing and protection also affect the next floor through retained health and casualties.

### Card and ability requirements

**Approved — concept.** A spell or ability can depend on a specific character, race, class, faction, active synergy, unit count, position, character state, available resource, or encounter condition. Requirements can be combined. For example, a spell might require three characters of an illustrative Mage class, an ability might require Fenrir alive on the board, or a spell might require an active faction synergy.

**Open Decision.** Define how multiple requirements combine, when eligibility updates, and what happens when movement, a casualty, or a resource change invalidates a requirement. **Proposed.** Show the change immediately and block confirmation if the conditions or target fail before commitment, with no spend on a canceled or invalid action. After commitment, compare completing a cast from the committed state, rechecking at impact, or ending a sustained effect when its prerequisite fails. Specify refunds and whether requalification restores access for each applicable case.

### Character abilities

**Implemented.** Creatures use basic attacks. The Bell Guardian also has a signature attack trigger described in [Encounter progression](#encounter-progression).

**Proposed.** Character abilities can express a unit's role through passive effects, automatic triggers, conditional effects, or player activation, including through a character-linked card. A conditional ability can use an automatic trigger or player input. Race, class, and faction can qualify effects or be affected by them, and spells can change the state that enables an ability. Define triggers, targets, effects, repetition limits, and cues per ability. Player-activated abilities and signature cards need a clear relationship to spell access and costs. [Creature system](creature-system.md)

## Creature roster

**Implemented — prototype roster.** Attack and health are base values before marks and floor scaling. Range shows the configured value and, where different, the effective minimum used in combat.

### Allies

| Species | Availability | Race | Class | HP | Attack | Interval (s) | Range (cells) | Mana |
| --- | --- | --- | --- | ---: | ---: | ---: | ---: | ---: |
| Bastion | Deployed at start and 2 deck copies | Automaton | Sentinel | 88 | 9 | 1.45 | 0.90 → 1.00 | 2 |
| Salamander | 1 starting deck copy | Elemental | Arcanist | 48 | 11 | 1.25 | 2.10 | 2 |
| Moon Wolf | 1 starting deck copy | Bestial | Duelist | 54 | 7 | 0.82 | 0.85 → 1.00 | 2 |
| Oracle | Discovery | Elemental | Arcanist | 56 | 14 | 1.55 | 2.60 | 3 |
| Watcher | Discovery | Automaton | Arcanist | 94 | 12 | 1.35 | 1.00 | 3 |
| Fenrir | Discovery | Bestial | Duelist | 67 | 10 | 0.78 | 0.95 → 1.00 | 3 |

Bastion and Watcher share Automaton, while Watcher can also link with the Arcanists Salamander and Oracle. Moon Wolf and Fenrir share Bestial and Duelist. Duplicate species can form links under the same proximity rule.

### Enemies

| Species | First eligible floor | Race | Class | HP | Attack | Interval (s) | Range (cells) |
| --- | ---: | --- | --- | ---: | ---: | ---: | ---: |
| Wraith | 1 | Shadow | Arcanist | 43 | 6 | 1.25 | 1.10 |
| Executioner | 2 | Shadow | Executioner | 59 | 8 | 1.60 | 1.00 |
| Crimson Eye | 3 | Shadow | Seer | 39 | 8 | 1.40 | 2.30 |
| Bell Guardian | 10, fixed slot | Boss | Sovereign | 165 | 12 | 1.60 | 1.20 |

### Creature concept briefs

Use this outline for pre-production concepts, whether refining a prototype species or proposing a new one. A brief can leave decisions open while the team explores the concept.

| Brief field | What to capture |
| --- | --- |
| Identity and role | Working name, ally or enemy, and a sentence describing what the player should recognize. Describe the creature's combat role and what distinguishes it from a nearby roster alternative. |
| Formation and behavior | Expected starting row or preferred distance, attack behavior, and the positioning choice it creates. For a signature action, describe who it affects and what the player should see when it happens. |
| Roster and progression | Where the creature could enter an expedition and how its relative strength should read. Identify relevant race and class links for an allied concept. Record potential faction affiliations as future hooks while faction mechanics are deferred. |
| Sprite and portrait | Identify one or more recognizable traits that carry across the 64 × 64 board sprite and the card portrait. Use the silhouette, pose, equipment, or material to make the role legible. Sketch the combat pose or cue when it matters to that role. |
| Review points | Note open gameplay, balance, and art decisions. Check recognition in a dense formation on the shared board and in the offer hand alongside other creatures, with the name and cost readable. |

The prototype roster gives the first concepts a functional reference. New roster entries, availability, and numerical tuning await design review. [Current combat and synergy rules](mechanics.md#synergy-and-frontline-defense) · [Deferred synergy proposal](design-decisions.md#piece-synergy-system) · [Art direction](../art/ART_DIRECTION.md) · [Visual standards](../art/VISUAL_STANDARDS.md)

**Approved — creature direction.** Level 1 is the lowest creature tier and covers weaker early-run creatures with simpler identities and combat cues. The Game Director approved the identity and direction of the Recruta da Torre, a level 1 Human Warrior. Its formula, test values, and cost remain under evaluation. Visual reference and production statuses are tracked in the asset catalog. [Creature system](creature-system.md#nível-1-e-progressão) · [Recruta da Torre](creature-concepts/recruta-da-torre.md) · [Asset catalog](../art/ASSET_CATALOG.md)

## Encounter progression

**Implemented — prototype encounters.**

The run shuffles four authored enemy spawn cells and fills as many as the floor requires. Regular enemies are picked independently from species eligible for that floor, so duplicates can appear. The Bell Guardian occupies the first enemy slot on floor 10, with three regular enemies filling the other slots.

| Floors | Enemy count | Eligible regular enemies |
| --- | ---: | --- |
| 1 | 1 | Wraith |
| 2 | 1 | Wraith, Executioner |
| 3–5 | 2 | Wraith, Executioner, Crimson Eye |
| 6–8 | 3 | Wraith, Executioner, Crimson Eye |
| 9 | 4 | Wraith, Executioner, Crimson Eye |
| 10 | 4 including the boss | Wraith, Executioner, Crimson Eye |

On floor `F`, enemies gain `3 × (F − 1)` health and `0.45 × F` attack. That puts the Bell Guardian at **192 HP** and **16.5 normal attack** on floor 10. On every third attack, the Bell Guardian hits its primary target normally and deals **8 additional damage to each other living ally**, regardless of distance. This makes the final encounter a test of the formation's total remaining health as well as its attack output.

### Roguelike progression

**Approved — within a run.** The tower ascent brings increasing pressure and opportunities to adapt the deck and formation. Encounter compositions, card and resource rewards, and the lasting consequences of fights should vary progression decisions from one expedition to the next. Survivors and losses make the condition of the formation matter alongside the immediate result.

**Proposed.** Compare curated and variable enemy compositions, special enemies, minibosses, bosses, and events. An encounter or event can ask the player to risk health or resources for a reward that supports a build or helps recover from losses. Vary the threats and available rewards to encourage multiple strategies, and evaluate how far a run can recover from an early setback.

**Open Decision — between runs.** A fresh start preserves a common baseline. A persistent record can recognize achievements with no effect on power. Unlocks could expand future options and would require progression rules. Select whether any of these belong in the product after evaluating variety within the expedition.

## Controls and presentation

**Implemented — prototype controls and feedback.**

| Control | Feedback |
| --- | --- |
| Click a card frame or a living creature on the board | Opens the creature sheet with portrait, race, class, mark, and effective stats. |
| Click **Summon** | Places an affordable offer in the first free allied cell. The card slot shows **Summoned** afterward. |
| Click **Reroll** | Replaces the offer hand and updates the mana reserve. |
| Drag and release a living ally in preparation | Highlights the relevant formation cells and moves or swaps the ally on a valid drop. |
| Hover over an active synergy badge | Shows the activation rule and the number of currently linked allies for that tag. |
| Press **Esc** or use the sheet close button | Closes inspection. Esc also clears any pending drag. |

The preparation HUD shows the current floor, total floors, mana reserve, offers, and available actions. Combat keeps health bars, attack trails, damage flashes, active synergy counts, and live stats for the inspected creature in view. Reward and result panels show survivors and casualties. The ascent panel displays progress toward the next floor.

### Prototype presentation

The prototype uses provisional creature sprites, a fixed 2D board with diamond-shaped cells, and a dark skyline with moonlight and moving lift chains. The atlas uses 64 × 64 cells, with one column per species and one row each for idle and attack poses. Marked cards use a glow, and marked creatures have a small board indicator. Enemy health bars are red and carry a distinct marker. The logical viewport is 1920 × 1080, and the 1152 × 720 composition scales uniformly. [Asset catalog](../art/ASSET_CATALOG.md) · [Visual standards](../art/VISUAL_STANDARDS.md) · [Animation guidelines](../art/ANIMATION_GUIDELINES.md)

## Art direction

**Approved — art direction.** Specific studies and production choices retain the status described below and in the specialist documentation.

Fable Tower targets PC with a layout designed for desktop. The full board should be visible from an elevated, oblique viewpoint, with clear cell boundaries and enough separation between creatures and the HUD. The ascent through the nighttime tower has the tone of a mysterious fable. The suspended lift platform provides a shared setting across floors, with slate-gray stone, graphite-colored iron, and a subdued night-blue background. Bronze is reserved for ceremonial elements. Lighting can vary with the location, floor, or event, with changes concentrated in the background and along the platform edges. Ornamentation is also concentrated at the edges, and the playable area keeps stable contrast so creatures and combat cues stay readable.

Creatures use detailed pixel art, with a native 64 × 64 pixel canvas for each sprite and animation frame. Weaker creatures have simpler, more natural proportions. Stylization increases with a creature's strength and place in progression. Selective exaggeration draws attention to what distinguishes each creature, whether that is a weapon, its clothing, or its overall silhouette. Selective outlines reinforce silhouettes where they might blend into the board or background. Shadows use clear masses, with tonal transitions where they help distinguish materials.

Preparation offers should read as individual vertical cards. Each shows a creature portrait, name, and visible mana cost. The hand, available mana and reroll, and the action that starts combat should be easy to distinguish at a glance. The reviewed composition study places the hand at lower left with mana and reroll above it, and the primary action at lower right. Positions, dimensions, card count, illustrated creatures, and displayed values are examples. Card frames, typography, colors, ornament, and icons remain open. [Art direction](../art/ART_DIRECTION.md#escolhas-do-game-director) · [Preparation HUD study](../art/references/preparation-hud-study.png)

The viewing angle, cell proportions, sprite scale, and minimum supported resolution are still in development. Color and lighting treatments for individual floors and events also remain open, including the visual treatment of the Bell Guardian's bell. [Art direction](../art/ART_DIRECTION.md#escolhas-do-game-director)

Pre-production plans call for more than ten floors and a different final boss, with a solemn tone for that final encounter. The total floor count and the identity of the final boss remain open. [Pre-production notes](../art/ART_DIRECTION.md#pendências-de-pré-produção)

## Implementation and tuning reference

| Source | What it controls |
| --- | --- |
| [GameRules.tres](../../balance/GameRules.tres) | Economy, opening deck, board dimensions, enemy spawn cells, marks, defense, movement, and synergies |
| [AlliedCreatures.tres](../../balance/AlliedCreatures.tres) and [EnemyCreatures.tres](../../balance/EnemyCreatures.tres) | Species IDs, stats, atlas columns, enemy eligibility, floor scaling, and the Bell Guardian ability |
| [ExpeditionRun.cs](../../expedition/ExpeditionRun.cs) and [ExpeditionController.cs](../../expedition/ExpeditionController.cs) | Run state, preparation actions, reward timing, phase transitions, and deterministic seeding |
| [BoardLayout.cs](../../combat/BoardLayout.cs) and [CombatSimulation.cs](../../combat/CombatSimulation.cs) | Board bounds, formation, targeting, occupancy, attack timing, and damage |
| [main.tscn](../../main.tscn) and [scenes/](../../scenes/) | Editable visual composition, arena, HUD, summon cards, creature sheet, and result panels |
| [PrototypeBaseline.cs](../../tests/PrototypeBaseline.cs) | Integration coverage for summoning, placement, combat, progression, replay, and pointer interaction |

For a reproducible playtest, set a non-negative `ExpeditionSeed` on the main scene controller and repeat the same purchases, rerolls, placements, and reward choices. The default selects a new seed per expedition. When changing board dimensions, update the arena's authored floor tiles and review the starting marker and enemy spawn cells.

## Open design decisions

| Area | Question for the Game Director |
| --- | --- |
| Run deck and casualties | Which deck model and loss policy best support build specialization and recovery? How do rewards, upgrades, duplicates, rarity, draws, and discards work within that model? |
| Spell intervention | Which hand timing, economy, cast and targeting rules keep interaction readable and preserve formation value? |
| Synergy and requirements | When do eligibility and ongoing effects change, who benefits, and how are combined requirements expressed to the player? |
| Character abilities | Which trigger and activation patterns belong in the initial roster exploration, and when should a signature ability become a spell card? |
| Progression between expeditions | Should discovery and losses remain entirely within each run, or should completed runs contribute to a persistent record or unlocks? |
| Encounter variety and tower format | Which floors should have authored encounters, environmental effects, or distinctive enemy abilities? How many floors should the future tower have, and who should be its final boss? [Pre-production notes](../art/ART_DIRECTION.md#pendências-de-pré-produção) |
| Audio | What cues should distinguish a normal hit, a marked summon, the lift arrival, and the Bell Guardian's third attack? |
| Input and accessibility | Which controller, touch, keyboard navigation, and feedback options should the desktop mouse-first build expand to support? |
| Playtest targets | What run length, first-floor clear rate, and final-floor clear rate should guide tuning? |

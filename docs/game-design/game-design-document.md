# Fable Tower Game Design Document

Fable Tower is a single-player fantasy auto-battler played on an isometric board. In the playable prototype, the player leads a formation up ten floors, spending mana to summon allies and arranging them before each battle. Survivors carry their remaining health upward. Casualties can shrink the summon deck, so a costly victory can make the next floor harder.

See [Mechanics](mechanics.md) for detailed rules and examples, and [Design Decisions](design-decisions.md) for the choices reflected in the current prototype.

| Build reference | Playable prototype |
| --- | --- |
| Repository revision | `908937a` |
| Format | One expedition per run |
| Primary input | Mouse for cards, inspection, and placement |
| Setting | A tower at night, an ascending lift, and the Bell Guardian on the final floor |
| End conditions | Clear floor 10 with a living ally, or lose the entire formation |

## Player experience

- **Prepare, then observe.** The player commits to a formation before combat. Once the fight begins, movement and attacks resolve automatically.
- **Build around proximity.** Race and class determine which creatures can boost each other's attack. Their actual positions during combat determine whether the boost is active.
- **Protect the next floor.** A frontline ally can absorb damage more efficiently, but the formation carries wounds and losses forward. Mana, discoveries, and remaining health shape the next preparation.

## Expedition flow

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

The default board is 4 × 4. Rows 0 and 1 contain the enemy starting area. Rows 2 and 3 contain eight allied formation cells, with row 2 as the frontline. Both sides can traverse the full board during combat.

During preparation, drag a living ally to an allied cell. Dropping onto an occupied allied cell swaps the two allies. A drop outside the allied area leaves the formation in place. Summons occupy the first free allied cell, scanning the frontline before the rear row and moving from left to right within each row.

`Home` is the cell assigned during preparation. It determines frontline protection throughout the battle and the survivor's placement on the next floor. Combat movement changes the creature's current position independently.

## Summoning and economy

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

## Combat

The simulation advances in fixed steps of 1/60 second. Within each step, living allies act in formation-list order, followed by living enemies in their encounter order. A unit targets the nearest living opponent by current board distance. Equal distances favor the first eligible target in the opposing list.

Units move at 0.65 cells per second. When out of range, a unit can wait for an opponent moving into reach or search for a reachable attack position. The search uses orthogonal steps through free cells and considers where moving opponents will finish their steps. A moving unit reserves its origin and destination until it arrives. If there is no available route, it waits and reevaluates.

An attack requires an in-range target, a completed movement step, and a ready cooldown. Range uses Euclidean distance with an effective minimum of 1 cell. The interval in the roster is the time between attacks once a unit can attack. Enemies and newly summoned allies start with a random cooldown between 0.2 and 0.8 seconds. The deployed Bastion on floor 1 and allies returning to their formation on later floors start with a 0.4-second cooldown.

### Synergy and frontline defense

A living deployed ally gains **25% attack damage** while at least one other living ally within **1.5 cells** shares its race or class. The bonus applies once per creature even when several neighbors qualify or both tags match. Movement and casualties can change links during the fight. The HUD can show several active tags even when a creature receives a single damage multiplier.

An ally assigned to the frontline takes **15% less damage from normal attacks**, including after moving away from that row. Normal hit damage is the attacker's effective attack multiplied by 0.85 against a frontline ally. A creature falls at zero health. The Bell Guardian's secondary bell damage uses its own flat value.

**Formation example.** Salamander and Oracle share Elemental and Arcanist. If deployed on adjacent cells, both gain the attack bonus. An unmarked Salamander's effective attack is 13.75 while linked. Its attack returns to 11 if Oracle falls or moves out of the 1.5-cell radius and no other ally qualifies.

## Creature roster

Attack and health are base values before marks and floor scaling. Range shows the configured value and, where different, the effective minimum used in combat.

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
| Roster and progression | Where the creature could enter an expedition and how its relative strength should read. Identify relevant race and class links for an allied concept. Treat any faction interaction as a proposal under the deferred synergy design. |
| Sprite and portrait | Identify one or more recognizable traits that carry across the 64 × 64 board sprite and the card portrait. Use the silhouette, pose, equipment, or material to make the role legible. Sketch the combat pose or cue when it matters to that role. |
| Review points | Note open gameplay, balance, and art decisions. Check recognition in a dense formation on the shared board and in the offer hand alongside other creatures, with the name and cost readable. |

The prototype roster gives the first concepts a functional reference. New roster entries, availability, and numerical tuning await design review. [Current combat and synergy rules](mechanics.md#synergy-and-frontline-defense) · [Deferred synergy proposal](design-decisions.md#piece-synergy-system) · [Art direction](../art/ART_DIRECTION.md) · [Visual standards](../art/VISUAL_STANDARDS.md)

The first new concept under review is the [Recruta da Torre](creature-concepts/recruta-da-torre.md), a level 1 Human Warrior. Its proposed rules and visual study are recorded separately from the playable prototype.

## Encounter progression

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

## Controls and presentation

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

| Area | Question for a future design pass |
| --- | --- |
| Progression between expeditions | Should discovery and losses remain entirely within each run, or should completed runs contribute to a persistent record or unlocks? |
| Encounter variety | Should additional floors have authored encounters, environmental effects, or distinctive enemy abilities? |
| Audio | What cues should distinguish a normal hit, a marked summon, the lift arrival, and the Bell Guardian's third attack? |
| Input and accessibility | Which controller, touch, keyboard navigation, and feedback options should the desktop mouse-first build expand to support? |
| Playtest targets | What run length, first-floor clear rate, and final-floor clear rate should guide tuning? |

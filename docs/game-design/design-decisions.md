# Fable Tower Design Decisions

This log records choices visible in the playable prototype at revision `908937a` and explains how they affect the player. The baseline entries use `IMPLEMENTED` and cite the current behavior in code. The repository history provides no formal approval record for these entries.

| ID | Decision | Effect on the expedition | Status | Evidence |
| --- | --- | --- | --- | --- |
| 001 | Commit the formation before automatic combat. | The player decides what to summon and where to put it during preparation. Once the fight starts, inspection lets the player see how those choices play out. | `IMPLEMENTED` | [ExpeditionController.cs](../../expedition/ExpeditionController.cs), [CombatSimulation.cs](../../combat/CombatSimulation.cs) |
| 002 | Tie frontline protection to the assigned formation cell. | The player can reduce the damage a vulnerable ally takes from normal attacks by placing it on the frontline. Movement during battle leaves that protection in effect. | `IMPLEMENTED` | [BoardLayout.cs](../../combat/BoardLayout.cs), [CombatSimulation.cs](../../combat/CombatSimulation.cs) |
| 003 | The reference prototype tied synergy to shared tags and current proximity. | The Product Owner retired the rule in favor of counting distinct living species anywhere on the board. | Superseded | [Current synergy direction](synergy-system.md) |
| 004 | Draw from a reusable deck and remove species copies when allies fall. | A player can summon the same species again in a later draw. Losing a creature can reduce its future availability, and losing the last copy removes that species from the pool. | `IMPLEMENTED` | [ExpeditionRun.cs](../../expedition/ExpeditionRun.cs) |
| 005 | Carry survivors' remaining health between floors. | The outcome of a fight includes the condition of the formation. Winning with badly wounded allies can make the next preparation more difficult. | `IMPLEMENTED` | [ExpeditionRun.cs](../../expedition/ExpeditionRun.cs) |
| 006 | Offer a discovery or extra mana after a non-final victory. | Discovery expands the list of species the player can draw. Bonus mana increases the reserve for the next preparation, subject to the cap. | `IMPLEMENTED` | [ExpeditionRun.cs](../../expedition/ExpeditionRun.cs), [ExpeditionController.cs](../../expedition/ExpeditionController.cs) |
| 007 | Let the Bell Guardian deal damage across the entire formation on every third attack. | A healthy primary target can survive the normal hit while wounded allies elsewhere fall to the secondary damage. | `IMPLEMENTED` | [EnemyCreatures.tres](../../balance/EnemyCreatures.tres), [CombatSimulation.cs](../../combat/CombatSimulation.cs) |
| 008 | Some creatures have combat mana. Each basic attack that lands restores a per-creature amount; at the creature's own maximum, the next attack is its ability. | Mana starts at 0 each combat. Cancelled attacks neither gain nor spend mana. Creatures without mana, such as the Recruta, keep the hit-count trigger. | `APPROVED` (2026-12-09), amended by 016 | Game Director decision. Amendment: for the Fire Mage, mana resets at release, not at impact, and is not refunded if the projectile dissipates. See [Mago de Fogo](creature-concepts/mago-de-fogo.md). |
| 009 | Every creature has Attack and Power. Physical abilities scale with Attack; Magic abilities scale with Power. | Basic attacks use Attack. The Recruta's Golpe Certeiro becomes 1.75 × Attack (14 unchanged). Fireball is Magic. | `APPROVED` (2026-12-09) | Game Director decision. |
| 010 | The Warrior bonus multiplies Attack; the Mage bonus multiplies Power. They are separate and never overwrite each other. | Warrior stays ×1.15. Mage gives +25% Power to allied Mages with 2+ distinct Mage species. | `APPROVED` (2026-12-09) | Game Director decision. |
| 011 | Mage is a new class, distinct from Arcanist. | — | `APPROVED` (2026-12-09) | Game Director decision. |
| 012 | Remove the allies that did not go through the current creation process: Bastion, Salamander, Moon Wolf, Oracle, Watcher and Fenrir. Enemies stay. | Allies are the Recruta da Torre and the Mago de Fogo. Warrior and Mage synergies stay inactive until second species exist; the Game Director will design the next pieces. Their art is deleted. | `APPROVED` (2026-12-09) | Game Director decision. |
| 013 | For the current test phase, both the Recruta da Torre and the Mago de Fogo start on the board. | The starting formation has two allies and activates the Human synergy. | `APPROVED` (2026-12-09) | Game Director decision. |
| 014 | The Astral mark (+2 base attack) also raises physical abilities, as a consequence of decision 009. | An Astral Recruta's Golpe Certeiro deals 17.5 instead of 14. | `PROPOSED` | Pending Game Director confirmation. |
| 015 | Counting basic attacks (N = 3) triggers the Fire Mage's Fireball, without mana. | Would make the cycle three basics plus Fireball. | `DEPRECATED` (2026-12-09) | Revoked by the Game Director: the approval rested on an incorrect premise. Replaced by 016. |
| 016 | The Fire Mage's Fireball uses the combat mana of 008 (60 maximum, +15 per basic attack that lands). Four basic attacks precede it. | Cycle of four basics and the Fireball, 7.00 s. Mana resets at release and is not refunded if the projectile dissipates. | `APPROVED` (2026-12-09) | Game Director decision. Amends 008 for the Fire Mage. |
| 017 | The Fireball releases at 480 ms, flies for 300 ms and deals damage at impact at 780 ms, within the 900 ms clip. | The player sees the release before the hit. | `APPROVED` (2026-12-09) | Game Director decision (G3). |
| 018 | The Fireball targets the nearest living enemy at release. Range is 3 cells, measured at impact from the Mage's cell, even if the Mage is dead. It dissipates without damage if the target dies or leaves range before impact. | Target selection is simple and predictable. | `APPROVED` (2026-12-09) | Game Director decision. No area and no burn in v1. |
| 019 | Damage uses the Mage's effective Power at release. The Fireball occupies the 1.40 s attack interval. | Power changes after release do not alter the hit. | `APPROVED` (2026-12-09) | Game Director decision. |
| 020 | If the Mage dies before release, the charge is cancelled with no damage and no mana is spent. If it dies after release, the projectile still resolves. | Cancellation is decided at the release point. | `APPROVED` (2026-12-09) | Game Director decision (G5). |
| 021 | The basic attack stays instant, with contact at 200 ms. A cancelled basic attack gives no mana. | Basic attacks have no windup. | `APPROVED` (2026-12-09) | Game Director decision; the cancelled-basic rule is from 008. |
| 022 | Combat ends as soon as one side has no living units, without waiting for projectiles in flight. A pending Fireball then dissipates without damage. | If the Mage is the last ally and dies after release, the battle is lost even if the Fireball would have killed the last enemy. The dissipation stays visible. | `APPROVED` (2026-12-09) | Game Director decision. Limits 020 at the end of combat. |
| 023 | The Human race synergy gives +30 maximum health to each living Human ally while combat lasts, when two or more distinct Human species are present at its start. | The bonus is fixed at combat start and does not heal. At the end of combat it is removed and current health is capped at the base maximum. The value lives in `balance/synergies/race/human.tres`. | `APPROVED` (2026-12-09) | Game Director decision. Confirms the behavior already implemented. |
| 024 | The Caçador's shot replaces the Hunter's next basic attack. It does not add an attack, and the attack cadence stays the same. | The shot changes the damage, reach and target of one basic attack. | `APPROVED` (2026-12-10) | Game Director decision (D1). Replaces the "additional attack" wording in GDD 6.5. |
| 025 | The shot's reach is the Hunter's basic reach plus 2.0 cells (3.5 with a basic reach of 1.5). The target may be outside the basic reach and is the living enemy with the lowest maximum health; ties go to the lowest current health. | Target selection extends beyond the normal reach. | `APPROVED` (2026-12-10) | Game Director decision (D2, D5 and reach change). |
| 026 | At most one shot is pending. With no eligible target, it waits until one exists; shots never accumulate. | No lost shot while enemies remain; no burst of stored shots. | `APPROVED` (2026-12-10) | Game Director decision (D3). |
| 027 | Each Caçador has its own 6-second timer, starting at the beginning of combat and restarting when its shot resolves. | Timers are not shared between Caçadores. | `APPROVED` (2026-12-10) | Game Director decision (D4). |
| 028 | Two Caçadores may hit the same target. | Overkill is accepted. | `APPROVED` (2026-12-10) | Game Director decision (D5). |
| 029 | The shot shows a 300 ms aim marker over the target that starts large and shrinks to its minimum at impact. This is an exception to decision 021, valid only for this shot. | The player sees the target before the hit. Basic attacks keep no telegraph. | `APPROVED` (2026-12-10) | Game Director decision (D6). |
| 030 | If the target dies or leaves reach before impact, the shot dissipates with no damage. A Caçador's death cancels only its own pending shot. | Mirrors the Fireball dissipation rule. | `APPROVED` (2026-12-10) | Game Director decision. |
| 031 | Caçador is a class, not a race. | Terminology correction. | `APPROVED` (2026-12-10) | Game Director decision (D7). |
| 032 | The Caçador uses a single threshold of two distinct species. Tiers are postponed. | Activation at two species only. | `APPROVED` (2026-12-10) | Game Director decision (D8). |
| 033 | The shot deals 175% of the Caçador's Attack. | About +16% DPS for the test species. | `APPROVED` (2026-12-10) | Game Director decision. |
| 034 | Synergy counts update only at the next combat, for all synergies. Within combat, activation stays fixed until the result. | No 1/2 change during combat after a loss. Current implementation of existing synergies not yet verified. | `APPROVED` (2026-12-10) | Game Director decision (D9). Resolves pending item 1 of synergy-system.md. |
| 035 | Creature concepts come before implementation. | Process decision. | `APPROVED` (2026-12-10) | Game Director decision (D10). |
| 036 | Test Caçador species: Arqueiro da Torre (Bestial, rearguard) and Rastreador da Torre (Elemental, light frontline), cost 2. | Enables testing the synergy without the Human synergy interfering. | `APPROVED` (2026-12-10) | Game Director decision. Stats are test values, see creature concepts. |

## Statuses

| Status | Meaning |
| --- | --- |
| `PROPOSED` | A specific design proposal awaits a decision. |
| `APPROVED` | The Game Director's approval is recorded. |
| `IMPLEMENTED` | The referenced build implements the rule. |
| `DEPRECATED` | The rule was superseded or removed. |
| `BUG` | A verified discrepancy between expected and observed behavior. |

The [open design decisions in the GDD](game-design-document.md#open-design-decisions) capture the existing questions on encounter variety, audio, input and accessibility, playtest targets, and persistence between expeditions.

## Current work priorities

Recommended order for concept validation and creature pre-production, from highest to lowest priority. The GDD already provides a creature brief and records the preparation HUD direction. The first task is to use those references. The order guides what to tackle next and leaves design approvals to the Game Director.

| Rank | Task | Why it comes here | First step and readiness |
| ---: | --- | --- | --- |
| 1 | Develop the first creature concepts. | A small set of contrasting roles will show whether new pieces give the player a reason to change recruitment or placement. | **Ready for concept work.** Choose one frontline and one backline role to brief, using the prototype roster to identify overlaps and gaps. Describe each concept's identity, combat behavior, place in the run, and gameplay uncertainties. Use the current race and class rules as the reference. [Creature concept brief](game-design-document.md#creature-concept-briefs) |
| 2 | Review the concepts on the board and in the offer hand. | A concept should be recognizable as both a 64 × 64 sprite in a crowded formation and a portrait in the preparation HUD before it advances to production. | **After the first drafts.** Review the concepts at game scale with the Artist. Check silhouette, role recognition, overlap, and whether the portrait, name, and mana cost stay legible together. Use the preparation reference for hierarchy and leave card styling and exact composition open. [Art direction](game-design-document.md#art-direction) · [Preparation HUD study](../art/references/preparation-hud-study.png) |
| 3 | Decide how combat with no progress should be handled (TD-01). | A known non-default configuration can leave combat running indefinitely. A clear rule matters before testing creatures with unfamiliar movement, range, or damage. | **Game Director decision pending.** Agree which movement configurations are supported and whether a valid stalemate needs an automatic outcome. The architecture plan documents these as separate decisions. [TD-01 plan](../architecture/implementation-plans.md#decisões-pendentes-do-game-director) |
| 4 | Plan and run a focused prototype playtest. | A repeatable baseline makes it possible to judge whether new roles improve decisions and whether players understand what happens after they commit a formation. | **Plan now.** Choose a fixed seed and cover preparation, combat, and the transition to the next floor. Record summon and placement decisions, fight length, first-floor clears, remaining HP, and explanations of what happened. Add a creature comparison once a concept is approved and playable. [Playtest questions](game-design-document.md#open-design-decisions) · [Reproduction reference](game-design-document.md#implementation-and-tuning-reference) |
| 5 | Prioritize feedback and tuning from playtest findings. | Observed confusion and outcome changes can identify which signals or numbers matter most. | **After playtest evidence.** Start with the largest demonstrated issue, such as unclear frontline protection, combat feedback, or resource readability. Treat final HUD polish, broader audio and input work, and any tuning changes as separate decisions informed by those findings. [Legibility findings](../art/ART_DIRECTION.md#diagnóstico-de-legibilidade) |
| 6 | Revisit the expanded piece synergy system. | The proposal could deepen formation decisions once the team has reviewed the creature roles and has a baseline for comparison. | **Decision deferred.** Reopen only when the Game Director chooses to revisit it. Review the unresolved questions before selecting the experimental variant. [Piece synergy proposal](#piece-synergy-system) |
| 7 | Plan the longer tower and revisit progression between expeditions. | More encounters, a future final boss, and any persistent unlocks can be scoped from evidence about pacing and the variety the roster supports. | **Later.** Use prototype findings to discuss encounter variety, the total floor count, the final boss, and whether any progression should persist between runs. [Open design decisions](game-design-document.md#open-design-decisions) · [Pre-production notes](../art/ART_DIRECTION.md#pendências-de-pré-produção) |

## Piece synergy system

**Status** — `PROPOSED`. The Game Director deferred the design decision. The rules, values, and faction memberships below are hypotheses for a future prototype comparison.

**Historical reference** — Decision 003 granted +25% attack while another living ally of the same race or class was within 1.5 cells. The current expedition counts distinct living species and has no faction effects. [Current mechanics](mechanics.md#synergy-and-frontline-defense)

### Recommended model

Make recruitment and placement matter at different moments. Class reinforces a combat role, race expresses a shared trait, and faction rewards an opening formation. As the tower climb changes the available offers and leaves survivors wounded, the value of a piece can shift from one role to another.

| Category | Activation | Working example |
| --- | --- | --- |
| Class | A live link with allies of the same class during combat. | Two Arcanists in range give each linked member +12% normal attack damage. Three distinct Arcanist species in a member's own range raise that member's bonus to +18%. |
| Race | A live link with allies of the same race during combat. | Two linked Automatons take 8% less damage from normal attacks. |
| Faction | Two living faction members of different classes within 1.5 cells of each other at the start of battle. Each qualifying member receives the opening effect once. | A pair in the illustrative School of Magic receives a 6-point shield per member for up to 5 seconds. The shield expires or is consumed normally if the partner moves away or falls. Later proximity grants no new shield. |

- **Count class and race per recipient.** Include the piece itself and each living deployed ally with the same class or race tag within 1.5 cells of its current position, including adjacent diagonals. Count only partners in that piece's own radius, with no links through a neighbor. Preview the result during preparation and resolve local bonuses using current positions when each hit is resolved. Movement and casualties can lower a tier, and a new nearby partner can restore it.
- **Use two pieces for tier 2 and three distinct species for tier 3.** Copies contribute to tier 2 and can receive it. Count each species once toward tier 3. The highest qualifying tier replaces the lower tier. The initial tier 3 example is limited to Arcanist because it has three species in the current roster. Race and faction start with two-member effects.
- **Start with one class, one race, and up to one faction per species.** Future hybrids or dual affiliations could contribute once per distinct tag and would still need a partner for each synergy. Effects that modify different attributes can coexist. If multiple synergies modify the same attribute, test applying only the strongest.
- **Resolve defensive effects in order.** Apply the existing frontline reduction, then the racial reduction, then absorb the remaining normal damage with the temporary faction shield. For illustration, 100 normal damage becomes 78.2 before the shield when both reductions apply. The Bell Guardian's fixed secondary bell damage bypasses these protections in the example.

### Alternatives

| Model | Advantage | Trade-off |
| --- | --- | --- |
| Live class and race links with a faction opening maneuver | Preserves movement-based decisions and gives faction a distinct preparation choice. | Players learn both live and opening activation. |
| Live proximity for all three categories | All tags share one activation rule. | More effects can change at once, and faction needs a distinct benefit to justify its role in recruitment. |
| Snapshot all synergies from the starting formation | Players can predict the bonuses before committing. | Movement and casualties no longer change synergy, placing more weight on recruitment and initial placement. |

### Example formations

- **Bastion, Oracle, and Watcher.** For this example, Bastion and Oracle belong to the School of Magic. With Bastion in `(1,2)`, Oracle in `(0,3)`, and Watcher in `(1,3)`, Bastion and Watcher link as Automatons, Oracle and Watcher link as Arcanists, and Bastion and Oracle receive the faction shield. If Watcher moves out of Bastion's range but stays near Oracle, it loses the resistance and keeps the damage bonus. [Current creature roster](game-design-document.md#creature-roster)
- **Oracle, Watcher, and Salamander.** At `(0,3)`, `(1,3)`, and `(2,3)` respectively, only Watcher reaches tier 3. Moving Watcher to `(1,2)` puts all three in range of each other and commits Watcher to the frontline. The player weighs a stronger group against exposing the piece that connects it.
- **Two Bastions.** Two nearby copies activate Automaton at tier 2 from the opening roster. In the test variant, they gain resistance in place of the prototype's attack bonus. Later, Watcher can connect an injured Bastion to an Arcanist group, or losing Watcher can make a different recruit more valuable on the next floor.

### Risks and deferred decisions

- **Survival compounds across floors.** Combining resistance, frontline protection, and shielding may preserve too much HP. Losing a partner can also remove the synergy, the creature, and a copy from the deck. Track retained HP and the first casualty across two consecutive floors. Keep healing and mana generation outside the initial comparison.
- **One purchase or arrangement may dominate.** Watcher can link multiple groups, duplicate Bastions are accessible, and central clustering can simplify positioning. Compare spread and compact formations. The Bell Guardian's secondary damage ignores distance and therefore offers no particular penalty for clustering.
- **Changing tiers may be hard to read.** Preview eligible partners and the effect per piece during preparation. Indicate who benefits in combat without drawing attention to every brief transition.
- **Opening power can confound the comparison.** Two Bastions trade their current damage bonus for resistance. Check the opening encounter directly and record player decisions and comprehension alongside outcomes.

The Game Director still needs to decide whether factions should require different classes or can support a single class with its own formation rule, whether higher tiers should reward more copies or more species, whether tiers should vary by recipient or apply uniformly to the group, and whether recruitment or repositioning should carry more weight across floors.

### MVP and playtest

Compare the baseline with a variant using the current roster, Arcanist tiers 2 and 3, Automaton tier 2, and one temporary two-member faction. The variant uses the example effects in place of the generic +25% bonus. Show the category, qualifying partners, and recipients with a preparation preview. Keep equivalent scenarios fixed for available offers, enemies, marks, and starting HP.

Use three short scenarios with six players, alternating which version they see first. Start with a two-Bastion opening, follow with three Arcanists where the player can adjust positions and see a partner fall, then compare the faction pair together and apart. Ask who will benefit, what could change it, and what the player would move or recruit for the next floor.

The exploratory targets are at least four of six players predicting who benefits and explaining a lost link, and at least three of six changing a real recruitment or placement decision because of synergy. Record formation choices, retained HP, and first casualty across two floors to identify balance risks. Check diagonal reach, direct links, copies at tier 2, distinct species at tier 3, the loss and return of a link, and a faction shield granted only once. The proposal still awaits a playtest.

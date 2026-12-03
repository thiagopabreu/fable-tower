# Fable Tower Mechanics

This specification describes the playable prototype at revision `908937a` using the default scene resources. The [Game Design Document](game-design-document.md) covers the player experience, creature roster, and encounter schedule.

## Preparation and formation

Each expedition starts with 2 mana, a deployed Bastion, and a summon deck containing two Bastion copies, one Salamander, and one Moon Wolf. The default 4 × 4 board has eight allied formation cells in rows 2 and 3, with row 2 as the frontline. Both teams can move across the full board during combat.

During preparation, the player can inspect creatures and offers, summon, reroll, and drag allies between formation cells. Dropping onto an empty allied cell moves the unit there. Dropping onto an occupied allied cell swaps the two units. An invalid drop leaves the formation in place. A summon fills the first free allied cell, scanning each row from left to right and starting with the frontline.

An ally's assigned cell (`Home`) controls frontline protection and where the ally returns when the expedition reaches the next floor. Its current position changes during combat and determines attack range, targeting distance, and synergy. **Start battle** commits the formation. The player can still inspect creatures while the fight resolves automatically.

[ExpeditionController.cs](../../expedition/ExpeditionController.cs) · [ExpeditionRun.cs](../../expedition/ExpeditionRun.cs) · [BoardLayout.cs](../../combat/BoardLayout.cs) · [GameRules.tres](../../balance/GameRules.tres)

## Summon offers and marks

The deck supplies the pool of species copies. The hand shows up to three offers drawn from a shuffled copy of that pool. Repeated species can appear when the deck contains multiple copies.

| Action | Conditions | Result |
| --- | --- | --- |
| Summon | The offer is available, the player can afford it, and an allied cell is free. | Spend the listed mana, deploy the creature with its mark, and consume the offer. Its deck copy stays available for future draws. |
| Reroll | The player has at least 1 mana and the deck contains at least one copy. | Spend 1 mana and replace the entire hand with a fresh draw. An offer can repeat a species or a mark. |
| Failed purchase | The offer is unavailable, the player lacks mana, or the formation is full. | Mana, the hand, and the formation stay as they were. |
| Allied casualty | At the end of battle, a defeated ally has a matching species copy in the deck. | Remove one matching copy. Once those copies run out, further losses of that species leave the deck as it is. |

The starting species cost 2 mana per summon and discoverable species cost 3. An empty deck yields an empty hand and prevents rerolling.

Each offer independently has a 25% chance to carry a mark. If marked, it has an equal chance of receiving Vital (+12 maximum and starting health), Astral (+2 attack before combat modifiers), or Swift (attack interval × 0.85). A summoned creature keeps its mark as long as it survives.

For example, summoning Moon Wolf consumes its current offer. The opening deck's single Moon Wolf copy can appear in later draws. If a Moon Wolf falls while that copy is still in the deck, no Moon Wolf offers appear in subsequent draws for that expedition.

[ExpeditionRun.cs](../../expedition/ExpeditionRun.cs) · [GameRules.tres](../../balance/GameRules.tres) · [AlliedCreatures.tres](../../balance/AlliedCreatures.tres)

## Automatic combat

The simulation advances in steps of 1/60 second and processes allies in formation-list order, then enemies in encounter order. Each unit picks the nearest living opponent by current position. Equal distances favor the first eligible target in the opposing list.

An attack requires a target within range, a stationary attacker, and a ready cooldown. Attack range uses Euclidean distance with a minimum of one cell. Units travel at 0.65 cells per second along orthogonal steps and reserve both the origin and destination while moving. If the nearest target is outside range, a unit can wait for a moving opponent to enter range or search for a free position from which it can attack. The search considers where opponents will finish their current steps. If the unit finds no route, it waits and reevaluates.

Enemies and newly summoned allies enter combat with a random cooldown between 0.2 and 0.8 seconds. The deployed Bastion on floor 1 and allies returning to formation on later floors start with a 0.4-second cooldown.

### Synergy and frontline defense

A living deployed ally gains 25% attack damage while another living ally within 1.5 cells shares its race or class. This includes diagonally adjacent cells. Each creature gains the bonus once. The HUD can display both matching tags or several partners without increasing the multiplier.

For example, a Watcher adjacent to Bastion and Salamander can link to Bastion through Automaton and to Salamander through Arcanist. Watcher still receives a single 25% bonus. If Bastion falls, Watcher keeps the bonus as long as Salamander stays within range. If Salamander also moves out of range and no other ally qualifies, the bonus ends.

A frontline ally receives 15% less damage from normal attacks. An ally assigned to the frontline keeps that protection during movement. A rear-row ally that moves into the frontline during combat still takes normal damage at full strength.

### Bell Guardian

Every third attack by the Bell Guardian deals normal damage to its primary target and 8 fixed damage to every other living ally, regardless of distance. Frontline protection applies to the normal hit when the primary target qualifies. The secondary damage bypasses that protection. For example, a frontline ally with 8 HP falls to the secondary hit even if it is several cells away from the Bell Guardian.

[CombatSimulation.cs](../../combat/CombatSimulation.cs) · [ExpeditionRun.cs](../../expedition/ExpeditionRun.cs) · [EnemyCreatures.tres](../../balance/EnemyCreatures.tres)

## Battle resolution and ascent

The fight ends when either team has no living creatures. The run settles allied casualties before showing the result.

| Condition | Outcome |
| --- | --- |
| No ally survives, including if both teams are wiped out. | Defeat. |
| At least one ally survives and the final floor is clear. | Victory. |
| At least one ally survives and an earlier floor is clear. | Choose a reward and ascend. |

On floors 1 through 9, clearing the fight offers either a random previously undiscovered species or bonus mana. Discovery adds a single copy of Oracle, Watcher, or Fenrir to the deck. A discovery stays recorded even if its only deck copy is later lost. Once all discoveries have been made, bonus mana is the available reward.

Arrival on the next floor applies the selected reward once and grants 2 base mana. The mana reward adds 1 more, up to a total reserve of 20. A new discovery can appear in the hand drawn on arrival. Survivors return to their assigned cells with their exact remaining health and their marks. For example, a Vital Bastion that ends a fight at 24 HP begins the next floor at 24 HP and keeps its increased maximum.

[ExpeditionRun.cs](../../expedition/ExpeditionRun.cs) · [ExpeditionController.cs](../../expedition/ExpeditionController.cs)

## Verification reference

The existing integration scene covers shop and synergy behavior, formation and rerolls, floor transitions, defeat and restart, combat positioning, seeded replay, and secondary damage from the Bell Guardian. For a reproducible run, use the same non-negative `ExpeditionSeed` and repeat the same preparation actions and reward choices.

[PrototypeBaseline.cs](../../tests/PrototypeBaseline.cs) · [ExpeditionController.cs](../../expedition/ExpeditionController.cs)

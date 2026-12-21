# Chronicles turn rules prototype

Run `node tools/turns/check.cjs` from the repo. The simulator reads the canonical roster via its caller. It is independent of Unity and does not change production kits, saves or combat.

Each combatant gets one action per round. Slots 3–8 are the front ranks. Sort unused living units by current SPD descending then slot ascending. Speed changes affect remaining actions immediately. Haste adds 18, slow subtracts 20. A triple strike is one action. The HTML viewer reserves extra actions for explicit grants. None are assigned in the current roster.

Starting speed is a trial role baseline adjusted by cooldown. Cooldowns convert to ceil(seconds / 2.5) rounds, reduced by one for Sage and Oracle. Normalized HP and simplified base attack are for testing, not production tuning. Timed effects expire after affected turns. Effects like silence, delayed damage and taunt require subsequent actions to evaluate.

The 72-hero check exercises all slots and checks targeting side and value ranges. The fixed simulations are regression smoke tests, not balance or passive coverage. KITS shows independent samples; only the twelve in the illustrated formation have card art in this preview.

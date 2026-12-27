#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace MythicChronicles.Editor
{
    /// <summary>
    /// Confirms the 6v6 rules behave inside Unity's own runtime. The exhaustive
    /// comparison with the prototype is tools/turns/parity/parity.cjs.
    /// </summary>
    public static class ChroniclesTurnEngineVerification
    {
        [MenuItem("Tools/Chronicles/Test 6v6 Turn Engine")]
        public static void Run()
        {
            for (int i = 0; i < ChroniclesTurnEngine.TeamSize; i++)
            {
                Verify(new[] { 3, 4, 5, 0, 1, 2 }[i] == ChroniclesTurnEngine.SlotFor(0, i) &&
                    6 + i == ChroniclesTurnEngine.SlotFor(1, i),
                    "Saved formation rows do not map onto the 6v6 front and back rows.");
            }

            HeroKit[] kits = HeroAbilityCatalog.All;
            for (int first = 0; first < kits.Length; first++)
            {
                var ids = new List<string>();
                for (int i = 0; i < ChroniclesTurnEngine.UnitCount; i++)
                    ids.Add(kits[(first + i) % kits.Length].heroId);
                Verify(Play(new ChroniclesTurnEngine(ids, new System.Random(first).NextDouble), 40) ==
                    Play(new ChroniclesTurnEngine(ids, new System.Random(first).NextDouble), 40),
                    "The same line-up and seed gave two different battles.");
                // The same heroes with real stats against each chapter guardian, normal and raid.
                int chapter = 1 + first % 6;
                bool raid = first % 12 >= 6;
                Verify(Play(Guardian(ids, chapter, raid, first), ChroniclesTurnSetups.MaxRounds) ==
                    Play(Guardian(ids, chapter, raid, first), ChroniclesTurnSetups.MaxRounds),
                    "The same guardian battle and seed gave two different results.");
            }
            Debug.Log("[Chronicles] 6v6 turn engine is repeatable for every hero.");
        }

        private static ChroniclesTurnEngine Guardian(List<string> ids, int chapter, bool raid, int seed)
        {
            var setups = new List<TurnUnitSetup>();
            for (int i = 0; i < ids.Count; i++)
            {
                HeroDefinition hero = WorldsCatalog.FindHero(ids[i]);
                int speed = ChroniclesBattle.SpeedOf(hero);
                setups.Add(i == ChroniclesTurnEngine.SlotFor(1, 0) ?
                    ChroniclesTurnSetups.ForGuardian(new HeroDefinition("boss_chapter_" + chapter, "Guardian",
                        hero.origin, CombatRole.Warrior, Rarity.Legendary, ""), chapter,
                        raid ? 220000f : 4100.5f, 260f, 92f, 12f, 90, raid) :
                    ChroniclesTurnSetups.For(hero, 1500.5f + i * 37f, 190f, 40f, 1.2f, 1.3f, 1.2f, 20f, speed));
            }
            return new ChroniclesTurnEngine(setups, new System.Random(seed).NextDouble,
                ChroniclesTurnSetups.MaxRounds);
        }

        private static string Play(ChroniclesTurnEngine engine, int maxRounds)
        {
            var trace = new StringBuilder();
            var events = new List<TurnEvent>();
            var actedThisRound = new HashSet<int>();
            // An ultimate that defeats someone can earn one of these heroes another action.
            int encore = -1;
            var shown = new int[ChroniclesTurnEngine.UnitCount, 3];
            foreach (TurnUnit u in engine.Units)
            {
                shown[u.slot, 0] = u.hp; shown[u.slot, 1] = u.shield; shown[u.slot, 2] = u.energy;
            }
            int round = 1;
            while (!engine.Finished && engine.RoundNumber <= maxRounds)
            {
                events.Clear();
                TurnPlan plan = engine.TakeTurn(events);
                if (engine.RoundNumber != round)
                {
                    round = engine.RoundNumber;
                    actedThisRound.Clear();
                }
                Verify(actedThisRound.Add(plan.actor.slot) || plan.actor.slot == encore, "A hero acted twice in one round.");
                encore = plan.actor.Alive && !plan.actor.acted ? plan.actor.slot : -1;
                // The battle screen only sees events, so replaying them must give the true state.
                foreach (TurnEvent e in events)
                {
                    switch (e.kind)
                    {
                        case TurnEventKind.Damage: shown[e.target, 0] -= e.amount; shown[e.target, 1] -= e.blocked; break;
                        case TurnEventKind.Heal: shown[e.target, 0] += e.amount; break;
                        case TurnEventKind.Revive: shown[e.target, 0] = e.amount; break;
                        case TurnEventKind.Shield: shown[e.target, 1] += e.amount; break;
                        case TurnEventKind.Energy: shown[e.target, 2] += e.amount; break;
                    }
                }
                trace.Append(plan.actor.slot).Append(plan.kind);
                foreach (TurnUnit u in engine.Units)
                {
                    Verify(u.hp >= 0 && u.hp <= u.maxHp && u.shield >= 0 && u.shield <= u.ShieldCap &&
                        u.energy >= 0 && u.energy <= ChroniclesTurnEngine.MaxEnergy,
                        "A combat value left its range.");
                    Verify(shown[u.slot, 0] == u.hp && shown[u.slot, 1] == u.shield && shown[u.slot, 2] == u.energy,
                        "The reported events do not add up to the real battle state.");
                    trace.Append(' ').Append(u.hp).Append(' ').Append(u.shield).Append(' ').Append(u.energy);
                }
            }
            return trace.ToString();
        }

        private static void Verify(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
#endif

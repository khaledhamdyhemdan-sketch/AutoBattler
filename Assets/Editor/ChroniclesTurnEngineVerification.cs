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
                Verify(Play(ids, first) == Play(ids, first),
                    "The same line-up and seed gave two different battles.");
            }
            Debug.Log("[Chronicles] 6v6 turn engine is repeatable for every hero.");
        }

        private static string Play(List<string> ids, int seed)
        {
            var random = new System.Random(seed);
            var engine = new ChroniclesTurnEngine(ids, random.NextDouble);
            var trace = new StringBuilder();
            var actedThisRound = new HashSet<int>();
            int round = 1;
            while (!engine.Finished && engine.RoundNumber <= 40)
            {
                TurnPlan plan = engine.TakeTurn(null);
                if (engine.RoundNumber != round)
                {
                    round = engine.RoundNumber;
                    actedThisRound.Clear();
                }
                Verify(actedThisRound.Add(plan.actor.slot), "A hero acted twice in one round.");
                trace.Append(plan.actor.slot).Append(plan.kind);
                foreach (TurnUnit u in engine.Units)
                {
                    Verify(u.hp >= 0 && u.hp <= ChroniclesTurnEngine.MaxHp &&
                        u.shield >= 0 && u.shield <= ChroniclesTurnEngine.MaxShield &&
                        u.energy >= 0 && u.energy <= ChroniclesTurnEngine.MaxEnergy,
                        "A combat value left its range.");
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

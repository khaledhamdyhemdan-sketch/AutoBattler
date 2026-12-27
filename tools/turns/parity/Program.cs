using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using MythicChronicles;

// Plays the scenarios parity.cjs sends on stdin and prints every resulting state.
// Scenario: "cast <seed> <slot> <kind> <ids>" or "sim <seed> <rounds> <ids>".
internal static class Program
{
    private static readonly StringBuilder Out = new StringBuilder();

    private static void Main()
    {
        string line;
        while ((line = Console.ReadLine()) != null)
        {
            string[] p = line.Split(' ');
            var engine = new ChroniclesTurnEngine(p[p.Length - 1].Split(','), Mulberry(uint.Parse(p[1])));
            Out.Append("# ").Append(line).Append('\n');
            if (p[0] == "cast") Cast(engine, int.Parse(p[2]), Enum.Parse<TurnActionKind>(p[3], true));
            else Simulate(engine, int.Parse(p[2]));
        }
        using (Stream stdout = Console.OpenStandardOutput())
            stdout.Write(Encoding.ASCII.GetBytes(Out.ToString()));
    }

    private static void Cast(ChroniclesTurnEngine engine, int slot, TurnActionKind kind)
    {
        foreach (TurnUnit u in engine.Units) { u.hp = 50 + u.slot; u.energy = 50; }
        engine.Units[(slot + 1) % 12].hp = 0;
        foreach (TurnUnit u in engine.Units)
            if (u.slot % 2 == 1 && u.Alive)
            {
                u.shield = 10;
                engine.Grant(u, TurnStatus.Rally, 2);
                engine.Grant(u, TurnStatus.Curse, 2);
            }
        TurnPlan plan = engine.Plan(engine.Units[slot], kind);
        engine.Resolve(plan);
        Print(engine, plan);
    }

    private static void Simulate(ChroniclesTurnEngine engine, int rounds)
    {
        var events = new List<TurnEvent>();
        var order = new List<TurnUnit>();
        while (!engine.Finished && (engine.RoundNumber < rounds || engine.NextActor() != null))
        {
            int[] hp = engine.Units.Select(u => u.hp).ToArray(), shield = engine.Units.Select(u => u.shield).ToArray(),
                energy = engine.Units.Select(u => u.energy).ToArray();
            engine.FillTurnOrder(order);
            TurnUnit expected = order.FirstOrDefault();
            events.Clear();
            TurnPlan plan = engine.TakeTurn(events);
            if (expected != null && expected != plan.actor) throw new Exception("Turn order preview is wrong.");
            CheckEvents(engine, plan, events, hp, shield, energy);
            Print(engine, plan);
        }
    }

    // The screen will be drawn from events alone, so they must account for every change.
    private static void CheckEvents(ChroniclesTurnEngine engine, TurnPlan plan, List<TurnEvent> events,
        int[] hp, int[] shield, int[] energy)
    {
        foreach (TurnEvent e in events)
        {
            if (e.kind == TurnEventKind.Damage) { hp[e.target] -= e.amount; shield[e.target] -= e.blocked; }
            if (e.kind == TurnEventKind.Shield) shield[e.target] += e.amount;
            if (e.kind == TurnEventKind.Heal) hp[e.target] += e.amount;
            if (e.kind == TurnEventKind.Revive) hp[e.target] = e.amount;
            if (e.kind == TurnEventKind.Energy) energy[e.target] += e.amount;
        }
        foreach (TurnUnit u in engine.Units)
            if (u.hp != hp[u.slot] || u.shield != shield[u.slot] || u.energy != energy[u.slot])
                throw new Exception("Events do not explain the new state of slot " + u.slot);
    }

    private static void Print(ChroniclesTurnEngine engine, TurnPlan plan)
    {
        Out.Append(engine.RoundNumber).Append(' ').Append(plan.actor.slot).Append(' ')
            .Append(plan.kind.ToString().ToLowerInvariant()).Append(" >")
            .Append(string.Join(",", plan.targets.Select(t => t.slot)));
        foreach (TurnUnit u in engine.Units)
        {
            Out.Append(" | ").Append(u.hp).Append(' ').Append(u.shield).Append(' ').Append(u.energy)
                .Append(' ').Append(u.Speed).Append(' ').Append(u.readyRound);
            foreach (string name in Enum.GetNames(typeof(TurnStatus)))
            {
                int left = u.Remaining(Enum.Parse<TurnStatus>(name));
                if (left > 0) Out.Append(' ').Append(name.ToLowerInvariant()).Append(left);
            }
        }
        Out.Append('\n');
    }

    private static Func<double> Mulberry(uint a)
    {
        return () =>
        {
            unchecked
            {
                a += 0x6D2B79F5;
                uint t = (a ^ (a >> 15)) * (1 | a);
                t = (t + (t ^ (t >> 7)) * (61 | t)) ^ t;
                return (t ^ (t >> 14)) / 4294967296.0;
            }
        };
    }
}

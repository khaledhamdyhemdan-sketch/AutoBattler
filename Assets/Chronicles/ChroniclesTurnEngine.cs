using System;
using System.Collections.Generic;

namespace MythicChronicles
{
    public enum TurnActionKind { Skip, Basic, Skill, Ultimate }

    public enum TurnStatus { Burn, Stun, Stone, Silence, Slow, Haste, Curse, Rally, Taunt }

    public enum TurnEventKind { Damage, Heal, Shield, Energy, Status, Dodge, Revive, Defeat }

    /// <summary>One visible outcome, in the order it happened. source is -1 for burn ticks and round effects.</summary>
    public struct TurnEvent
    {
        public TurnEventKind kind;
        public int source, target, amount;
        public TurnStatus status;
    }

    public sealed class TurnUnit
    {
        public const int StatusCount = 9;

        public readonly int slot, team;
        public readonly bool front;
        public readonly string heroId;
        public readonly HeroKit kit;
        public readonly int baseSpeed, cooldownRounds;
        public int hp = 100, shield, energy, readyRound = 1, speedBonus;
        public bool acted, usedRevive;
        internal bool begun;
        internal readonly int[] statuses = new int[StatusCount];

        internal TurnUnit(int slot, string heroId, CombatRole role, HeroKit kit)
        {
            this.slot = slot; this.heroId = heroId; this.kit = kit;
            team = slot < ChroniclesTurnEngine.TeamSize ? 0 : 1;
            front = slot >= 3 && slot <= 8;
            double cooldown = ChroniclesTurnEngine.Exact(kit.cooldown);
            baseSpeed = RoleSpeed(role) + ChroniclesTurnEngine.Round((6 - cooldown) * 4);
            cooldownRounds = Math.Max(1, (int)Math.Ceiling(cooldown / 2.5) -
                (kit.passive == HeroPassive.Oracle || kit.passive == HeroPassive.Sage ? 1 : 0));
        }

        public bool Alive { get { return hp > 0; } }
        public int Speed { get { return baseSpeed + speedBonus; } }
        public bool Has(TurnStatus status) { return statuses[(int)status] > 0; }
        /// <summary>How many more of its own actions the unit carries this status for.</summary>
        public int Remaining(TurnStatus status) { return statuses[(int)status]; }

        private static int RoleSpeed(CombatRole role)
        {
            switch (role)
            {
                case CombatRole.Assassin: return 96;
                case CombatRole.Controller: return 85;
                case CombatRole.Mage: return 81;
                case CombatRole.Support: return 78;
                case CombatRole.Warrior: return 76;
                case CombatRole.Healer: return 74;
                default: return 62;
            }
        }
    }

    public sealed class TurnPlan
    {
        public TurnUnit actor;
        public TurnActionKind kind;
        /// <summary>Null for a basic attack or a skipped turn.</summary>
        public AbilityEffect? effect;
        public double power;
        public readonly List<TurnUnit> targets = new List<TurnUnit>();
    }

    /// <summary>
    /// 6v6 round rules, ported from tools/turns/combat.cjs. Holds no UnityEngine
    /// reference: callers resolve a turn here, then animate the returned events.
    /// The same line-up and random sequence always give the same battle, whatever
    /// the playback speed. tools/turns/parity proves it still matches the prototype.
    ///
    /// Slots 0-5 are team 0 and 6-11 team 1. The front rows meet in the middle,
    /// at 3-5 and 6-8. HP, shield and energy use the prototype's normalized scale.
    /// </summary>
    public sealed class ChroniclesTurnEngine
    {
        public const int TeamSize = 6, UnitCount = 12;
        public const int MaxHp = 100, MaxEnergy = 100, MaxShield = 55;
        private const int HasteSpeed = 18, SlowSpeed = 20, BurnDamage = 6;

        private readonly TurnUnit[] units = new TurnUnit[UnitCount];
        private readonly Func<double> random;
        private List<TurnEvent> log = new List<TurnEvent>();

        public int RoundNumber { get; private set; }
        public IList<TurnUnit> Units { get { return Array.AsReadOnly(units); } }

        /// <param name="heroIds">Twelve roster ids in engine slot order.</param>
        /// <param name="random">Returns values in [0, 1). Must be seeded for a repeatable battle.</param>
        public ChroniclesTurnEngine(IList<string> heroIds, Func<double> random)
        {
            if (heroIds == null || heroIds.Count != UnitCount)
                throw new ArgumentException("A 6v6 battle requires twelve slots.");
            if (random == null) throw new ArgumentNullException("random");
            this.random = random;
            for (int i = 0; i < UnitCount; i++)
            {
                HeroDefinition hero = WorldsCatalog.FindHero(heroIds[i]);
                HeroKit kit = HeroAbilityCatalog.For(heroIds[i]);
                if (hero == null || kit == null)
                    throw new ArgumentException("Unknown hero: " + heroIds[i]);
                units[i] = new TurnUnit(i, hero.id, hero.role, kit);
            }
            RoundNumber = 1;
            StartRound();
        }

        /// <summary>Maps a saved formation index (0-2 front, 3-5 back) to an engine slot.</summary>
        public static int SlotFor(int team, int formationIndex)
        {
            if (formationIndex < 0 || formationIndex >= TeamSize)
                throw new ArgumentOutOfRangeException("formationIndex");
            return team == 0 ? (formationIndex + 3) % TeamSize : TeamSize + formationIndex;
        }

        /// <summary>True once either team has nobody standing.</summary>
        public bool Finished { get { return !TeamAlive(0) || !TeamAlive(1); } }

        public bool TeamAlive(int team)
        {
            foreach (TurnUnit u in units) if (u.team == team && u.Alive) return true;
            return false;
        }

        /// <summary>Fastest living unit yet to act this round (ties: lowest slot), or null when the round is over.</summary>
        public TurnUnit NextActor()
        {
            TurnUnit best = null;
            foreach (TurnUnit u in units)
                if (u.Alive && !u.acted && (best == null || u.Speed > best.Speed)) best = u;
            return best;
        }

        /// <summary>Who is still to act this round at current speeds, fastest first.</summary>
        public void FillTurnOrder(List<TurnUnit> output)
        {
            output.Clear();
            foreach (TurnUnit u in units) if (u.Alive && !u.acted) output.Add(u);
            output.Sort((a, b) => a.Speed != b.Speed ? b.Speed.CompareTo(a.Speed) : a.slot.CompareTo(b.slot));
        }

        /// <summary>Plays one whole turn, opening a new round when needed. Null once the battle is finished.</summary>
        public TurnPlan TakeTurn(List<TurnEvent> events)
        {
            if (Finished) return null;
            TurnUnit actor = NextActor();
            if (actor == null)
            {
                NextRound(events);
                actor = NextActor();
            }
            actor.acted = true;
            TurnPlan plan = Plan(actor);
            Resolve(plan, events);
            return plan;
        }

        public void NextRound(List<TurnEvent> events = null)
        {
            log = events ?? new List<TurnEvent>();
            RoundNumber++;
            StartRound();
        }

        public TurnPlan Plan(TurnUnit actor, TurnActionKind? force = null)
        {
            var plan = new TurnPlan { actor = actor, power = 1 };
            plan.kind = force ?? (
                actor.Has(TurnStatus.Stun) || actor.Has(TurnStatus.Stone) ? TurnActionKind.Skip :
                actor.Has(TurnStatus.Silence) ? TurnActionKind.Basic :
                actor.energy >= MaxEnergy ? TurnActionKind.Ultimate :
                RoundNumber >= actor.readyRound ? TurnActionKind.Skill : TurnActionKind.Basic);
            if (plan.kind == TurnActionKind.Skip) return plan;

            bool ultimate = plan.kind == TurnActionKind.Ultimate;
            if (ultimate) { plan.effect = actor.kit.ultimate; plan.power = Exact(actor.kit.ultimatePower); }
            else if (plan.kind == TurnActionKind.Skill)
            { plan.effect = actor.kit.skill; plan.power = Exact(actor.kit.skillPower); }

            List<TurnUnit> allies = Living(actor.team), enemies = Living(1 - actor.team);
            List<TurnUnit> front = enemies.FindAll(u => u.front), back = enemies.FindAll(u => !u.front);
            List<TurnUnit> reach = front.Count > 0 ? front : enemies;
            TurnUnit single = enemies.Find(u => u.Has(TurnStatus.Taunt)) ??
                (reach.Count > 0 ? reach[actor.slot % reach.Count] : null);

            switch (plan.effect)
            {
                case AbilityEffect.ShieldTeam:
                    List<TurnUnit> guarded = actor.heroId == "joan" ? allies.FindAll(u => u.front) : allies;
                    plan.targets.AddRange(guarded.Count > 0 ? guarded : allies);
                    break;
                case AbilityEffect.HealTeam:
                case AbilityEffect.Rally:
                case AbilityEffect.EnergizeTeam:
                    plan.targets.AddRange(allies);
                    break;
                case AbilityEffect.HealLowest:
                    Add(plan, Lowest(allies));
                    break;
                case AbilityEffect.TauntGuard:
                    plan.targets.Add(actor);
                    break;
                case AbilityEffect.BurningWave:
                case AbilityEffect.AreaBlast:
                case AbilityEffect.Eclipse:
                    plan.targets.AddRange(enemies);
                    break;
                case AbilityEffect.Cleave:
                    plan.targets.AddRange(reach.GetRange(0, Math.Min(3, reach.Count)));
                    break;
                case AbilityEffect.Execution:
                case AbilityEffect.HuntWeakest:
                    bool dives = ultimate && back.Count > 0 &&
                        (actor.heroId == "bastet" || actor.heroId == "sunwukong");
                    Add(plan, enemies.Find(u => u.Has(TurnStatus.Taunt)) ?? Lowest(dives ? back : enemies));
                    break;
                case AbilityEffect.WeakeningCurse:
                    if (ultimate) plan.targets.AddRange(enemies);
                    else Add(plan, single);
                    break;
                default:
                    Add(plan, single);
                    break;
            }
            return plan;
        }

        /// <summary>Applies burn at the start of a turn. Resolve does this itself; call it first only to show the tick separately.</summary>
        public void BeginTurn(TurnUnit actor, List<TurnEvent> events = null)
        {
            if (events != null) log = events;
            if (actor.begun) return;
            actor.begun = true;
            if (actor.Alive && actor.Has(TurnStatus.Burn)) Damage(-1, actor, BurnDamage);
        }

        public void Resolve(TurnPlan plan, List<TurnEvent> events = null)
        {
            log = events ?? new List<TurnEvent>();
            TurnUnit actor = plan.actor;
            HeroPassive passive = actor.kit.passive;
            bool basic = plan.kind == TurnActionKind.Basic, ultimate = plan.kind == TurnActionKind.Ultimate;
            double value = plan.power * 9;
            TurnUnit stoneTarget = Lowest(Living(1 - actor.team));

            BeginTurn(actor);
            actor.begun = false;
            if (!actor.Alive) return;
            if (ultimate) actor.energy = 0;
            if (plan.kind == TurnActionKind.Skill) actor.readyRound = RoundNumber + actor.cooldownRounds;
            if (plan.kind != TurnActionKind.Skip && !ultimate)
                Energize(actor, actor, basic && passive == HeroPassive.Enchantress ? 48 : 34);

            foreach (TurnUnit target in plan.targets)
            {
                if (!target.Alive) continue;
                switch (plan.effect)
                {
                    case AbilityEffect.ShieldTeam:
                        Shield(actor, target, value);
                        break;
                    case AbilityEffect.TauntGuard:
                        Shield(actor, actor, value);
                        Apply(actor, actor, TurnStatus.Taunt, 2);
                        break;
                    case AbilityEffect.HealLowest:
                    case AbilityEffect.HealTeam:
                        Heal(actor, target, value);
                        if (passive == HeroPassive.Compassion) Shield(actor, target, 6);
                        break;
                    case AbilityEffect.EnergizeTeam:
                        Energize(actor, target, plan.power * 11);
                        if (actor.heroId == "maat") Shield(actor, target, 8);
                        break;
                    case AbilityEffect.Rally:
                        Apply(actor, target, TurnStatus.Rally, 2);
                        Energize(actor, target, plan.power * 5);
                        break;
                    default:
                        int strikes = plan.effect == AbilityEffect.TripleStrike ? 3 : 1;
                        for (int i = 0; i < strikes && target.Alive; i++)
                            Strike(plan, target, value, target == stoneTarget);
                        break;
                }
            }

            for (int i = 0; i < TurnUnit.StatusCount; i++)
                if (actor.statuses[i] > 0) actor.statuses[i]--;
            if (passive == HeroPassive.Stormborn && plan.kind == TurnActionKind.Skill)
                Apply(actor, actor, TurnStatus.Haste, 2);
            RefreshSpeed(actor);
        }

        private void Strike(TurnPlan plan, TurnUnit target, double value, bool stoneTarget)
        {
            TurnUnit actor = plan.actor;
            HeroPassive passive = actor.kit.passive, defense = target.kit.passive;
            AbilityEffect? effect = plan.effect;
            bool basic = plan.kind == TurnActionKind.Basic, ultimate = plan.kind == TurnActionKind.Ultimate;

            if ((defense == HeroPassive.Evasion || defense == HeroPassive.Trickster) && random() < .14)
            {
                Log(TurnEventKind.Dodge, actor.slot, target, 0);
                return;
            }

            // Keep this order: rounding depends on it, and parity compares exact numbers.
            value *= EffectScale(effect, ultimate, target);
            bool chilled = target.Has(TurnStatus.Slow), cursed = target.Has(TurnStatus.Curse);
            if ((passive == HeroPassive.Executioner && target.hp < 40) ||
                (passive == HeroPassive.Fury && actor.hp < 40) ||
                (passive == HeroPassive.Winterborn && chilled) ||
                (passive == HeroPassive.NightHunter && cursed) ||
                (passive == HeroPassive.DeathChill && (chilled || cursed))) value *= 1.3;
            if (passive == HeroPassive.Hunter && basic && random() < .25) value *= 1.75;
            if (TeamHas(actor.team, HeroPassive.Tactician) || TeamHas(actor.team, HeroPassive.Banner)) value *= 1.1;
            if (actor.Has(TurnStatus.Rally)) value *= 1.22;
            if (cursed) value *= 1.2;
            if (target.front && (defense == HeroPassive.Guardian || defense == HeroPassive.Knight ||
                defense == HeroPassive.Ironhide)) value *= .82;

            int dealt = Damage(actor.slot, target, value);
            if (effect == AbilityEffect.LifeDrain) Heal(actor, actor, dealt * .52);
            else if (passive == HeroPassive.Bloodthirst) Heal(actor, actor, dealt * .24);
            if (!target.Alive) return;

            if (effect == AbilityEffect.BurningWave || (basic && passive == HeroPassive.SolarFlame))
                Apply(actor, target, TurnStatus.Burn, basic ? 1 : 2);
            if (effect == AbilityEffect.StunStrike ||
                (basic && passive == HeroPassive.Thunderlord && random() < .2))
                Apply(actor, target, TurnStatus.Stun, 1);
            if (effect == AbilityEffect.FrostStrike)
            {
                Apply(actor, target, TurnStatus.Slow, 2);
                if (actor.heroId != "hel") Apply(actor, target, TurnStatus.Stun, 1);
            }
            int curseTurns = passive == HeroPassive.Sorcery ? 3 : 2;
            if (effect == AbilityEffect.WeakeningCurse)
            {
                Apply(actor, target, TurnStatus.Curse, curseTurns);
                if (actor.heroId == "medusa" && ultimate && stoneTarget)
                    Apply(actor, target, TurnStatus.Stone, 1);
            }
            if (effect == AbilityEffect.Eclipse)
            {
                switch (actor.heroId)
                {
                    case "morgana": Apply(actor, target, TurnStatus.Silence, 1); break;
                    case "apep": Energize(actor, target, -20); break;
                    case "skadi": Apply(actor, target, TurnStatus.Slow, 2); break;
                    case "anubis": Apply(actor, target, TurnStatus.Stun, 1); break;
                    case "thor":
                    case "zeus": if (random() < .33) Apply(actor, target, TurnStatus.Stun, 1); break;
                    case "nyx": Apply(actor, target, TurnStatus.Slow, 1); break;
                    default: Apply(actor, target, TurnStatus.Curse, curseTurns); break;
                }
            }
        }

        private static double EffectScale(AbilityEffect? effect, bool ultimate, TurnUnit target)
        {
            switch (effect)
            {
                case AbilityEffect.TripleStrike: return .77;
                case AbilityEffect.BurningWave: return .60;
                case AbilityEffect.AreaBlast: return .72;
                case AbilityEffect.Eclipse: return .62;
                case AbilityEffect.Cleave: return .74;
                case AbilityEffect.WeakeningCurse: return ultimate ? .60 : 1;
                case AbilityEffect.Execution: return target.hp <= 50 ? 1.3 : 1;
                default: return 1;
            }
        }

        private void StartRound()
        {
            foreach (TurnUnit u in units)
            {
                if (!u.Alive) continue;
                u.acted = false;
                if (RoundNumber == 1 && u.kit.passive == HeroPassive.Diplomat)
                    foreach (TurnUnit ally in Living(u.team)) Energize(u, ally, 18);
                if (u.kit.passive == HeroPassive.Rebirth) Heal(u, u, 6);
                if (u.kit.passive == HeroPassive.Equilibrium && RoundNumber % 2 == 0)
                    Shield(u, Lowest(Living(u.team)), 12);
            }
        }

        private int Damage(int source, TurnUnit target, double value)
        {
            int amount = Round(value), blocked = Math.Min(target.shield, amount), before = target.hp;
            target.shield -= blocked;
            target.hp = Math.Max(0, target.hp - amount + blocked);
            Log(TurnEventKind.Damage, source, target, before - target.hp);
            if (target.Alive) return before - target.hp;

            TurnUnit savior = !target.usedRevive && (target.kit.passive == HeroPassive.Phoenix ||
                target.kit.passive == HeroPassive.Colossus) ? target :
                Living(target.team).Find(u => u.kit.passive == HeroPassive.GuardianAngel && !u.usedRevive);
            if (savior != null)
            {
                savior.usedRevive = true;
                target.hp = savior.kit.passive == HeroPassive.Phoenix ? 30 : 15;
                Array.Clear(target.statuses, 0, TurnUnit.StatusCount);
                target.speedBonus = 0;
                Log(TurnEventKind.Revive, savior.slot, target, target.hp);
            }
            else
            {
                Log(TurnEventKind.Defeat, source, target, 0);
                foreach (TurnUnit u in Living(1 - target.team))
                    if (u.kit.passive == HeroPassive.Gravekeeper) Shield(u, u, 12);
            }
            return Math.Max(0, before - target.hp);
        }

        private void Heal(TurnUnit source, TurnUnit target, double value)
        {
            if (!target.Alive) return;
            int before = target.hp;
            target.hp = Math.Min(MaxHp, before +
                Round(value * (TeamHas(target.team, HeroPassive.Dawnborn) ? 1.15 : 1)));
            if (target.hp != before) Log(TurnEventKind.Heal, source.slot, target, target.hp - before);
        }

        private void Shield(TurnUnit source, TurnUnit target, double value)
        {
            int before = target.shield;
            target.shield = Math.Min(MaxShield, before + Round(value));
            if (target.shield != before) Log(TurnEventKind.Shield, source.slot, target, target.shield - before);
        }

        private void Energize(TurnUnit source, TurnUnit target, double value)
        {
            int before = target.energy;
            target.energy = Math.Min(MaxEnergy, Math.Max(0, before + Round(value)));
            if (target.energy != before) Log(TurnEventKind.Energy, source.slot, target, target.energy - before);
        }

        private void Apply(TurnUnit source, TurnUnit target, TurnStatus status, int turns)
        {
            target.statuses[(int)status] = Math.Max(turns, target.statuses[(int)status]);
            RefreshSpeed(target);
            log.Add(new TurnEvent { kind = TurnEventKind.Status, source = source.slot,
                target = target.slot, amount = turns, status = status });
        }

        private static void RefreshSpeed(TurnUnit u)
        {
            u.speedBonus = (u.Has(TurnStatus.Haste) ? HasteSpeed : 0) - (u.Has(TurnStatus.Slow) ? SlowSpeed : 0);
        }

        private void Log(TurnEventKind kind, int source, TurnUnit target, int amount)
        {
            log.Add(new TurnEvent { kind = kind, source = source, target = target.slot, amount = amount });
        }

        private List<TurnUnit> Living(int team)
        {
            var result = new List<TurnUnit>(TeamSize);
            foreach (TurnUnit u in units) if (u.team == team && u.Alive) result.Add(u);
            return result;
        }

        private bool TeamHas(int team, HeroPassive passive)
        {
            foreach (TurnUnit u in units)
                if (u.team == team && u.Alive && u.kit.passive == passive) return true;
            return false;
        }

        private static TurnUnit Lowest(List<TurnUnit> list)
        {
            TurnUnit best = null;
            foreach (TurnUnit u in list) if (best == null || u.hp < best.hp) best = u;
            return best;
        }

        private static void Add(TurnPlan plan, TurnUnit target) { if (target != null) plan.targets.Add(target); }

        // Halves round up, as in the prototype; Math.Round would send them to even.
        internal static int Round(double value) { return (int)Math.Floor(value + .5); }

        // Kits store floats. Going through decimal recovers the authored value (2.4f -> 2.4).
        internal static double Exact(float value) { return (double)(decimal)value; }
    }
}

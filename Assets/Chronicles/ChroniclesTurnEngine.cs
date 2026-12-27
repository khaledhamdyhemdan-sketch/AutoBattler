using System;
using System.Collections.Generic;

namespace MythicChronicles
{
    public enum TurnActionKind { Skip, Basic, Skill, Ultimate }

    public enum TurnStatus { Burn, Stun, Stone, Silence, Slow, Haste, Curse, Rally, Taunt, Thorns, Regen }

    public enum TurnEventKind { Damage, Heal, Shield, Energy, Status, Dodge, Revive, Defeat, Twist }

    /// <summary>One visible outcome, in the order it happened. source is -1 for burn ticks and round effects.</summary>
    public struct TurnEvent
    {
        public TurnEventKind kind;
        public int source, target, amount;
        /// <summary>Damage events only: how much the target's shield absorbed on top of amount.</summary>
        public int blocked;
        public bool critical;
        public TurnStatus status;
        /// <summary>Twist events only: a change no other event shows, such as a delayed skill.</summary>
        public HeroTwist twist;
    }

    /// <summary>
    /// Everything a unit brings into battle. The defaults are the prototype's
    /// normalized scale; ChroniclesBattle fills in levels, gear and difficulty.
    /// </summary>
    public sealed class TurnUnitSetup
    {
        public string heroId;
        public CombatRole role;
        public HeroKit kit;
        /// <summary>Null ignores elemental advantage.</summary>
        public HeroElement? element;
        public int maxHp = 100;
        /// <summary>What a basic attack deals before the target's defense.</summary>
        public double strength = 9;
        /// <summary>Share of incoming damage that gets past armor.</summary>
        public double damageTaken = 1;
        public double skillFactor = 1, ultimateFactor = 1, passiveScale = 1;
        /// <summary>Null derives speed from role and cooldown, as the prototype does.</summary>
        public int? speed;
        public int startingEnergy;
        public int firstSkillRound = 1;
        /// <summary>A guardian: no passive, its curses reach the whole team, and the skill can carry a second effect.</summary>
        public bool boss;
        public AbilityEffect? secondEffect;
        public double secondPower;
        public int energyDrain;
        /// <summary>Single-target attacks always go for this unit, as if it kept taunting. For raid bosses.</summary>
        public bool drawsAttacks;
    }

    public sealed class TurnUnit
    {
        public const int StatusCount = 11;

        public readonly int slot, team;
        public readonly bool front;
        public readonly string heroId;
        public readonly HeroKit kit;
        public readonly HeroPassive? passive;
        public readonly int baseSpeed, cooldownRounds, maxHp;
        public int hp, shield, energy, readyRound, speedBonus;
        public bool acted, usedRevive;
        internal readonly TurnUnitSetup setup;
        internal bool begun;
        internal double burnDamage;
        internal readonly int[] statuses = new int[StatusCount];

        internal TurnUnit(int slot, TurnUnitSetup setup)
        {
            this.slot = slot; this.setup = setup;
            heroId = setup.heroId; kit = setup.kit;
            if (!setup.boss) passive = kit.passive;
            maxHp = hp = Math.Max(1, setup.maxHp);
            readyRound = setup.firstSkillRound;
            energy = Math.Max(0, Math.Min(ChroniclesTurnEngine.MaxEnergy, setup.startingEnergy));
            team = slot < ChroniclesTurnEngine.TeamSize ? 0 : 1;
            front = slot >= 3 && slot <= 8;
            double cooldown = ChroniclesTurnEngine.Exact(kit.cooldown);
            baseSpeed = setup.speed ?? RoleSpeed(setup.role) + ChroniclesTurnEngine.Round((6 - cooldown) * 4);
            cooldownRounds = Math.Max(1, (int)Math.Ceiling(cooldown / 2.5) -
                (passive == HeroPassive.Oracle || passive == HeroPassive.Sage ? 1 : 0));
        }

        public bool Alive { get { return hp > 0; } }
        /// <summary>The most shield this unit can carry.</summary>
        public int ShieldCap { get { return ChroniclesTurnEngine.Round(Percent(ChroniclesTurnEngine.MaxShieldPercent)); } }
        public int Speed { get { return baseSpeed + speedBonus; } }
        public bool Has(TurnStatus status) { return statuses[(int)status] > 0; }
        /// <summary>How many more of its own actions the unit carries this status for.</summary>
        public int Remaining(TurnStatus status) { return statuses[(int)status]; }

        internal bool DrawsAttacks { get { return setup.drawsAttacks || Has(TurnStatus.Taunt); } }
        internal double Percent(double percent) { return percent * maxHp / 100; }
        internal bool Below(int percent) { return hp < Percent(percent); }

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
    /// at 3-5 and 6-8. Built from ids alone, a battle uses the prototype's normalized
    /// scale (100 HP each); built from setups, the same rules run on real stats.
    /// </summary>
    public sealed class ChroniclesTurnEngine
    {
        public const int TeamSize = 6, UnitCount = 12;
        public const int MaxEnergy = 100, MaxShieldPercent = 55;
        private const int HasteSpeed = 18, SlowSpeed = 20, RegenPercent = 8;
        private static readonly TurnStatus[] Ailments = { TurnStatus.Burn, TurnStatus.Stun, TurnStatus.Stone,
            TurnStatus.Silence, TurnStatus.Slow, TurnStatus.Curse };
        private static readonly TurnStatus[] Boons = { TurnStatus.Haste, TurnStatus.Rally, TurnStatus.Taunt,
            TurnStatus.Thorns, TurnStatus.Regen };

        private readonly TurnUnit[] units = new TurnUnit[UnitCount];
        private readonly Func<double> random;
        private readonly int maxRounds;
        private List<TurnEvent> log = new List<TurnEvent>();

        public int RoundNumber { get; private set; }
        public IList<TurnUnit> Units { get { return Array.AsReadOnly(units); } }

        /// <param name="heroIds">Twelve roster ids in engine slot order, on the normalized scale.</param>
        /// <param name="random">Returns values in [0, 1). Must be seeded for a repeatable battle.</param>
        public ChroniclesTurnEngine(IList<string> heroIds, Func<double> random)
            : this(Normalized(heroIds), random) { }

        /// <param name="setups">Twelve units in engine slot order; see SlotFor.</param>
        /// <param name="maxRounds">The battle is decided on remaining HP after this round; 0 never stops it.</param>
        public ChroniclesTurnEngine(IList<TurnUnitSetup> setups, Func<double> random, int maxRounds = 0)
        {
            if (setups == null || setups.Count != UnitCount)
                throw new ArgumentException("A 6v6 battle requires twelve slots.");
            if (random == null) throw new ArgumentNullException("random");
            this.random = random; this.maxRounds = maxRounds;
            for (int i = 0; i < UnitCount; i++)
            {
                if (setups[i] == null || setups[i].kit == null)
                    throw new ArgumentException("Slot " + i + " has no hero kit.");
                units[i] = new TurnUnit(i, setups[i]);
            }
            RoundNumber = 1;
            StartRound();
        }

        private static List<TurnUnitSetup> Normalized(IList<string> heroIds)
        {
            var setups = new List<TurnUnitSetup>();
            foreach (string id in heroIds ?? new string[0])
            {
                HeroDefinition hero = WorldsCatalog.FindHero(id);
                if (hero == null) throw new ArgumentException("Unknown hero: " + id);
                setups.Add(new TurnUnitSetup { heroId = hero.id, role = hero.role, kit = HeroAbilityCatalog.For(id) });
            }
            return setups;
        }

        /// <summary>Maps a saved formation index (0-2 front, 3-5 back) to an engine slot.</summary>
        public static int SlotFor(int team, int formationIndex)
        {
            if (formationIndex < 0 || formationIndex >= TeamSize)
                throw new ArgumentOutOfRangeException("formationIndex");
            return team == 0 ? (formationIndex + 3) % TeamSize : TeamSize + formationIndex;
        }

        /// <summary>True once either team has nobody standing, or the last allowed round is over.</summary>
        public bool Finished
        {
            get
            {
                return !TeamAlive(0) || !TeamAlive(1) ||
                    (maxRounds > 0 && RoundNumber >= maxRounds && NextActor() == null);
            }
        }

        /// <summary>Whether team 0 wins as things stand: by knockout, else by total share of HP left.</summary>
        public bool Team0Leads
        {
            get
            {
                if (!TeamAlive(0)) return false;
                if (!TeamAlive(1)) return true;
                double lead = 0;
                foreach (TurnUnit u in units) lead += (u.team == 0 ? 1.0 : -1.0) * u.hp / u.maxHp;
                return lead > 1e-9;
            }
        }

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
            output.Sort(FasterFirst);
        }

        /// <summary>The next count actors, running on into the following round at current speeds.</summary>
        public void FillUpcoming(List<TurnUnit> output, int count)
        {
            FillTurnOrder(output);
            if (output.Count < count && (maxRounds <= 0 || RoundNumber < maxRounds))
            {
                List<TurnUnit> next = Living(0);
                next.AddRange(Living(1));
                next.Sort(FasterFirst);
                output.AddRange(next);
            }
            if (output.Count > count) output.RemoveRange(count, output.Count - count);
        }

        private static int FasterFirst(TurnUnit a, TurnUnit b)
        {
            return a.Speed != b.Speed ? b.Speed.CompareTo(a.Speed) : a.slot.CompareTo(b.slot);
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

            Aim(plan);
            return plan;
        }

        private void Aim(TurnPlan plan)
        {
            TurnUnit actor = plan.actor;
            bool ultimate = plan.kind == TurnActionKind.Ultimate;
            List<TurnUnit> allies = Living(actor.team), enemies = Living(1 - actor.team);
            List<TurnUnit> front = enemies.FindAll(u => u.front), back = enemies.FindAll(u => !u.front);
            List<TurnUnit> reach = front.Count > 0 ? front : enemies;
            TurnUnit single = enemies.Find(u => u.DrawsAttacks) ??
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
                    Add(plan, enemies.Find(u => u.DrawsAttacks) ?? Lowest(dives ? back : enemies));
                    break;
                case AbilityEffect.WeakeningCurse:
                    if (ultimate || actor.setup.boss) plan.targets.AddRange(enemies);
                    else Add(plan, single);
                    break;
                default:
                    Add(plan, single);
                    break;
            }
        }

        /// <summary>Applies burn and regeneration at the start of a turn. Resolve does this itself; call it first only to show the tick separately.</summary>
        public void BeginTurn(TurnUnit actor, List<TurnEvent> events = null)
        {
            if (events != null) log = events;
            if (actor.begun) return;
            actor.begun = true;
            if (actor.Alive && actor.Has(TurnStatus.Burn)) Damage(-1, actor, actor.burnDamage);
            if (actor.Alive && actor.Has(TurnStatus.Regen)) Heal(-1, actor, actor.Percent(RegenPercent));
        }

        public void Resolve(TurnPlan plan, List<TurnEvent> events = null)
        {
            log = events ?? new List<TurnEvent>();
            TurnUnit actor = plan.actor;
            HeroPassive? passive = actor.passive;
            bool basic = plan.kind == TurnActionKind.Basic, ultimate = plan.kind == TurnActionKind.Ultimate;
            TurnUnit stoneTarget = Lowest(Living(1 - actor.team));

            BeginTurn(actor);
            actor.begun = false;
            if (!actor.Alive) return;
            if (ultimate) Energize(actor, actor, -actor.energy);
            if (plan.kind == TurnActionKind.Skill) actor.readyRound = RoundNumber + actor.cooldownRounds;
            if (plan.kind != TurnActionKind.Skip && !ultimate)
                Energize(actor, actor, basic && passive == HeroPassive.Enchantress ?
                    34 + 14 * actor.setup.passiveScale : 34);
            if (plan.kind == TurnActionKind.Skill && actor.setup.energyDrain > 0)
                foreach (TurnUnit enemy in Living(1 - actor.team)) Energize(actor, enemy, -actor.setup.energyDrain);

            struck.Clear(); dealtTotal = 0; fell = 0;
            Apply(plan, stoneTarget);
            if (plan.kind == TurnActionKind.Skill && actor.setup.secondEffect.HasValue)
            {
                var second = new TurnPlan { actor = actor, kind = plan.kind,
                    effect = actor.setup.secondEffect, power = actor.setup.secondPower };
                Aim(second);
                Apply(second, stoneTarget);
            }

            if (plan.kind == TurnActionKind.Skill) Twist(plan, actor.kit.skillTwist, actor.kit.skillTwistValue);
            else if (ultimate) Twist(plan, actor.kit.ultimateTwist, actor.kit.ultimateTwistValue);

            for (int i = 0; i < TurnUnit.StatusCount; i++)
                if (actor.statuses[i] > 0) actor.statuses[i]--;
            if (passive == HeroPassive.Stormborn && plan.kind == TurnActionKind.Skill)
                Apply(actor, actor, TurnStatus.Haste, 2);
            RefreshSpeed(actor);
        }

        private void Apply(TurnPlan plan, TurnUnit stoneTarget)
        {
            TurnUnit actor = plan.actor;
            double value = CastValue(plan);
            if (TwistOf(plan) == HeroTwist.Shatter)
                foreach (TurnUnit target in plan.targets)
                    if (target.Alive && target.team != actor.team && target.shield > 0) Damage(actor.slot, target, target.shield);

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
                        Heal(actor.slot, target, value);
                        if (actor.passive == HeroPassive.Compassion)
                            Shield(actor, target, target.Percent(6 * actor.setup.passiveScale));
                        break;
                    case AbilityEffect.EnergizeTeam:
                        Energize(actor, target, plan.power * 11);
                        if (actor.heroId == "maat") Shield(actor, target, target.Percent(8));
                        break;
                    case AbilityEffect.Rally:
                        Apply(actor, target, TurnStatus.Rally, 2);
                        Energize(actor, target, plan.power * 5);
                        break;
                    default:
                        int strikes = plan.effect == AbilityEffect.TripleStrike ? 3 : 1;
                        bool landed = false, spiked = target.Has(TurnStatus.Thorns);
                        for (int i = 0; i < strikes && target.Alive; i++)
                            landed |= Strike(plan, target, value, target == stoneTarget);
                        if (landed) struck.Add(target);
                        if (!target.Alive) fell++;
                        // Thorns wound but never kill.
                        if (landed && spiked && target.Alive)
                            Damage(target.slot, actor, Math.Min(target.setup.strength / 2 * actor.setup.damageTaken,
                                actor.hp + actor.shield - 1));
                        break;
                }
            }
        }

        // What this cast has done so far, for its twist.
        private readonly List<TurnUnit> struck = new List<TurnUnit>();
        private double dealtTotal;
        private int fell;

        private static HeroTwist TwistOf(TurnPlan plan)
        {
            return plan.kind == TurnActionKind.Skill ? plan.actor.kit.skillTwist :
                plan.kind == TurnActionKind.Ultimate ? plan.actor.kit.ultimateTwist : HeroTwist.None;
        }

        private static double CastValue(TurnPlan plan)
        {
            TurnUnitSetup setup = plan.actor.setup;
            return plan.power * setup.strength * (plan.kind == TurnActionKind.Skill ? setup.skillFactor :
                plan.kind == TurnActionKind.Ultimate ? setup.ultimateFactor : 1);
        }

        private void Twist(TurnPlan plan, HeroTwist twist, int n)
        {
            if (twist == HeroTwist.None) return;
            TurnUnit actor = plan.actor, first = plan.targets.Count > 0 ? plan.targets[0] : null;
            bool support = first != null && first.team == actor.team;
            List<TurnUnit> allies = Living(actor.team), others = allies.FindAll(u => u != actor);
            if (others.Count == 0) others = allies;
            List<TurnUnit> enemies = Living(1 - actor.team), rest = enemies.FindAll(u => u != first);
            // A cast that hurts nobody aims its extra rule at the fastest enemy.
            List<TurnUnit> foes = support ? new List<TurnUnit>() : struck.FindAll(u => u.Alive);
            if (support && enemies.Count > 0) foes.Add(Top(enemies, Fastest));
            List<TurnUnit> friends = support ? plan.targets.FindAll(u => u.Alive) : new List<TurnUnit> { actor };
            double extra = CastValue(plan) * n / 100;
            switch (twist)
            {
                case HeroTwist.Splash: Extra(actor, rest.FindAll(u => u.front == first.front), extra); break;
                case HeroTwist.Pierce: Extra(actor, rest.FindAll(u => u.slot % 3 == first.slot % 3), extra); break;
                case HeroTwist.Chain:
                    TurnUnit weakest = Lowest(rest);
                    var chained = new List<TurnUnit>();
                    if (weakest != null) { chained.Add(weakest); rest.Remove(weakest); weakest = Lowest(rest); }
                    if (weakest != null) chained.Add(weakest);
                    Extra(actor, chained, extra);
                    break;
                case HeroTwist.Backline: Extra(actor, foes.FindAll(u => !u.front), extra); break;
                case HeroTwist.Duel: Extra(actor, foes.FindAll(u => u.hp > u.Percent(50)), extra); break;
                case HeroTwist.LastStand: if (actor.Below(75)) Extra(actor, foes, extra); break;
                case HeroTwist.Finish:
                    foreach (TurnUnit u in foes) if (!u.setup.boss && u.Below(n)) Damage(actor.slot, u, u.hp + u.shield); break;
                case HeroTwist.Ignite:
                    foreach (TurnUnit u in foes) Burn(actor, u, n); break;
                case HeroTwist.Chill: Give(actor, foes, TurnStatus.Slow, n); break;
                case HeroTwist.Hex: Give(actor, foes, TurnStatus.Curse, n); break;
                case HeroTwist.Stagger: if (foes.Count > 0) Apply(actor, Top(foes, Fastest), TurnStatus.Stun, n); break;
                case HeroTwist.Mute: if (foes.Count > 0) Apply(actor, Top(foes, MostCharged), TurnStatus.Silence, n); break;
                case HeroTwist.Jam: 
                    foreach (TurnUnit u in foes)
                    {
                        u.readyRound = Math.Max(u.readyRound, RoundNumber) + n;
                        Cue(actor, u, twist);
                    }
                    break;
                case HeroTwist.Sap: foreach (TurnUnit u in foes) Energize(actor, u, -n); break;
                case HeroTwist.Siphon:
                    int stolen = 0;
                    foreach (TurnUnit u in foes) { int had = u.energy; Energize(actor, u, -n); stolen += had - u.energy; }
                    Energize(actor, Top(allies, u => -u.energy), stolen);
                    break;
                case HeroTwist.Dispel: foreach (TurnUnit u in foes) if (Strip(u, Boons)) Cue(actor, u, twist); break;
                case HeroTwist.Reap: if (fell > 0) Energize(actor, actor, n); break;
                case HeroTwist.Encore: if (fell > 0) { actor.acted = false; Cue(actor, actor, twist); } break;
                case HeroTwist.Leech: Heal(actor.slot, actor, dealtTotal * n / 100); break;
                case HeroTwist.Harvest: Heal(actor.slot, Lowest(allies), dealtTotal * n / 100); break;
                case HeroTwist.WardSelf: Shield(actor, actor, actor.Percent(n)); break;
                case HeroTwist.WardTeam: foreach (TurnUnit u in allies) Shield(actor, u, u.Percent(n)); break;
                case HeroTwist.WardWeak: TurnUnit guarded = Lowest(allies); Shield(actor, guarded, guarded.Percent(n)); break;
                case HeroTwist.MendSelf: Heal(actor.slot, actor, actor.Percent(n)); break;
                case HeroTwist.MendTeam: foreach (TurnUnit u in allies) Heal(actor.slot, u, u.Percent(n)); break;
                case HeroTwist.MendWeak: TurnUnit mended = Lowest(allies); Heal(actor.slot, mended, mended.Percent(n)); break;
                case HeroTwist.Cleanse: foreach (TurnUnit u in friends) if (Strip(u, Ailments)) Cue(actor, u, twist); break;
                case HeroTwist.Thorns: Give(actor, friends, TurnStatus.Thorns, n); break;
                case HeroTwist.Regen: Give(actor, friends, TurnStatus.Regen, n); break;
                case HeroTwist.HasteSelf: Apply(actor, actor, TurnStatus.Haste, n); break;
                case HeroTwist.HasteTeam: Give(actor, allies, TurnStatus.Haste, n); break;
                case HeroTwist.ChargeSelf: Energize(actor, actor, n); break;
                case HeroTwist.ChargeTop: Energize(actor, Top(others, MostCharged), n); break;
                case HeroTwist.ChargeTeam: foreach (TurnUnit u in allies) Energize(actor, u, n); break;
                case HeroTwist.RallySelf: Apply(actor, actor, TurnStatus.Rally, n); break;
                case HeroTwist.RallyTop: Apply(actor, Top(others, Fastest), TurnStatus.Rally, n); break;
                case HeroTwist.Rewind: 
                    foreach (TurnUnit u in allies)
                        if (u.readyRound > RoundNumber) { u.readyRound = RoundNumber; Cue(actor, u, twist); }
                    break;
                case HeroTwist.Revive: Revive(actor, n); break;
            }
        }

        private void Extra(TurnUnit actor, List<TurnUnit> targets, double value)
        { foreach (TurnUnit u in targets) Damage(actor.slot, u, value * u.setup.damageTaken); }

        private void Give(TurnUnit source, List<TurnUnit> targets, TurnStatus status, int turns)
        { foreach (TurnUnit u in targets) Apply(source, u, status, turns); }

        /// <summary>Puts a status on a unit outside a turn, for tests and set-up.</summary>
        public void Grant(TurnUnit unit, TurnStatus status, int turns) { Apply(unit, unit, status, turns); }

        private static bool Strip(TurnUnit u, TurnStatus[] statuses)
        {
            bool had = Array.Exists(statuses, u.Has);
            foreach (TurnStatus status in statuses) u.statuses[(int)status] = 0;
            RefreshSpeed(u);
            return had;
        }

        private void Cue(TurnUnit source, TurnUnit target, HeroTwist twist)
        {
            log.Add(new TurnEvent { kind = TurnEventKind.Twist, source = source.slot, target = target.slot, twist = twist });
        }

        // The first fallen ally stands again, and acts from the next round.
        private void Revive(TurnUnit actor, int percent)
        {
            TurnUnit back = Array.Find(units, u => u.team == actor.team && !u.Alive);
            if (back == null) return;
            back.hp = Math.Max(1, Round(back.Percent(percent)));
            back.acted = true;
            Array.Clear(back.statuses, 0, TurnUnit.StatusCount);
            RefreshSpeed(back);
            Log(TurnEventKind.Revive, actor.slot, back, back.hp);
        }

        private static int Fastest(TurnUnit u) { return u.Speed; }
        private static int MostCharged(TurnUnit u) { return u.energy; }

        private static TurnUnit Top(List<TurnUnit> list, Func<TurnUnit, int> score)
        {
            TurnUnit best = null;
            foreach (TurnUnit u in list) if (best == null || score(u) > score(best)) best = u;
            return best;
        }

        private void Burn(TurnUnit source, TurnUnit target, int turns)
        {
            double burn = source.setup.strength * 2 / 3;
            target.burnDamage = target.Has(TurnStatus.Burn) ? Math.Max(target.burnDamage, burn) : burn;
            Apply(source, target, TurnStatus.Burn, turns);
        }

        /// <summary>False when the target dodged.</summary>
        private bool Strike(TurnPlan plan, TurnUnit target, double value, bool stoneTarget)
        {
            TurnUnit actor = plan.actor;
            HeroPassive? passive = actor.passive, defense = target.passive;
            AbilityEffect? effect = plan.effect;
            bool basic = plan.kind == TurnActionKind.Basic, ultimate = plan.kind == TurnActionKind.Ultimate;

            if ((defense == HeroPassive.Evasion || defense == HeroPassive.Trickster) && random() < .14)
            {
                Log(TurnEventKind.Dodge, actor.slot, target, 0);
                return false;
            }

            // Keep this order: rounding depends on it, and parity compares exact numbers.
            bool critical = false;
            double bonus = actor.setup.passiveScale;
            value *= EffectScale(effect, ultimate, target);
            bool chilled = target.Has(TurnStatus.Slow), cursed = target.Has(TurnStatus.Curse);
            if ((passive == HeroPassive.Executioner && target.Below(40)) ||
                (passive == HeroPassive.Fury && actor.Below(40)) ||
                (passive == HeroPassive.Winterborn && chilled) ||
                (passive == HeroPassive.NightHunter && cursed) ||
                (passive == HeroPassive.DeathChill && (chilled || cursed))) value *= 1 + .3 * bonus;
            if (passive == HeroPassive.Hunter && basic && random() < .25)
            {
                value *= 1 + .75 * bonus;
                critical = true;
            }
            TurnUnit leader = Holder(actor.team, HeroPassive.Tactician, HeroPassive.Banner);
            if (leader != null) value *= 1 + .1 * leader.setup.passiveScale;
            if (actor.Has(TurnStatus.Rally)) value *= 1.22;
            if (cursed) value *= 1.2;
            if (target.front && (defense == HeroPassive.Guardian || defense == HeroPassive.Knight ||
                defense == HeroPassive.Ironhide)) value *= .82 - .18 * (target.setup.passiveScale - 1);
            if (actor.setup.element.HasValue && target.setup.element.HasValue)
                value *= Exact(HeroElements.DamageMultiplier(actor.setup.element.Value, target.setup.element.Value));
            value *= target.setup.damageTaken;

            int dealt = Damage(actor.slot, target, value, critical);
            dealtTotal += dealt;
            if (effect == AbilityEffect.LifeDrain) Heal(actor.slot, actor, dealt * .52);
            else if (passive == HeroPassive.Bloodthirst) Heal(actor.slot, actor, dealt * .24 * bonus);
            if (!target.Alive) return true;

            if (effect == AbilityEffect.BurningWave || (basic && passive == HeroPassive.SolarFlame))
                Burn(actor, target, basic ? 1 : 2);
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
            return true;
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
                case AbilityEffect.Execution: return target.hp <= target.Percent(50) ? 1.3 : 1;
                default: return 1;
            }
        }

        private void StartRound()
        {
            foreach (TurnUnit u in units)
            {
                if (!u.Alive) continue;
                u.acted = false;
                if (RoundNumber == 1 && u.passive == HeroPassive.Diplomat)
                    foreach (TurnUnit ally in Living(u.team)) Energize(u, ally, 18 * u.setup.passiveScale);
                if (u.passive == HeroPassive.Rebirth) Heal(u.slot, u, u.Percent(6 * u.setup.passiveScale));
                if (u.passive == HeroPassive.Equilibrium && RoundNumber % 2 == 0)
                {
                    TurnUnit weakest = Lowest(Living(u.team));
                    Shield(u, weakest, weakest.Percent(12 * u.setup.passiveScale));
                }
            }
        }

        private int Damage(int source, TurnUnit target, double value, bool critical = false)
        {
            int amount = Round(value), blocked = Math.Min(target.shield, amount), before = target.hp;
            target.shield -= blocked;
            target.hp = Math.Max(0, target.hp - amount + blocked);
            log.Add(new TurnEvent { kind = TurnEventKind.Damage, source = source, target = target.slot,
                amount = before - target.hp, blocked = blocked, critical = critical });
            if (target.Alive) return before - target.hp;

            TurnUnit savior = !target.usedRevive && (target.passive == HeroPassive.Phoenix ||
                target.passive == HeroPassive.Colossus) ? target :
                Living(target.team).Find(u => u.passive == HeroPassive.GuardianAngel && !u.usedRevive);
            if (savior != null)
            {
                savior.usedRevive = true;
                target.hp = Math.Max(1, Math.Min(target.maxHp, Round(target.Percent(
                    (savior.passive == HeroPassive.Phoenix ? 30 : 15) * savior.setup.passiveScale))));
                Array.Clear(target.statuses, 0, TurnUnit.StatusCount);
                target.speedBonus = 0;
                Log(TurnEventKind.Revive, savior.slot, target, target.hp);
            }
            else
            {
                Log(TurnEventKind.Defeat, source, target, 0);
                foreach (TurnUnit u in Living(1 - target.team))
                    if (u.passive == HeroPassive.Gravekeeper) Shield(u, u, u.Percent(12 * u.setup.passiveScale));
            }
            return Math.Max(0, before - target.hp);
        }

        private void Heal(int source, TurnUnit target, double value)
        {
            if (!target.Alive) return;
            int before = target.hp;
            TurnUnit dawn = Holder(target.team, HeroPassive.Dawnborn, HeroPassive.Dawnborn);
            target.hp = Math.Min(target.maxHp, before +
                Round(value * (dawn != null ? 1 + .15 * dawn.setup.passiveScale : 1)));
            if (target.hp != before) Log(TurnEventKind.Heal, source, target, target.hp - before);
        }

        private void Shield(TurnUnit source, TurnUnit target, double value)
        {
            int before = target.shield;
            target.shield = Math.Min(target.ShieldCap, before + Round(value));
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

        private TurnUnit Holder(int team, HeroPassive first, HeroPassive second)
        {
            foreach (TurnUnit u in units)
                if (u.team == team && u.Alive && (u.passive == first || u.passive == second)) return u;
            return null;
        }

        private static TurnUnit Lowest(List<TurnUnit> list)
        {
            TurnUnit best = null;
            foreach (TurnUnit u in list) if (best == null || (long)u.hp * best.maxHp < (long)best.hp * u.maxHp) best = u;
            return best;
        }

        private static void Add(TurnPlan plan, TurnUnit target) { if (target != null) plan.targets.Add(target); }

        // Halves round up, as in the prototype; Math.Round would send them to even.
        internal static int Round(double value) { return (int)Math.Floor(value + .5); }

        // Kits store floats. Going through decimal recovers the authored value (2.4f -> 2.4).
        internal static double Exact(float value) { return (double)(decimal)value; }
    }
}

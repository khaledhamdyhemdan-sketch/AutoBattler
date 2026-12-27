using System;
using System.Collections.Generic;

namespace MythicChronicles
{
    public enum AbilityEffect
    {
        Strike, HuntWeakest, Cleave, AreaBlast, StunStrike, FrostStrike, BurningWave,
        WeakeningCurse, LifeDrain, HealLowest, HealTeam, ShieldSelf, ShieldTeam,
        EnergizeTeam, TauntGuard, TripleStrike, Execution, Rally, Eclipse
    }

    public enum HeroPassive
    {
        Guardian, Executioner, SolarFlame, Ironhide, Fury, GuardianAngel, Bloodthirst,
        NightHunter, Evasion, Equilibrium, Tactician, Hunter, Gravekeeper, Rebirth,
        Colossus, Enchantress, Thunderlord, Sage, DeathChill, Winterborn,
        Dawnborn, Stormborn, Trickster, Compassion, Phoenix, Sorcery, Oracle,
        Knight, Diplomat, Banner
    }

    /// <summary>The one extra rule that sets each hero's skill and ultimate apart. HeroTwists describes them.</summary>
    public enum HeroTwist
    {
        None, Splash, Pierce, Chain, Backline, Duel, LastStand, Finish, Shatter,
        Ignite, Chill, Hex, Stagger, Mute, Jam, Sap, Siphon, Dispel, Reap, Encore, Leech, Harvest,
        WardSelf, WardTeam, WardWeak, MendSelf, MendTeam, MendWeak, Cleanse, Thorns, Regen,
        HasteSelf, HasteTeam, ChargeSelf, ChargeTop, ChargeTeam, RallySelf, RallyTop, Rewind, Revive
    }

    public static class HeroTwists
    {
        /// <summary>One sentence for the player.</summary>
        public static string Describe(HeroTwist twist, int n, AbilityEffect effect)
        {
            bool support = Supports(effect);
            string foe = support ? "the fastest enemy" : "enemies hit", turns = n == 1 ? "1 turn" : n + " turns";
            string friend = !support || effect == AbilityEffect.TauntGuard || effect == AbilityEffect.ShieldSelf ? "this hero" :
                effect == AbilityEffect.HealLowest ? "that ally" : "those allies";
            switch (twist)
            {
                case HeroTwist.None: return "";
                case HeroTwist.Splash: return "The rest of the target's row takes " + n + "% of the blow.";
                case HeroTwist.Pierce: return "Pierces to the enemy in line with the target for " + n + "%.";
                case HeroTwist.Chain: return "Leaps to the two weakest other enemies for " + n + "%.";
                case HeroTwist.Backline: return "Back-row enemies take " + n + "% more.";
                case HeroTwist.Duel: return "Strikes again for " + n + "% if the target still has over half its HP.";
                case HeroTwist.LastStand: return "While under 75% HP, strikes again for " + n + "%.";
                case HeroTwist.Finish: return "Defeats enemies left under " + n + "% HP. Guardians resist.";
                case HeroTwist.Shatter: return "Breaks shields before the blow lands.";
                case HeroTwist.Ignite: return "Burns " + foe + " for " + turns + ".";
                case HeroTwist.Chill: return "Slows " + foe + " for " + turns + ".";
                case HeroTwist.Hex: return "Curses " + foe + " for " + turns + ".";
                case HeroTwist.Stagger: return "Stuns " + (support ? foe : "the fastest enemy hit") + " for " + turns + ".";
                case HeroTwist.Mute: return "Silences " + (support ? foe : "the enemy hit with most energy") + " for " + turns + ".";
                case HeroTwist.Jam: return "Delays the next skill of " + foe + " by " + (n == 1 ? "1 round." : n + " rounds.");
                case HeroTwist.Sap: return "Drains " + n + " energy from " + foe + ".";
                case HeroTwist.Siphon: return "Steals " + n + " energy from " + foe + " for the ally with least.";
                case HeroTwist.Dispel: return "Strips speed, rally, taunt, thorns and regeneration from " + foe + ".";
                case HeroTwist.Reap: return "A defeat grants " + n + " energy.";
                case HeroTwist.Encore: return "A defeat grants another action this round.";
                case HeroTwist.Leech: return "Heals this hero for " + n + "% of the damage.";
                case HeroTwist.Harvest: return "Heals the weakest ally for " + n + "% of the damage.";
                case HeroTwist.WardSelf: return "Gains a shield of " + n + "% HP.";
                case HeroTwist.WardTeam: return "Shields every ally for " + n + "% HP.";
                case HeroTwist.WardWeak: return "Shields the weakest ally for " + n + "% HP.";
                case HeroTwist.MendSelf: return "Recovers " + n + "% HP.";
                case HeroTwist.MendTeam: return "Every ally recovers " + n + "% HP.";
                case HeroTwist.MendWeak: return "The weakest ally recovers " + n + "% HP.";
                case HeroTwist.Cleanse: return "Removes every ailment from " + friend + ".";
                case HeroTwist.Thorns: return "Thorns on " + friend + " wound attackers for " + turns + ".";
                case HeroTwist.Regen: return "Regeneration heals " + friend + " for " + turns + ".";
                case HeroTwist.HasteSelf: return "This hero gains speed.";
                case HeroTwist.HasteTeam: return "The whole team gains speed.";
                case HeroTwist.ChargeSelf: return "Gains " + n + " extra energy.";
                case HeroTwist.ChargeTop: return "The ally closest to an ultimate gains " + n + " energy.";
                case HeroTwist.ChargeTeam: return "Every ally gains " + n + " energy.";
                case HeroTwist.RallySelf: return "This hero strikes harder next turn.";
                case HeroTwist.RallyTop: return "The fastest ally strikes harder for " + turns + ".";
                case HeroTwist.Rewind: return "Every ally's skill is ready again.";
                case HeroTwist.Revive: return "Returns one fallen ally with " + n + "% HP.";
                default: throw new ArgumentOutOfRangeException("twist");
            }
        }

        public static bool Supports(AbilityEffect effect)
        {
            switch (effect)
            {
                case AbilityEffect.HealLowest: case AbilityEffect.HealTeam: case AbilityEffect.ShieldSelf:
                case AbilityEffect.ShieldTeam: case AbilityEffect.EnergizeTeam: case AbilityEffect.TauntGuard:
                case AbilityEffect.Rally: return true;
                default: return false;
            }
        }
    }

    public sealed class HeroKit
    {
        public readonly string heroId, basicName, skillName, ultimateName, passiveName;
        public readonly string skillDescription, ultimateDescription, passiveDescription;
        public readonly AbilityEffect skill, ultimate;
        public readonly HeroPassive passive;
        public readonly float skillPower, ultimatePower, cooldown;
        public readonly HeroTwist skillTwist, ultimateTwist;
        public readonly int skillTwistValue, ultimateTwistValue;

        public HeroKit(string heroId, string skillName, AbilityEffect skill, float skillPower,
            string ultimateName, AbilityEffect ultimate, float ultimatePower,
            string passiveName, HeroPassive passive, string skillDescription,
            string ultimateDescription, string passiveDescription, float cooldown = 6f,
            HeroTwist skillTwist = HeroTwist.None, int skillTwistValue = 0,
            HeroTwist ultimateTwist = HeroTwist.None, int ultimateTwistValue = 0)
        {
            this.heroId = heroId; this.basicName = "Basic attack"; this.skillName = skillName;
            this.skill = skill; this.skillPower = skillPower; this.ultimateName = ultimateName;
            this.ultimate = ultimate; this.ultimatePower = ultimatePower;
            this.passiveName = passiveName; this.passive = passive;
            this.skillDescription = skillDescription; this.ultimateDescription = ultimateDescription;
            this.passiveDescription = passiveDescription; this.cooldown = cooldown;
            this.skillTwist = skillTwist; this.skillTwistValue = skillTwistValue;
            this.ultimateTwist = ultimateTwist; this.ultimateTwistValue = ultimateTwistValue;
        }

        public string SkillText
        { get { return skillDescription + " " + HeroTwists.Describe(skillTwist, skillTwistValue, skill); } }
        public string UltimateText
        { get { return ultimateDescription + " " + HeroTwists.Describe(ultimateTwist, ultimateTwistValue, ultimate); } }
    }

    public static class HeroAbilityCatalog
    {
        // Generated from shared/heroes/hero-roster.json (see tools/generate-hero-data.mjs).
        public static readonly HeroKit[] All = HeroRosterData.Kits;
        private static readonly Dictionary<string, HeroKit> Index = Build();

        private static Dictionary<string, HeroKit> Build()
        {
            var byId = new Dictionary<string, HeroKit>(StringComparer.Ordinal);
            foreach (HeroKit kit in All) byId.Add(kit.heroId, kit);
            return byId;
        }
        public static HeroKit For(string heroId)
        {
            HeroKit kit;
            return heroId != null && Index.TryGetValue(heroId, out kit) ? kit : null;
        }
    }
}

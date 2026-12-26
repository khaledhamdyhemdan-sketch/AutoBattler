using System;

namespace MythicChronicles
{
    /// <summary>Turns a hero's final battle stats into what the 6v6 rules need.</summary>
    public static class ChroniclesTurnSetups
    {
        /// <summary>Rounds before a battle is decided on remaining HP.</summary>
        public const int MaxRounds = 20;

        // These keep stage difficulty and raid scores near the previous combat,
        // where basic attacks hit for three times attack and skills for less.
        private const double AttackToStrength = 1.8;
        private const float GuardianSkill = .5f;
        private const double RaidDamageTaken = 2.75;

        public static TurnUnitSetup For(HeroDefinition hero, float maxHp, float attack, float armor,
            float skillFactor, float ultimateFactor, float passiveScale, float energy, int speed)
        {
            HeroKit kit = HeroAbilityCatalog.For(hero.id);
            if (kit == null) throw new ArgumentException("No kit for hero: " + hero.id);
            return Common(hero, kit, maxHp, attack, armor, skillFactor, ultimateFactor, passiveScale, energy, speed);
        }

        /// <summary>Each chapter guardian has its own special instead of a catalog kit.</summary>
        public static TurnUnitSetup ForGuardian(HeroDefinition guardian, int chapter,
            float maxHp, float attack, float armor, float energy, int speed, bool raid)
        {
            string special;
            AbilityEffect effect;
            float power;
            AbilityEffect? second = null;
            double secondPower = 0;
            int drain = 0;
            switch (chapter)
            {
                case 1: special = "ERASED NAMES"; effect = AbilityEffect.WeakeningCurse; power = 2.2f; break;
                case 2:
                    special = "BROKEN PROPHECY"; effect = AbilityEffect.StunStrike; power = 2f; drain = 32; break;
                case 3:
                    special = "ROOTS OF WINTER"; effect = AbilityEffect.ShieldTeam; power = 3f;
                    second = AbilityEffect.FrostStrike; secondPower = 1.8; break;
                case 4: special = "MIRROR FLAME"; effect = AbilityEffect.BurningWave; power = 2.5f; break;
                case 5:
                    special = "HOLLOW OATH"; effect = AbilityEffect.TauntGuard; power = 2.5f;
                    second = AbilityEffect.TripleStrike; secondPower = 1.6; break;
                default:
                    special = "UNWRITTEN FATE"; effect = AbilityEffect.Eclipse; power = 3f;
                    second = AbilityEffect.EnergizeTeam; secondPower = 1.5; break;
            }
            // Cooldown 5 is every second round. The passive is ignored for guardians.
            var kit = new HeroKit(guardian.id, special, effect, power, "GUARDIAN'S WRATH", AbilityEffect.Strike, 3f,
                "", HeroPassive.Guardian, "", "", "", 5f);
            TurnUnitSetup setup = Common(guardian, kit, maxHp, attack, armor, GuardianSkill, 1f, 1f, energy, speed);
            setup.boss = true; setup.firstSkillRound = 2;
            if (raid)
            {
                setup.drawsAttacks = true;
                setup.damageTaken *= RaidDamageTaken;
            }
            setup.secondEffect = second; setup.secondPower = secondPower; setup.energyDrain = drain;
            return setup;
        }

        private static TurnUnitSetup Common(HeroDefinition hero, HeroKit kit, float maxHp, float attack, float armor,
            float skillFactor, float ultimateFactor, float passiveScale, float energy, int speed)
        {
            return new TurnUnitSetup
            {
                heroId = hero.id, role = hero.role, kit = kit, element = hero.element,
                maxHp = (int)Math.Min(1e9, Math.Round((double)maxHp)),
                strength = attack * AttackToStrength,
                damageTaken = 100.0 / (100.0 + Math.Max(0f, armor)),
                skillFactor = skillFactor, ultimateFactor = ultimateFactor, passiveScale = passiveScale,
                startingEnergy = (int)Math.Round((double)energy), speed = speed
            };
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace MythicChronicles
{
    /// <summary>How a cast crosses the field from the hero to each target.</summary>
    public enum EffectPath
    {
        Rays, Tide, Bolt, Volley, Lance, Slash, Fangs, Serpent, Vortex, Souls,
        Frost, Petals, Feathers, Comets, Crescent, Flame, Runes, Chains, Notes, Quake
    }

    /// <summary>The emblem drawn around the caster and stamped on whoever is hit.</summary>
    public enum EffectMotif
    {
        Wings, Sun, Talons, Fangs, Moon, Coil, Lotus, Portal, Spear, Shield,
        Bolt, Hammer, Eye, Clock, Scales, Stars
    }

    public sealed class HeroEffectStyle
    {
        public Color main, accent;
        public EffectPath skillPath, ultimatePath;
        public EffectMotif skillMotif, ultimateMotif;
        public int skillCount, ultimateCount;

        public EffectPath Path(bool ultimate) { return ultimate ? ultimatePath : skillPath; }
        public EffectMotif Motif(bool ultimate) { return ultimate ? ultimateMotif : skillMotif; }
        public int Count(bool ultimate) { return ultimate ? ultimateCount : skillCount; }
    }

    /// <summary>
    /// One look per hero: two colors, then path, motif and motif count for the skill
    /// and for the ultimate. Presentation only; the rules live in HeroAbilityCatalog.
    /// </summary>
    public static class HeroEffectCatalog
    {
        private const string Table = @"
horus 55D8FF FFD36B Feathers Talons 3 Slash Wings 6
anubis B46BFF FFCB5C Chains Scales 2 Souls Portal 3
ra FFB52E FF5A1F Flame Sun 6 Rays Sun 12
sobek 2FD3A6 B8F06A Tide Shield 3 Fangs Fangs 6
set FF5A2B FFC26B Slash Talons 2 Vortex Coil 3
isis 45E6D0 FFE08A Petals Lotus 4 Feathers Wings 7
sekhmet FF3B3B FFB14A Slash Talons 3 Fangs Fangs 4
nephthys 8C7BFF C9D4FF Vortex Moon 2 Souls Stars 5
bastet 6CF09A F4E27A Slash Talons 4 Crescent Moon 3
maat F6D77A 7FE3C0 Feathers Scales 2 Runes Scales 4
athena FFE39A 7FB7FF Lance Spear 1 Runes Shield 6
artemis C8F5FF 7FE0A0 Volley Spear 1 Volley Moon 5
hades A95CFF 5CFFB0 Souls Coil 2 Chains Portal 4
persephone FF86C0 86F09A Petals Lotus 5 Petals Lotus 8
heracles FFA23A FF5A3A Quake Fangs 2 Quake Sun 8
freyja FFB3E0 FFE39A Petals Stars 4 Feathers Wings 5
thor 7FC4FF FFF3A8 Bolt Hammer 1 Bolt Hammer 3
odin 9FC4FF FFD873 Feathers Wings 3 Runes Stars 2
hel 6FF0FF B9A0FF Frost Moon 1 Souls Fangs 5
skadi A6EEFF FFFFFF Frost Spear 1 Frost Stars 6
amaterasu FF9A6B FFE8A0 Rays Coil 2 Rays Sun 10
susanoo 5CF0D0 9FB4FF Slash Talons 2 Vortex Coil 4
sunwukong FFC83A FF6A2A Comets Coil 1 Lance Spear 6
guanyin FFF0C8 8CE8FF Petals Lotus 3 Rays Lotus 9
nezha FF6A2A FF9AC0 Flame Sun 2 Flame Lotus 7
morgana C45CFF 6CFFB4 Vortex Coil 2 Crescent Moon 4
merlin 6FA8FF E9C8FF Runes Stars 3 Runes Clock 12
arthur 8CC8FF FFE08A Lance Shield 3 Rays Spear 5
cleopatra 3FE0E0 FFD060 Serpent Spear 2 Serpent Scales 3
joan FFF0B0 FF7A5A Rays Shield 2 Lance Sun 7
amun FFD45C 5CA8FF Runes Moon 1 Rays Sun 9
apep B04CFF FF5C8A Serpent Fangs 2 Serpent Coil 5
zeus FFF08A 6FB8FF Bolt Bolt 1 Bolt Bolt 5
nyx 7A6CFF F0A8FF Crescent Moon 2 Comets Stars 8
baldr FFF6C0 A8E8FF Rays Sun 4 Rays Shield 5
fenrir 9AB0D0 FF4A5A Slash Talons 2 Fangs Fangs 8
izanagi F6F0FF 8CC0FF Runes Shield 4 Lance Portal 2
izanami D04C8C 6C4CC0 Souls Moon 2 Chains Portal 5
nuwa 6CF0C8 FFB45C Comets Lotus 4 Comets Stars 5
hundun FF5C3A 6C5CA8 Quake Fangs 3 Vortex Coil 4
apollo FFD04A FFF6C8 Volley Spear 1 Rays Sun 8
poseidon 3FA8FF 7CF4F0 Tide Shield 3 Tide Spear 3
medusa 6CF07A D8F06A Serpent Eye 1 Rays Eye 3
heimdall FFD86B 7CE8FF Notes Sun 3 Lance Portal 6
loki 5CF07A FF7A3A Flame Coil 2 Flame Fangs 3
eir 8CFFD8 D0F8FF Runes Stars 3 Petals Lotus 6
tsukuyomi C0D0FF 6C8CFF Crescent Moon 1 Tide Moon 4
raijin B07CFF FFF08A Bolt Bolt 2 Bolt Bolt 4
tamamo FF7AB4 7AB4FF Flame Coil 3 Comets Coil 9
inari FF7A3A FFE8A0 Petals Lotus 4 Runes Portal 7
benzaiten 7CD8FF FFB4E0 Notes Moon 2 Tide Coil 3
hachiman FF8A4A FFF0D0 Lance Shield 2 Volley Spear 5
erlangshen C8E0FF FFC04A Rays Eye 1 Lance Spear 3
zhongkui FF4A3A FFE05C Runes Shield 4 Flame Talons 4
change E8ECFF 9CF0E0 Rays Moon 1 Frost Portal 3
fuxi 8CF0B0 F8F0D0 Runes Clock 8 Runes Stars 4
houyi FF9A3A FFF0A0 Volley Spear 1 Comets Sun 9
ladyofthelake 9CE4FF F4F8FF Tide Coil 2 Lance Spear 1
babayaga A8F05C B08CFF Souls Fangs 5 Vortex Moon 2
lancelot A8D0FF FFFFFF Slash Talons 1 Lance Spear 2
scheherazade C88CFF FFD88C Notes Stars 3 Comets Stars 9
robinhood 7CE05C F0E08C Volley Spear 2 Volley Spear 7
sinbad 5CC8F0 FFC86C Slash Talons 1 Feathers Wings 4
guinevere FFC0D8 A8F0C0 Petals Lotus 3 Rays Shield 7
alexander FFD070 FF6A4A Lance Spear 3 Volley Spear 6
hannibal A07CD8 F0A05C Quake Moon 3 Quake Fangs 7
leonidas FF5A3A FFD08A Lance Shield 3 Lance Shield 8
musashi E8F4FF FF6C7C Slash Talons 2 Slash Talons 5
saladin 5CD8A8 FFE8A8 Crescent Wings 2 Crescent Shield 5
boudica FF9A4A 6CC85C Quake Sun 4 Flame Talons 3
chingshih 5CB0D8 FF9A5C Slash Talons 1 Comets Bolt 6
hypatia 9CC0FF FFF0B8 Comets Clock 6 Runes Stars 7";

        private static Dictionary<string, HeroEffectStyle> styles;

        public static int Count { get { Load(); return styles.Count; } }
        public static bool Has(string heroId) { Load(); return heroId != null && styles.ContainsKey(heroId); }

        /// <summary>Heroes outside the table (chapter guardians) take their look from the element.</summary>
        public static HeroEffectStyle For(string heroId, HeroElement element)
        {
            Load();
            HeroEffectStyle style;
            if (heroId != null && styles.TryGetValue(heroId, out style)) return style;
            string row;
            switch (element)
            {
                case HeroElement.Fire: row = "x FF6A2A FFD070 Flame Fangs 4 Flame Sun 8"; break;
                case HeroElement.Water: row = "x 3FA8FF A8F4FF Tide Coil 3 Tide Coil 5"; break;
                case HeroElement.Nature: row = "x 6CE07A E8F08A Serpent Fangs 3 Quake Fangs 6"; break;
                case HeroElement.Wind: row = "x 7CE8E0 E8F8FF Vortex Coil 3 Bolt Bolt 5"; break;
                case HeroElement.Light: row = "x FFE08A FFFFFF Rays Sun 5 Rays Sun 10"; break;
                default: row = "x A05CFF FF6CA8 Souls Portal 2 Vortex Portal 4"; break;
            }
            return Parse(row.Split(' '));
        }

        private static void Load()
        {
            if (styles != null) return;
            var loaded = new Dictionary<string, HeroEffectStyle>(StringComparer.Ordinal);
            foreach (string line in Table.Split('\n'))
            {
                string row = line.Trim();
                if (row.Length == 0) continue;
                string[] cells = row.Split(' ');
                loaded.Add(cells[0], Parse(cells));
            }
            styles = loaded;
        }

        private static HeroEffectStyle Parse(string[] c)
        {
            return new HeroEffectStyle
            {
                main = Hex(c[1]), accent = Hex(c[2]),
                skillPath = (EffectPath)Enum.Parse(typeof(EffectPath), c[3]),
                skillMotif = (EffectMotif)Enum.Parse(typeof(EffectMotif), c[4]),
                skillCount = int.Parse(c[5], CultureInfo.InvariantCulture),
                ultimatePath = (EffectPath)Enum.Parse(typeof(EffectPath), c[6]),
                ultimateMotif = (EffectMotif)Enum.Parse(typeof(EffectMotif), c[7]),
                ultimateCount = int.Parse(c[8], CultureInfo.InvariantCulture)
            };
        }

        private static Color Hex(string hex)
        {
            int v = int.Parse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return new Color((v >> 16 & 255) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f, 1f);
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using GUI = MythicChronicles.ComicGui;

namespace MythicChronicles
{
    // The screens players see most: home, campaign map, heroes, team and summoning.
    public sealed partial class ChroniclesGame
    {
        private const float CardLean = 15f;

        private static GUIStyle Styled(GUIStyle from, int size, TextAnchor anchor, Color color, bool wrap = false)
        {
            var style = new GUIStyle(from) { fontSize = size, alignment = anchor, wordWrap = wrap, padding = new RectOffset(0, 0, 0, 0) };
            style.normal.textColor = color;
            return style;
        }

        private static void HeroCard(Rect r, HeroDefinition hero, string left, string right, bool lit, float dim, float lean = CardLean, bool animated = false)
        {
            GUI.Card(r, lean, ChroniclesHeroPortrait.Picture(hero.id, animated), RarityFrameColor(hero.rarity), hero.name, left, right, lit, dim);
        }

        // ---- Home

        private void Home()
        {
            // The boss in the painted sky breathes and drops embers.
            Rect boss = GUI.OnScene(new Rect(140, 0, 260, 270));
            OrnateGuiSkin.PulseGlow(boss, new Color(1f, .18f, .12f, .4f), 1.3f);
            OrnateGuiSkin.PulseGlow(GUI.OnScene(new Rect(244, 100, 22, 14)), new Color(1f, .08f, .08f, .8f), 3.2f);
            OrnateGuiSkin.PulseGlow(GUI.OnScene(new Rect(270, 100, 22, 14)), new Color(1f, .08f, .08f, .8f), 3.2f);
            OrnateGuiSkin.Embers(new Rect(0, 0, 540, 430), 14, .03f, new Color(1f, .3f, .18f, .55f));

            // The doors are buildings in the painting, each with a leaning name plate.
            bool open = progress.Data.lastClearedStage >= 10;
            if (SceneDoor(new Rect(100, 170, 110, 135), 142f, "ARENA", !open))
            { inArenaTraining = false; page = Page.ArenaTraining; }
            if (SceneDoor(new Rect(90, 370, 180, 180), 182f, "ELITE DARK", false))
            {
                inTower = false; activeTrialMode = TrialMode.Normal;
                chapterScroll = Vector2.zero; page = Page.Trials;
            }
            if (SceneDoor(new Rect(415, 190, 120, 150), 440f, "LABYRINTH", !open))
            { inLabyrinth = false; page = Page.Labyrinth; }
            if (SceneDoor(new Rect(415, 395, 120, 170), 440f, "TOWERS", !open))
            { inTower = false; chapterScroll = Vector2.zero; page = Page.Towers; }
            // The first-time guide sits over this door until it is finished.
            if (progress.Data.tutorialCompleted && SceneDoor(new Rect(210, 70, 130, 170), 275f, "WORLD BOSS", !open))
            { inRaid = false; page = Page.Raid; }
            // The rest hangs from the bottom of the screen.
            float low = GUI.Extra;
            bool gift = progress.CanClaimDailyLogin();
            if (GUI.Button(new Rect(392, low + 592, 128, 40), gift ? "FREE GIFT!" : "DAILY GIFT", gift ? giftButton : OrnateGuiSkin.ButtonStyle(false)))
                page = Page.Login;

            // The current team, ready to go.
            GUI.Label(new Rect(22, low + 612, 300, 24), "YOUR TEAM", Styled(tiny, 17, TextAnchor.MiddleLeft, GUI.Gold));
            for (int i = 0; i < PlayerProgressService.TeamSize; i++)
            {
                var slot = new Rect(16f + i * 83f, low + 640f, 94f, 122f);
                HeroDefinition hero = i < progress.Data.selectedTeam.Count ? WorldsCatalog.FindHero(progress.Data.selectedTeam[i]) : null;
                if (hero == null) GUI.Card(slot, 11f, null, new Color(.3f, .4f, .7f), "+", null, null, false, .3f);
                else
                {
                    OwnedHero owned = progress.FindOwnedHero(hero.id);
                    HeroCard(slot, hero, "LV " + (owned != null ? owned.level : 1), null, false, 0f, 11f);
                }
                if (GUI.Button(slot, "", GUIStyle.none)) page = Page.Formation;
            }

            ChapterDefinition chapter = WorldsCatalog.Chapters[Mathf.Clamp(progress.Data.lastClearedStage / 10, 0, WorldsCatalog.Chapters.Length - 1)];
            if (GUI.Button(new Rect(24, low + 776, 492, 82), "", bigButton)) OpenStory();
            GUI.Label(new Rect(40, low + 782, 460, 44), "BATTLE", Styled(heading, 34, TextAnchor.MiddleCenter, Color.white));
            GUI.Label(new Rect(40, low + 824, 460, 26), "STORY " + progress.Data.lastClearedStage + "/60  •  " + chapter.title,
                Styled(tiny, 15, TextAnchor.MiddleCenter, new Color(1f, .93f, .75f)));

            OrnateGuiSkin.Bar(new Rect(GUI.Screen.x, low + 874, GUI.Screen.width, GUI.Screen.yMax - low - 868f));
            string[] names = { "HOME", "HEROES", "STORY", "SUMMON", "EVENTS", "MORE" };
            for (int i = 0; i < names.Length; i++)
            {
                var tab = new Rect(6f + i * 88f, low + 878f, 88f, 78f);
                bool here = i == 0;
                Color color = here ? GUI.Gold : new Color(.72f, .84f, 1f);
                NavIcon(i, new Vector2(tab.center.x, tab.y + 29f), color);
                GUI.Label(new Rect(tab.x, tab.y + 53f, tab.width, 18f), names[i], Styled(tiny, 13, TextAnchor.MiddleCenter, color));
                if (!GUI.Button(tab, "", GUIStyle.none)) continue;
                switch (i)
                {
                    case 1: page = Page.Heroes; break;
                    case 2: OpenStory(); break;
                    case 3: page = Page.Summon; break;
                    case 4: page = Page.Events; break;
                    case 5: page = Page.More; break;
                }
            }
        }

        private void OpenStory()
        {
            inTower = inRaid = inLabyrinth = inArenaTraining = false;
            activeTrialMode = TrialMode.Normal;
            chapterScroll = StoryMapScroll();
            page = Page.Chapters;
        }

        // hotspot is measured on the painting; x is where its plate is centred.
        private bool SceneDoor(Rect hotspot, float x, string label, bool locked)
        {
            Rect area = GUI.OnScene(hotspot);
            float y = Mathf.Clamp(area.yMax - 22f, 182f, 540f + GUI.Extra);
            var plate = new Rect(Mathf.Clamp(GUI.OnScene(new Rect(x - 70f, 0, 140, 1)).x, 8f, 392f), y, 140f, locked ? 46f : 32f);
            GUI.enabled = GUI.enabled && !locked;
            GUI.Box(plate, "", OrnateGuiSkin.ButtonStyle(!locked));
            GUI.Label(new Rect(plate.x + 4f, plate.y, 132f, 32f), label, Styled(tiny, 16, TextAnchor.MiddleCenter, new Color(1f, .93f, .72f)));
            if (locked) GUI.Label(new Rect(plate.x + 4f, plate.y + 26f, 128f, 16f), "CLEAR STORY 10", Styled(tiny, 11, TextAnchor.MiddleCenter, new Color(.9f, .92f, 1f)));
            bool tapped = GUI.Button(Rect.MinMaxRect(Mathf.Min(area.xMin, plate.xMin), Mathf.Min(area.yMin, plate.yMin),
                Mathf.Max(area.xMax, plate.xMax), Mathf.Max(area.yMax, plate.yMax)), "", GUIStyle.none);
            GUI.enabled = !SplashUp;
            return tapped && !locked;
        }

        private static void NavIcon(int icon, Vector2 c, Color color)
        {
            ComicCanvas g = GUI.Canvas;
            if (g == null) return;
            switch (icon)
            {
                case 0:
                    g.Polygon(new[] { c + new Vector2(0, -17), c + new Vector2(19, 0), c + new Vector2(-19, 0) }, color);
                    g.Box(c.x - 12f, c.y, 24f, 14f, color);
                    g.Box(c.x - 4f, c.y + 4f, 8f, 10f, GUI.Night);
                    break;
                case 1:
                    g.Disc(c + new Vector2(0, -8), 8f, color, color);
                    g.Polygon(new[] { c + new Vector2(-9, 2), c + new Vector2(9, 2), c + new Vector2(16, 15), c + new Vector2(-16, 15) }, color);
                    break;
                case 2:
                    g.Line(c + new Vector2(-14, -14), c + new Vector2(12, 14), 6f, color); g.Line(c + new Vector2(14, -14), c + new Vector2(-12, 14), 6f, color);
                    g.Line(c + new Vector2(-15, 5), c + new Vector2(-4, 14), 5f, color); g.Line(c + new Vector2(15, 5), c + new Vector2(4, 14), 5f, color);
                    break;
                case 3: GUI.Stars(c.x, c.y, 1, 38f); g.Glow(c, 26f, color, .6f); break;
                case 4:
                    g.Box(c.x - 15f, c.y - 11f, 30f, 25f, color);
                    g.Box(c.x - 11f, c.y - 2f, 22f, 12f, GUI.Night);
                    g.Line(c + new Vector2(-8, -17), c + new Vector2(-8, -7), 5f, color); g.Line(c + new Vector2(8, -17), c + new Vector2(8, -7), 5f, color);
                    break;
                default: for (int i = 0; i < 4; i++) g.Box(c.x - 15f + i % 2 * 17f, c.y - 15f + i / 2 * 17f, 13f, 13f, color); break;
            }
        }

        // ---- Campaign map

        private void Chapters()
        {
            OrnateGuiSkin.TitlePlate(new Rect(60, 178, 420, 42), "WORLDS", 25);
            for (int realm = 0; realm < WorldsCatalog.Chapters.Length; realm++)
            {
                ChapterDefinition world = WorldsCatalog.Chapters[realm];
                GUI.backgroundColor = ChroniclesBattle.RealmAccent(world.origin);
                if (GUI.Button(new Rect(20 + realm * 84, 230, 82, 38), world.origin == Origin.EastAsia ? "East Asia" : world.origin.ToString()))
                    chapterScroll = new Vector2(0f, realm * 498f);
                GUI.backgroundColor = Color.white;
            }
            for (int i = 0; i < ChroniclesMilestones.All.Length; i++)
            {
                CampaignMilestoneReward reward = ChroniclesMilestones.All[i];
                bool claimed = progress.Data.campaignMilestonesClaimed.Contains(reward.stage);
                bool ready = progress.CanClaimCampaignMilestone(reward.stage);
                GUI.enabled = ready;
                if (GUI.Button(new Rect(20 + i * 168, 276, 164, 54), "STAGE " + reward.stage + " CHEST\n" + (claimed ? "CLAIMED" : ready ? "CLAIM NOW" : "LOCKED"),
                    ready ? giftButton : OrnateGuiSkin.ButtonStyle(false)))
                    notice = progress.ClaimCampaignMilestone(reward.stage) ? "Milestone collected: " + reward.Summary : "Claim unavailable.";
                GUI.enabled = true;
            }
            GUIStyle title = Styled(heading, 24, TextAnchor.MiddleLeft, new Color(1f, .93f, .72f)), number = Styled(heading, 28, TextAnchor.MiddleCenter, Color.white);
            chapterScroll = GUI.BeginScrollView(new Rect(16, 342, 508, 552 + GUI.Extra), chapterScroll, new Rect(0, 0, 500, WorldsCatalog.Chapters.Length * 498));
            for (int c = 0; c < WorldsCatalog.Chapters.Length; c++)
            {
                float y = c * 498f;
                if (y + 498f < chapterScroll.y || y > chapterScroll.y + 552f + GUI.Extra) continue;
                ChapterDefinition chapter = WorldsCatalog.Chapters[c];
                Color accent = ChroniclesBattle.RealmAccent(chapter.origin);
                GUI.backgroundColor = accent;
                GUI.Box(new Rect(4, y + 4, 488, 482), "");
                GUI.backgroundColor = Color.white;
                // The realm itself, as a leaning panel.
                GUI.Card(new Rect(10, y + 10, 476, 132), 22f, ChroniclesStageArt.Background(chapter.origin), accent, null, null, null, false, .12f);
                GUI.Label(new Rect(38, y + 48, 420, 34), chapter.number + ". " + chapter.title, title);
                GUI.Label(new Rect(34, y + 82, 420, 52), chapter.summary, Styled(tiny, 14, TextAnchor.UpperLeft, GUI.Cream, true));
                for (int j = 0; j < 9; j++)
                {
                    bool walked = c * 10 + j + 2 <= progress.Data.lastClearedStage + 1;
                    Vector2 a = StageNode(j, y).center, b = StageNode(j + 1, y).center;
                    GUI.Line(a, b, 12f, new Color(.01f, .01f, .06f, .9f));
                    GUI.Line(a, b, 6f, walked ? GUI.Gold : new Color(.24f, .3f, .5f));
                }
                for (int j = 0; j < 10; j++)
                {
                    int id = c * 10 + j + 1;
                    bool cleared = id <= progress.Data.lastClearedStage, next = id == progress.Data.lastClearedStage + 1, boss = j == 9;
                    Rect node = StageNode(j, y);
                    if (next)
                    {
                        GUI.color = new Color(1f, 1f, 1f, .65f + .35f * Mathf.Sin(Time.realtimeSinceStartup * 3.2f));
                        GUI.DrawTexture(new Rect(node.x - 22f, node.y - 22f, node.width + 44f, node.height + 44f), OrnateGuiSkin.Glow("stage_halo", new Color(1f, .82f, .35f, .85f)));
                        GUI.color = Color.white;
                    }
                    GUI.enabled = cleared || next;
                    if (boss) GUI.backgroundColor = new Color(.95f, .2f, .16f);
                    else if (cleared) GUI.backgroundColor = new Color(.2f, .72f, .42f);
                    if (GUI.Button(node, "", next ? giftButton : OrnateGuiSkin.ButtonStyle(false)))
                    {
                        stageId = id;
                        activeTrialMode = TrialMode.Normal;
                        storyStartedAt = Time.unscaledTime;
                        page = Page.StageStory;
                        if (audio != null) audio.SetState(AudioScene.Story, chapter.number);
                        notice = "";
                    }
                    GUI.backgroundColor = Color.white;
                    GUI.Label(new Rect(node.x - 3f, node.y + (cleared || boss ? 4f : 0f), node.width, node.height - (cleared || boss ? 22f : 0f)), id.ToString(), number);
                    if (cleared) GUI.Stars(node.center.x - 20f, node.yMax - 17f, 3, 17f);
                    else if (boss) GUI.Label(new Rect(node.x - 3f, node.yMax - 26f, node.width, 18f), "BOSS", Styled(tiny, 14, TextAnchor.MiddleCenter, GUI.Gold));
                    GUI.enabled = true;
                }
                GUI.Label(new Rect(24, y + 440, 440, 34), "CHAPTER BOSS:  " + chapter.boss, Styled(tiny, 15, TextAnchor.MiddleLeft, Color.Lerp(accent, Color.white, .5f), true));
            }
            GUI.EndScrollView();
        }

        // Stages wind across the chapter: right along the top, then back along the bottom.
        private static Rect StageNode(int index, float top)
        {
            int row = index / 5, column = row == 0 ? index : 9 - index;
            float size = index == 9 ? 88f : 74f;
            return new Rect(24f + column * 94f, top + 166f + row * 138f + (column % 2 == 0 ? 0f : 22f), size, size);
        }

        // ---- Hero collection

        private void Heroes()
        {
            OrnateGuiSkin.TitlePlate(new Rect(60, 176, 420, 42), "HERO COLLECTION", 25);
            GUI.Label(new Rect(20, 222, 500, 28), progress.Data.heroes.Count + " / " + WorldsCatalog.Heroes.Length + " owned  •  Collection bonus +" +
                (ChroniclesGrowth.CollectionBonus(progress.Data) * 100f).ToString("0.#") + "% ATK/HP", Styled(tiny, 15, TextAnchor.MiddleCenter, GUI.Cream));
            string[] tabs = { "ALL", "R", "SR", "SSR", "UR", "EX LOCKED" };
            for (int i = 0; i < tabs.Length; i++)
            {
                GUI.enabled = i < 5;
                if (GUI.Button(new Rect(18f + i * 84f, 256f, 82f, 40f), tabs[i], OrnateGuiSkin.ButtonStyle(galleryTierFilter == i - 1)))
                { galleryTierFilter = i - 1; rosterScroll = Vector2.zero; }
                GUI.enabled = true;
            }
            string[] elements = { "ALL", "FIRE", "WATER", "NATURE", "WIND", "LIGHT", "DARK" };
            for (int i = 0; i < elements.Length; i++)
                if (GUI.Button(new Rect(18f + i * 72f, 302f, 70f, 34f), elements[i], ElementChipStyle(galleryElementFilter != i - 1)))
                { galleryElementFilter = i - 1; rosterScroll = Vector2.zero; }

            var visible = new List<HeroDefinition>();
            foreach (HeroDefinition hero in WorldsCatalog.Heroes)
                if ((galleryTierFilter < 0 || (int)hero.rarity == galleryTierFilter) && (galleryElementFilter < 0 || (int)hero.element == galleryElementFilter))
                    visible.Add(hero);
            visible.Sort((first, second) =>
            {
                int byRarity = second.rarity.CompareTo(first.rarity);
                return byRarity != 0 ? byRarity : string.CompareOrdinal(first.name, second.name);
            });

            const float high = 226f, wide = 163f;
            int rows = Mathf.CeilToInt(visible.Count / 3f);
            rosterScroll = GUI.BeginScrollView(new Rect(14, 344, 516, 552 + GUI.Extra), rosterScroll, new Rect(0, 0, 506, Mathf.Max(552, rows * high + 12)));
            for (int i = 0; i < visible.Count; i++)
            {
                var card = new Rect(5f + i % 3 * wide, 6f + i / 3 * high, wide + CardLean - 7f, high - 8f);
                // Portraits outside the view stay unloaded.
                if (card.yMax < rosterScroll.y - 30f || card.y > rosterScroll.y + 590f + GUI.Extra) continue;
                HeroDefinition hero = visible[i];
                OwnedHero owned = progress.FindOwnedHero(hero.id);
                HeroCard(card, hero, hero.rarity + " " + hero.element, owned != null ? "LV " + owned.level : "LOCKED", false, owned != null ? 0f : .55f);
                if (owned != null) GUI.Stars(card.x + CardLean + 12f, card.y + 14f, Mathf.Min(owned.stars, 6), 15f);
                if (GUI.Button(new Rect(card.x + 6f, card.y, wide - 6f, card.height), "", GUIStyle.none))
                { selectedHero = hero.id; showHeroMotion = true; notice = ""; page = Page.HeroDetails; }
            }
            GUI.EndScrollView();
            if (visible.Count == 0) GUI.Label(new Rect(40, 535, 456, 80), "No heroes match the selected filters.", subtitle);
        }

        private void HeroDetails()
        {
            HeroDefinition hero = WorldsCatalog.FindHero(selectedHero);
            if (hero == null) { page = Page.Heroes; return; }
            OwnedHero owned = progress.FindOwnedHero(hero.id);
            HeroKit kit = HeroAbilityCatalog.For(hero.id);
            HeroEffectStyle effect = HeroEffectCatalog.For(hero.id, hero.element);
            Color rim = RarityFrameColor(hero.rarity);
            // A tall phone gives the portrait and the skill text more room.
            float low = Mathf.Min(GUI.Extra, 150f);
            var frame = new Rect(14, 236, 300, 424 + low);
            ComicCanvas g = GUI.Canvas;
            if (g != null)
            {
                g.Glow(frame.center, 300f, effect.main, .55f);
                ComicEffects.Emblem(g, effect.ultimateMotif, effect.ultimateCount, frame.center + new Vector2(110f, -120f), 120f, Time.unscaledTime * .15f, effect.main, effect.accent, .35f);
            }
            GUI.Card(frame, 34f, ChroniclesHeroPortrait.Picture(hero.id, showHeroMotion && !progress.Data.reducePortraitMotion), effect.main, null, null, null, false, 0f);
            OrnateGuiSkin.Title(new Rect(20, 180, 500, 46), hero.name.ToUpperInvariant(), 30);
            if (owned != null) GUI.Stars(62f, 256f, Mathf.Min(owned.stars, 6), 22f);
            GUI.Label(new Rect(26, low + 598, 250, 26), hero.rarity + "  •  " + hero.element + "  •  " + hero.role, Styled(tiny, 17, TextAnchor.MiddleCenter, Color.Lerp(rim, Color.white, .3f)));
            GUI.Label(new Rect(22, low + 624, 250, 24), "LV " + (owned != null ? owned.level : 1) + "   SPEED " + ChroniclesBattle.SpeedOf(hero), Styled(tiny, 16, TextAnchor.MiddleCenter, GUI.Cream));

            GUI.enabled = !progress.Data.reducePortraitMotion;
            if (GUI.Button(new Rect(20, low + 668, 120, 34), "MOTION", OrnateGuiSkin.ButtonStyle(showHeroMotion))) showHeroMotion = true;
            GUI.enabled = true;
            if (GUI.Button(new Rect(144, low + 668, 120, 34), "STILL", OrnateGuiSkin.ButtonStyle(!showHeroMotion))) showHeroMotion = false;

            if (GUI.Button(new Rect(308, 240, 106, 38), "SKILLS", OrnateGuiSkin.ButtonStyle(showHeroSkills))) showHeroSkills = true;
            if (GUI.Button(new Rect(418, 240, 106, 38), "STORY", OrnateGuiSkin.ButtonStyle(!showHeroSkills))) showHeroSkills = false;
            GUI.backgroundColor = effect.main;
            GUI.Box(new Rect(298, 288, 226, 414 + low), "", OrnateGuiSkin.RowBox());
            GUI.backgroundColor = Color.white;
            if (showHeroSkills && kit != null)
            {
                KitText(294f, 128f + low * .33f, "SKILL", kit.skillName, kit.SkillText, effect.main);
                KitText(428f + low * .33f, 160f + low * .4f, "ULTIMATE", kit.ultimateName, kit.UltimateText, GUI.Gold);
                KitText(594f + low * .73f, 102f + low * .27f, "PASSIVE", kit.passiveName, kit.passiveDescription, new Color(.75f, .85f, 1f));
            }
            else
            {
                URCardIdentity premium = hero.rarity == Rarity.UR ? URCardCatalog.For(hero.id) : null;
                PortraitIdentity look = HeroPortraitIdentityCatalog.For(hero.id);
                GUI.Label(new Rect(312, 300, 202, 392 + low), premium != null ? premium.title + "\n\n" + premium.scene + "\n\nENTRANCE: " + premium.introCue :
                    hero.story + (look == null ? "" : "\n\nLOOK: " + look.visualNote), Styled(tiny, 15, TextAnchor.UpperLeft, GUI.Cream, true));
            }

            GUI.Label(new Rect(20, low + 706, 500, 32), owned != null ?
                "GEAR +" + owned.weaponLevel + " / +" + owned.armorLevel + "    FRAGMENTS " + owned.fragments :
                hero.rarity == Rarity.UR ? "Summon UR heroes in the Astral Covenant banner." : "Not owned yet. Find this hero by summoning.", Styled(tiny, 16, TextAnchor.MiddleCenter, GUI.Gold));
            GUI.enabled = owned != null;
            if (GUI.Button(new Rect(24, low + 742, 492, 50), "UPGRADE HERO", bigButton))
                notice = progress.UpgradeHero(hero.id) ? "Hero upgraded and saved." : "Gold or level cap reached.";
            if (GUI.Button(new Rect(24, low + 799, 244, 44), "EQUIPMENT", OrnateGuiSkin.ButtonStyle(false))) page = Page.Gear;
            if (GUI.Button(new Rect(272, low + 799, 244, 44), "SKILL TRAINING", OrnateGuiSkin.ButtonStyle(false))) page = Page.Training;
            if (GUI.Button(new Rect(24, low + 849, 244, 44), "ASCEND", OrnateGuiSkin.ButtonStyle()))
                notice = progress.AscendHero(hero.id) ? "Star rank increased!" : "Not enough fragments.";
            GUI.enabled = true;
            if (GUI.Button(new Rect(272, low + 849, 244, 44), "SKINS", OrnateGuiSkin.ButtonStyle(false))) page = Page.Skins;
            if (GUI.Button(new Rect(410, 64, 110, 42), "BACK")) page = Page.Heroes;
        }

        private void KitText(float y, float height, string kind, string name, string text, Color color)
        {
            GUI.Label(new Rect(312, y + 4, 200, 16), kind, Styled(tiny, 12, TextAnchor.MiddleLeft, color));
            GUI.Label(new Rect(312, y + 20, 200, 22), name, Styled(tiny, 17, TextAnchor.MiddleLeft, Color.white));
            GUI.Label(new Rect(312, y + 44, 202, height - 46), text, Styled(tiny, 14, TextAnchor.UpperLeft, GUI.Cream, true));
        }

        // ---- Team

        private void Formation()
        {
            OrnateGuiSkin.TitlePlate(new Rect(60, 176, 420, 42), "TEAM FORMATION", 25);
            GUI.Label(new Rect(20, 222, 500, 40),
                inArenaTraining ? "ARENA TRAINING - NPC MATCH\nThe ladder here is local practice, not online PvP." :
                inLabyrinth ? "WEEKLY LABYRINTH - ROOM " + progress.LabyrinthState().nextRoom + "\nChoose six heroes and carry your blessings into battle." :
                inTower ? "TOWER: " + ChroniclesTowers.DisplayName(selectedTowerOrigin) + "\nPick 6 heroes, including at least 2 from this mythology." :
                    "Pick six heroes. The first three hold the front row.", Styled(tiny, 14, TextAnchor.MiddleCenter, GUI.Cream, true));
            List<string> team = progress.Data.selectedTeam;
            // Two ranks, leaning like the battle.
            for (int slot = 0; slot < PlayerProgressService.TeamSize; slot++)
            {
                var card = new Rect(48f + slot % 3 * 156f, 266f + slot / 3 * 122f, 166f, 118f);
                HeroDefinition hero = slot < team.Count ? WorldsCatalog.FindHero(team[slot]) : null;
                if (slot % 3 == 0) GUI.Label(new Rect(4, card.y, 44, 118), slot == 0 ? "FRONT" : "BACK", Styled(tiny, 13, TextAnchor.MiddleCenter, GUI.Gold));
                if (hero == null)
                {
                    GUI.Card(card, 14f, null, new Color(.3f, .4f, .7f), null, null, null, false, .4f);
                    GUI.Label(card, "+", Styled(heading, 36, TextAnchor.MiddleCenter, new Color(.7f, .78f, 1f)));
                    continue;
                }
                OwnedHero owned = progress.FindOwnedHero(hero.id);
                HeroCard(card, hero, "LV " + (owned != null ? owned.level : 1), ShortRole(hero.role.ToString()), true, 0f, 14f);
                if (GUI.Button(card, "", GUIStyle.none)) { PickHero(hero.id); return; }
            }

            // One chip per mythology with its live attack bonus, as TeamSynergy applies it.
            var origins = new Dictionary<Origin, int>();
            var heroes = new List<HeroDefinition>();
            foreach (string id in team)
            {
                HeroDefinition hero = WorldsCatalog.FindHero(id);
                if (hero == null) continue;
                int count; origins.TryGetValue(hero.origin, out count);
                origins[hero.origin] = count + 1;
                heroes.Add(hero);
            }
            float chipX = 18f;
            foreach (KeyValuePair<Origin, int> pair in origins)
            {
                int n = pair.Value;
                string bonusText = n >= team.Count && team.Count >= 5 ? " +25%" : n >= 5 ? " +20%" : n >= 4 ? " +15%" : n >= 3 ? " +10%" : n >= 2 ? " +6%" : "";
                Color tone = bonusText == "" ? new Color(.7f, .72f, .85f) : GUI.Gold;
                GUI.Box(new Rect(chipX, 512f, 122f, 24f), pair.Key.ToString().ToUpperInvariant() + " x" + n + bonusText,
                    new GUIStyle(OrnateGuiSkin.CellBox()) { fontSize = 12, wordWrap = false, normal = { textColor = tone } });
                chipX += 127f;
                if (chipX > 420f) break;
            }

            int rows = Mathf.CeilToInt(progress.Data.heroes.Count / 4f);
            formationScroll = GUI.BeginScrollView(new Rect(14, 542, 516, 226 + GUI.Extra), formationScroll, new Rect(0, 0, 506, rows * 150 + 8));
            for (int i = 0; i < progress.Data.heroes.Count; i++)
            {
                OwnedHero owned = progress.Data.heroes[i];
                HeroDefinition hero = WorldsCatalog.FindHero(owned.id);
                var card = new Rect(5f + i % 4 * 122f, 6f + i / 4 * 150f, 130f, 142f);
                if (hero == null || card.yMax < formationScroll.y - 30f || card.y > formationScroll.y + 260f + GUI.Extra) continue;
                int picked = team.IndexOf(owned.id);
                HeroCard(card, hero, "LV " + owned.level, ShortRole(hero.role.ToString()), picked >= 0, picked >= 0 ? 0f : .15f, 11f);
                if (picked >= 0)
                    GUI.Label(new Rect(card.x + 14f, card.y + 4f, 30f, 24f), (picked + 1).ToString(), Styled(heading, 21, TextAnchor.MiddleCenter, GUI.Gold));
                if (GUI.Button(new Rect(card.x + 4f, card.y, 118f, card.height), "", GUIStyle.none)) PickHero(owned.id);
            }
            GUI.EndScrollView();

            TeamSynergyBonus bonus = TeamSynergy.Calculate(heroes);
            ElementalTeamBonus elemental = HeroElements.Calculate(heroes);
            GUI.Box(new Rect(18, 774 + GUI.Extra, 504, 52), "Selected " + team.Count + "/6  |  " + elemental.description + "\nOrigin: " + bonus.description + "  •  Element ATK/HP +" +
                Mathf.RoundToInt((elemental.attackMultiplier - 1f) * 100f) + "%  •  START ENERGY +" + elemental.startingEnergy,
                new GUIStyle(OrnateGuiSkin.RowBox()) { fontSize = 13, normal = { textColor = GUI.Cream } });
            GUI.enabled = team.Count == PlayerProgressService.TeamSize;
            if (GUI.Button(new Rect(20, 834 + GUI.Extra, 344, 62), inTower ? "START " + selectedTowerOrigin.ToString().ToUpperInvariant() + " TOWER FLOOR " + selectedTowerFloor :
                "START " + (activeTrialMode == TrialMode.Normal ? "" : activeTrialMode.ToString().ToUpperInvariant() + " ") + "STAGE " + stageId, bigButton))
                BeginBattle();
            GUI.enabled = team.Count >= 5 && page == Page.Formation;
            if (GUI.Button(new Rect(370, 834 + GUI.Extra, 150, 62), "PRACTICE\nNo rewards", OrnateGuiSkin.ButtonStyle(false)))
                BeginLivePractice();
            GUI.enabled = true;
        }

        // Adds or removes a hero. Only a full team is saved; the editor may hold fewer meanwhile.
        private void PickHero(string id)
        {
            var team = new List<string>(progress.Data.selectedTeam);
            if (!team.Remove(id) && team.Count < PlayerProgressService.TeamSize) team.Add(id);
            if (team.Count == PlayerProgressService.TeamSize)
            { notice = progress.SetTeam(team) ? "Team saved." : "Could not save team."; return; }
            progress.Data.selectedTeam = team;
            notice = team.Count + "/6 heroes selected. Complete your team to save.";
        }

        // ---- Summoning

        private void Summon()
        {
            bool astral = activeSummonBanner == SummonBannerType.AstralCovenant;
            GUIStyle gold = Styled(tiny, 16, TextAnchor.MiddleCenter, GUI.Gold), plain = Styled(tiny, 14, TextAnchor.MiddleCenter, GUI.Cream);
            OrnateGuiSkin.TitlePlate(new Rect(40, 176, 460, 42), ChroniclesSummonRules.DisplayName(activeSummonBanner).ToUpperInvariant(), 25);
            if (GUI.Button(new Rect(24, 226, 244, 40), "STANDARD", OrnateGuiSkin.ButtonStyle(!astral))) SelectBanner(SummonBannerType.Standard);
            if (GUI.Button(new Rect(272, 226, 244, 40), "LIGHT / DARK UR", OrnateGuiSkin.ButtonStyle(astral))) SelectBanner(SummonBannerType.AstralCovenant);

            // Astral wishlist: each tap moves to the next featured hero.
            if (astral && lastSummonBatch.Count == 0)
            {
                string wish = progress.Data.wishlistHeroId;
                if (GUI.Button(new Rect(24, 272, 380, 36), ChroniclesSummonRules.WishlistLabel(wish), OrnateGuiSkin.ButtonStyle(false)))
                { progress.Data.wishlistHeroId = ChroniclesSummonRules.NextWishlistPick(wish); progress.Save(); }
                GUI.enabled = !string.IsNullOrEmpty(wish);
                if (GUI.Button(new Rect(408, 272, 108, 36), "CLEAR", OrnateGuiSkin.ButtonStyle(false)))
                { progress.Data.wishlistHeroId = ""; progress.Save(); }
                GUI.enabled = true;
            }

            float low = GUI.Extra;
            if (lastSummonBatch.Count == 0) SummonFeature(astral);
            else SummonReveal();

            GUI.Box(new Rect(24, low + 682, 492, 76), "", OrnateGuiSkin.RowBox());
            GUI.Label(new Rect(32, low + 687, 476, 22), ChroniclesSummonRules.Rates(activeSummonBanner), plain);
            GUI.Label(new Rect(32, low + 709, 476, 22), astral ?
                "UR PITY " + progress.Data.astralPity + "/" + ChroniclesSummonRules.AstralUrPity + "   •   ASTRAL SEALS " + progress.Data.astralSeals :
                "SSR PITY " + progress.Data.standardPity + "/" + ChroniclesSummonRules.StandardSsrPity + "   •   TICKETS " + progress.Data.summonTickets, gold);
            // How close the guaranteed hero is.
            float pity = astral ? progress.Data.astralPity / (float)ChroniclesSummonRules.AstralUrPity : progress.Data.standardPity / (float)ChroniclesSummonRules.StandardSsrPity;
            ComicCanvas g = GUI.Canvas;
            if (g != null)
            {
                g.Slant(44f, low + 738f, 448f, 10f, 3f, GUI.Night, GUI.Night);
                g.Slant(44f, low + 738f, 448f * Mathf.Clamp01(pity), 10f, 3f, new Color(1f, .85f, .4f), new Color(1f, .45f, .1f));
            }

            int cost = ChroniclesSummonRules.GemCost(activeSummonBanner);
            string type = astral ? "SEAL" : "TICKET";
            if (GUI.Button(new Rect(24, low + 768, 244, 66), "SUMMON x1\n1 " + type + " / " + cost + " GEMS", OrnateGuiSkin.ButtonStyle())) DoSummon(1);
            if (GUI.Button(new Rect(272, low + 768, 244, 66), "SUMMON x10\n10 " + type + "S / " + cost * 10 + " GEMS", giftButton)) DoSummon(10);

            int first = Math.Max(0, progress.Data.summonHistory.Count - 2);
            for (int i = first; i < progress.Data.summonHistory.Count; i++)
            {
                SummonHistoryRecord record = progress.Data.summonHistory[i];
                HeroDefinition hero = WorldsCatalog.FindHero(record.heroId);
                if (hero != null) GUI.Label(new Rect(30, low + 844 + (i - first) * 21, 480, 20), hero.name + "  •  " + hero.rarity + "  •  " + record.banner + (record.guaranteed ? "  [PITY]" : ""), plain);
            }
            if (first == progress.Data.summonHistory.Count) GUI.Label(new Rect(30, low + 848, 480, 22), "Your latest summons will appear here.", plain);
        }

        // Light turning behind a hero.
        private static void Rays(Vector2 centre, float radius, Color color, float alpha)
        {
            ComicCanvas g = GUI.Canvas;
            if (g == null) return;
            for (int i = 0; i < 14; i++)
            {
                float a = i * Mathf.PI / 7f + Time.unscaledTime * .12f;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                g.Line(centre, centre + d * radius, 6f, radius * .3f, ComicCanvas.Tint(color, alpha), ComicCanvas.Tint(color, 0f), ComicCanvas.Ink.Glow);
            }
            g.Glow(centre, radius * .8f, color, alpha * 1.4f);
        }

        private void SummonFeature(bool astral)
        {
            var featured = new List<HeroDefinition>();
            foreach (HeroDefinition hero in WorldsCatalog.Heroes) if (hero.rarity == (astral ? Rarity.UR : Rarity.SSR)) featured.Add(hero);
            if (featured.Count == 0) return;
            HeroDefinition feature = featured[(summonFeatureIdx % featured.Count + featured.Count) % featured.Count];
            HeroDefinition wished = astral && !string.IsNullOrEmpty(progress.Data.wishlistHeroId) ? WorldsCatalog.FindHero(progress.Data.wishlistHeroId) : null;
            if (wished != null) feature = wished;
            Color color = HeroEffectCatalog.For(feature.id, feature.element).main;
            float top = astral ? 318f : 278f;
            float bottom = 640f + GUI.Extra, wide = Mathf.Min(360f, (bottom - top) * .8f);
            var card = new Rect(270f - wide * .5f, top, wide, bottom - top);
            Rays(card.center, 330f, color, .22f);
            GUI.Card(card, 30f, ChroniclesHeroPortrait.Picture(feature.id, !progress.Data.reducePortraitMotion), color, null, null, null, true, 0f);
            OrnateGuiSkin.TitlePlate(new Rect(80, bottom - 8f, 380, 40), wished != null ? "WISHED  •  " + feature.name.ToUpperInvariant() : feature.name.ToUpperInvariant() + "  •  " + feature.rarity, 20);
            if (GUI.Button(new Rect(6, card.center.y - 32f, 60, 64), "<", OrnateGuiSkin.ButtonStyle(false))) summonFeatureIdx--;
            if (GUI.Button(new Rect(474, card.center.y - 32f, 60, 64), ">", OrnateGuiSkin.ButtonStyle(false))) summonFeatureIdx++;
        }

        private void SummonReveal()
        {
            bool still = progress.Data.reducePortraitMotion, single = lastSummonBatch.Count == 1;
            for (int i = 0; i < lastSummonBatch.Count; i++)
            {
                HeroDefinition hero = WorldsCatalog.FindHero(lastSummonBatch[i]);
                float age = still ? 99f : Time.realtimeSinceStartup - summonRevealStart - (single ? 0f : i * .16f);
                if (hero == null || age <= 0f) continue;
                float room = 380f + GUI.Extra;
                Rect place = single ? new Rect(120f, 286f + GUI.Extra * .3f, 300f, 384f) : new Rect(12f + i % 5 * 102f, 286f + room * .5f * (i / 5), 112f, Mathf.Min(230f, room * .5f - 10f));
                Color color = RarityFrameColor(hero.rarity);
                float flash = 1f - Mathf.Clamp01(age / .7f);
                bool great = hero.rarity == Rarity.UR || hero.rarity == Rarity.SSR;
                if (single) Rays(place.center, 330f, color, .22f);
                HeroCard(ScaledAroundCenter(place, EaseOutBack(Mathf.Clamp01(age / .4f))), hero, hero.rarity.ToString(), single ? hero.element.ToString() : null,
                    great, 0f, single ? 32f : 11f, single && !still);
                ComicCanvas g = GUI.Canvas;
                if (g != null && flash > 0f)
                {
                    g.Glow(place.center, place.height * (.7f + .5f * (1f - flash)), color, flash);
                    g.Ring(place.center, place.width * (.4f + 1f - flash), 8f * flash + 1f, ComicCanvas.Tint(color, flash), ComicCanvas.Ink.Glow);
                }
            }
        }
    }
}

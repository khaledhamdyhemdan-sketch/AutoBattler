using System.Collections.Generic;
using UnityEngine;

namespace MythicChronicles
{
    // Plays turns from ChroniclesTurnEngine on the comic battle screen (PanelLayout).
    public sealed partial class ChroniclesBattle
    {
        private const float IntroSeconds = 1.5f, RoundPause = .7f;
        // How long each kind of turn plays, and when in it the blow lands.
        private const float BasicImpact = .42f, BasicSeconds = .85f;
        private const float SkillImpact = .62f, SkillSeconds = 1.3f;
        private const float UltimateImpact = 1.3f, UltimateSeconds = 2.2f;
        private const float SkipSeconds = .55f;

        private ComicBattleView comic;
        private ComicSurface comicSurface;
        private float comicIntro;
        private bool castHeard = true;
        private readonly List<TurnUnit> orderScratch = new List<TurnUnit>();

        /// <summary>The turn being played on the comic screen, for captures.</summary>
        public ComicCast ComicCast { get { return comic == null ? null : comic.cast; } }

        private void StartComic()
        {
            comic = new ComicBattleView { maxRounds = ChroniclesTurnSetups.MaxRounds };
            // The moonlit court is painted for this view; other realms use their battlefield.
            comic.background = arenaOrigin == Origin.Egypt ? Resources.Load<Texture2D>("Chronicles/Comic/MoonCourt") : null;
            if (comic.background == null) comic.background = ChroniclesStageArt.Background(arenaOrigin);
            if (comic.background == null) comic.background = ChroniclesStageArt.Background(WorldsCatalog.Chapters[stage.chapter - 1].origin);
            comic.backgroundAspect = Aspect(comic.background);
            for (int slot = 0; slot < bySlot.Length; slot++)
            {
                Combatant f = bySlot[slot];
                ComicCard card = comic.cards[slot];
                card.present = true; card.enemy = f.side == 1; card.boss = f.boss;
                card.heroId = f.hero.id; card.name = f.hero.name; card.element = HeroElements.For(f.hero.id);
                card.rarity = ChroniclesGame.RarityFrameColor(f.hero.rarity);
                card.art = ChroniclesPortraitAssets.Static(f.hero.id);
                card.artAspect = Aspect(card.art);
                card.entered = 0f;
                ShowStatuses(slot);
            }
            comicSurface = new GameObject("Comic Battle Screen").AddComponent<ComicSurface>();
            comicSurface.transform.SetParent(transform, false);
            bannerT = 0f;
            ShowOrder();
            DrawComic();
        }

        private static float Aspect(Texture picture)
        { return picture == null || picture.height == 0 ? 1f : picture.width / (float)picture.height; }

        private void TickComic(float frameDt, float unscaledDt)
        {
            if (ended) return;
            if (!Paused)
            {
                float left = Mathf.Min(.1f, frameDt) * Speed;
                if (hitStopT > 0f)
                {
                    hitStopT -= unscaledDt;
                    // A held frame sells the blow, but not while fast-forwarding.
                    if (Speed <= 2f) left *= .12f;
                }
                comic.time += Mathf.Min(.1f, frameDt);
                // Small steps, so high speed cannot jump over an impact.
                while (left > 1e-5f && !ended)
                {
                    float step = Mathf.Min(.05f, left);
                    left -= step;
                    StepComic(step);
                }
            }
            DrawComic();
        }

        private void StepComic(float dt)
        {
            if (bannerT < 2.2f) bannerT += dt * 1.45f;
            for (int i = 0; i < comic.popups.Count; i++) comic.popups[i].age += dt;
            comic.popups.RemoveAll(p => p.age >= p.life);
            comic.shake = Mathf.MoveTowards(comic.shake, 0f, dt * 3.2f);
            if (comicIntro < IntroSeconds)
            {
                comicIntro += dt;
                for (int slot = 0; slot < bySlot.Length; slot++)
                    comic.cards[slot].entered = Mathf.Clamp01((comicIntro - slot % 6 * .11f) / .55f);
                return;
            }
            elapsed += dt;
            comic.cast.time += dt;
            if (!castHeard && comic.cast.time >= 0f) { castHeard = true; HearCast(); }
            bool playing = impacts.Count > 0;
            StepTurns(dt);
            if (playing && impacts.Count == 0)
            {
                ShowOrder();
                for (int slot = 0; slot < bySlot.Length; slot++) ShowStatuses(slot);
            }
            for (int slot = 0; slot < bySlot.Length; slot++)
            {
                Combatant f = bySlot[slot];
                ComicCard card = comic.cards[slot];
                card.alive = f.Alive;
                card.hp = Mathf.Max(0f, f.hp / f.maxHp);
                card.trailingHp = Mathf.Max(card.hp, Mathf.MoveTowards(card.trailingHp, card.hp, dt * .7f));
                card.shield = f.shield / f.maxHp;
                card.energy = Mathf.MoveTowards(card.energy, Mathf.Clamp01(f.energy / 100f), dt * 2.5f);
                card.shock = Mathf.MoveTowards(card.shock, 0f, dt * 3.4f);
                card.fallen = f.Alive ? 0f : Mathf.MoveTowards(card.fallen, 1f, dt * 2f);
            }
            // The last blow finishes playing before the result appears.
            if (engine.Finished && impacts.Count == 0 && comic.cast.time >= comic.cast.duration) Finish(engine.Team0Leads);
        }

        // Turns the plan into a timed cast. Returns when the blow lands and the turn ends, from now.
        private void ShowTurn(TurnPlan plan, bool acts, bool newRound, out float impact, out float seconds)
        {
            ComicCast cast = comic.cast;
            cast.actor = plan.actor.slot;
            cast.kind = acts ? plan.kind : TurnActionKind.Skip;
            cast.effect = plan.effect;
            cast.targets.Clear();
            foreach (TurnUnit target in plan.targets) cast.targets.Add(target.slot);
            cast.echoes.Clear();
            foreach (TurnEvent e in turnEvents)
                if (e.kind == TurnEventKind.Damage && e.source == cast.actor && !cast.targets.Contains(e.target) &&
                    !cast.echoes.Contains(e.target)) cast.echoes.Add(e.target);
            cast.splash = null;
            switch (cast.kind)
            {
                case TurnActionKind.Skip: impact = .1f; seconds = SkipSeconds; cast.name = ""; break;
                case TurnActionKind.Basic: impact = BasicImpact; seconds = BasicSeconds; cast.name = ""; break;
                case TurnActionKind.Skill: impact = SkillImpact; seconds = SkillSeconds; cast.name = plan.actor.kit.skillName; break;
                default:
                    impact = UltimateImpact; seconds = UltimateSeconds; cast.name = plan.actor.kit.ultimateName;
                    cast.splash = Resources.Load<Texture2D>("Chronicles/Poses/" + plan.actor.heroId + "_ultimate");
                    if (cast.splash == null) cast.splash = comic.cards[plan.actor.slot].art;
                    cast.splashAspect = Aspect(cast.splash);
                    break;
            }
            cast.impact = impact; cast.duration = seconds;
            // Let the round banner be read before the first hero moves.
            float wait = newRound ? RoundPause : 0f;
            cast.time = -wait;
            impact += wait; seconds += wait;
            castHeard = cast.kind == TurnActionKind.Skip || cast.kind == TurnActionKind.Basic;
            ShowOrder();
        }

        private void HearCast()
        {
            ChroniclesAudioDirector sound = ChroniclesAudioDirector.Instance;
            if (sound == null) return;
            if (comic.cast.Ultimate) sound.HeroUltimate(bySlot[comic.cast.actor].hero.id);
            else sound.PlayEffect("skill");
        }

        // Whoever is acting, then those still to act, then those who are done this round.
        private void ShowOrder()
        {
            orderScratch.Clear();
            foreach (TurnUnit u in engine.Units) if (bySlot[u.slot].Alive) orderScratch.Add(u);
            int now = comic.cast.actor;
            orderScratch.Sort((a, b) =>
            {
                int first = (b.slot == now).CompareTo(a.slot == now);
                if (first != 0) return first;
                if (a.acted != b.acted) return a.acted ? 1 : -1;
                return a.Speed != b.Speed ? b.Speed.CompareTo(a.Speed) : a.slot.CompareTo(b.slot);
            });
            comic.order.Clear();
            foreach (TurnUnit u in orderScratch)
            {
                comic.order.Add(new ComicTurn { slot = u.slot, acted = u.acted });
                comic.cards[u.slot].speed = u.Speed;
                comic.cards[u.slot].speedChange = u.speedBonus;
            }
        }

        private void ShowStatuses(int slot)
        {
            TurnUnit rules = bySlot[slot].rules;
            ComicCard card = comic.cards[slot];
            card.tags.Clear();
            for (int i = 0; i < StatusTags.Length; i++)
                if (rules.Has((TurnStatus)i)) card.tags.Add(StatusTags[i]);
            card.stone = rules.Has(TurnStatus.Stone);
        }

        private void PopOnCard(string message, Combatant target, Color color, bool big)
        {
            int slot = ChroniclesTurnEngine.SlotFor(target.side, target.slot), stack = 0;
            foreach (ComicPopup p in comic.popups) if (p.slot == slot && p.age < .6f) stack++;
            comic.popups.Add(new ComicPopup { slot = slot, text = message, color = color, big = big, stack = stack % 3 });
        }

        private void DrawComic()
        {
            float aspect = cam.aspect > .2f ? cam.aspect : .5625f;
            comic.height = ComicSurface.HeightFor(ComicBattleView.Width, aspect);
            if (Application.isPlaying && Screen.height > 0)
            {
                // Keep cards and buttons clear of a notch or gesture bar.
                float design = comic.height / Screen.height;
                Rect safe = Screen.safeArea;
                comic.topInset = Mathf.Clamp((Screen.height - safe.yMax) * design, 0f, 140f);
                comic.bottomInset = Mathf.Clamp(safe.yMin * design, 0f, 100f);
            }
            comic.round = RoundNumber; comic.speed = Speed; comic.paused = Paused;
            comic.banner = bannerText; comic.bannerProgress = bannerT / 2.2f;
            comic.footer = raidMode ? RaidDamageScore >= 10000 ? RaidDamageScore / 1000 + "K" : RaidDamageScore.ToString() : "";
            comic.Draw(comicSurface.Begin());
            comicSurface.Show(cam, ComicBattleView.Width, comic.height);
        }

        /// <summary>Handles taps on the comic screen's buttons. True when the player leaves the battle.</summary>
        public bool DrawComicControls()
        {
            Matrix4x4 before = GUI.matrix;
            GUI.matrix = ComicSurface.ScreenMatrix(ComicBattleView.Width, Screen.width, Screen.height);
            if (Pressed(ComicButton.Speed)) Speed = Speed == 1f ? 2f : 1f;
            if (Pressed(ComicButton.Pause)) Paused = !Paused;
            if (Pressed(ComicButton.Skip)) { Speed = 8f; Paused = false; }
            bool leave = Pressed(ComicButton.Leave);
            GUI.matrix = before;
            return leave;
        }

        private bool Pressed(ComicButton button)
        { return GUI.Button(comic.ButtonRect(button), GUIContent.none, GUIStyle.none); }
    }
}

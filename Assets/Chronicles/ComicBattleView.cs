using System.Collections.Generic;
using UnityEngine;

namespace MythicChronicles
{
    /// <summary>What the battle screen shows for one of the twelve slots.</summary>
    public sealed class ComicCard
    {
        public bool present, alive = true, enemy, boss;
        public string heroId, name;
        public HeroElement element;
        public Texture art;
        /// <summary>Width over height.</summary>
        public float artAspect = 1f;
        public Color rarity = Color.white;
        /// <summary>Shares of max HP, except energy, which is a share of a full bar.</summary>
        public float hp = 1f, trailingHp = 1f, shield, energy;
        public int speed, speedChange;
        /// <summary>1 when a hit lands, falling to 0.</summary>
        public float shock;
        /// <summary>0 when just defeated, rising to 1.</summary>
        public float fallen;
        /// <summary>0 off screen, 1 in place.</summary>
        public float entered = 1f;
        public bool stone;
        public readonly List<string> tags = new List<string>();
    }

    public sealed class ComicCast
    {
        public int actor = -1;
        public TurnActionKind kind;
        public AbilityEffect? effect;
        public string name = "";
        public readonly List<int> targets = new List<int>();
        /// <summary>Others the blow spreads to from the first target.</summary>
        public readonly List<int> echoes = new List<int>();
        /// <summary>Seconds: since the turn began, when the blow lands, when the turn ends.</summary>
        public float time, impact = .5f, duration = 1f;
        public Texture splash;
        public float splashAspect = 1f;
        public bool Ultimate { get { return kind == TurnActionKind.Ultimate; } }
    }

    public sealed class ComicPopup
    {
        public int slot, stack;
        public string text;
        public Color color;
        public bool big;
        public float age, life = 1f;
    }

    public struct ComicTurn { public int slot; public bool acted; }

    public enum ComicButton { Speed, Pause, Skip, Leave }

    /// <summary>
    /// The 6v6 battle screen: leaning comic cards around an open battlefield, with the
    /// turn order down the right side. Everything is drawn from the fields below.
    /// </summary>
    public sealed class ComicBattleView
    {
        /// <summary>Design width. The height follows the phone's shape.</summary>
        public const float Width = 911f;
        /// <summary>Seconds after the blow before it reaches an echo.</summary>
        public const float EchoDelay = .2f;
        private const float Field = 778f, Rail = Width - Field;
        private static readonly Color Gold = new Color(1f, .83f, .47f), Ice = new Color(.38f, .93f, 1f),
            Red = new Color(1f, .29f, .36f), Night = new Color(.016f, .035f, .106f), Ink = new Color(.03f, .03f, .09f);

        // Where the dividers cross the top and bottom of each card row.
        private static readonly float[,] Dividers =
        {
            { 318f, 584f, 236f, 502f }, { 300f, 566f, 222f, 488f },
            { 296f, 560f, 218f, 482f }, { 290f, 552f, 214f, 474f }
        };

        public readonly ComicCard[] cards = new ComicCard[ChroniclesTurnEngine.UnitCount];
        public readonly ComicCast cast = new ComicCast();
        public readonly List<ComicPopup> popups = new List<ComicPopup>();
        public readonly List<ComicTurn> order = new List<ComicTurn>();
        public Texture background;
        /// <summary>Width over height of the background picture.</summary>
        public float backgroundAspect = .6f;
        public float height = 1727f, topInset, bottomInset;
        public int round = 1, maxRounds = 20;
        public float speed = 1f;
        public bool paused;
        public string banner = "", footer = "";
        /// <summary>0..1 through the banner; anything else hides it.</summary>
        public float bannerProgress = -1f;
        public float time, shake;

        private readonly float[] rows = new float[6];
        private readonly Vector2[][] shapes = new Vector2[ChroniclesTurnEngine.UnitCount][];
        private readonly List<int> distinct = new List<int>();

        public ComicBattleView()
        {
            for (int i = 0; i < cards.Length; i++) { cards[i] = new ComicCard(); shapes[i] = new Vector2[4]; }
        }

        private static int RowOf(int slot) { return slot >= 9 ? 0 : slot >= 6 ? 1 : slot >= 3 ? 2 : 3; }

        private float Charge
        {
            get
            {
                float lead = Mathf.Max(.1f, cast.impact);
                return ComicEffects.Smooth(cast.time / (lead * .45f)) * (1f - ComicEffects.Smooth((cast.time - lead * .82f) / (lead * .3f)));
            }
        }

        /// <summary>How far the middle opens for an ultimate's splash art.</summary>
        private float Opening
        {
            get
            {
                if (!cast.Ultimate || cast.actor < 0) return 0f;
                return ComicEffects.Smooth(cast.time / .22f) * (1f - ComicEffects.Smooth((cast.time - cast.impact * .8f) / .3f));
            }
        }

        private void Arrange(float opening)
        {
            float full = height - topInset - bottomInset, card = full * Mathf.Lerp(.2f, .163f, opening);
            rows[0] = topInset; rows[1] = topInset + card; rows[2] = topInset + card * 2f;
            rows[5] = height - bottomInset; rows[4] = rows[5] - card; rows[3] = rows[5] - card * 2f;
            for (int slot = 0; slot < cards.Length; slot++)
            {
                int row = RowOf(slot), col = slot % 3;
                float top = rows[row < 2 ? row : row + 1], bottom = rows[(row < 2 ? row : row + 1) + 1];
                float l0 = col == 0 ? 0f : Dividers[row, col - 1], r0 = col == 2 ? Field : Dividers[row, col];
                float l1 = col == 0 ? 0f : Dividers[row, col + 1], r1 = col == 2 ? Field : Dividers[row, col + 2];
                const float gap = 4f;
                Vector2[] q = shapes[slot];
                q[0] = new Vector2(l0 + gap, top + gap); q[1] = new Vector2(r0 - gap, top + gap);
                q[2] = new Vector2(r1 - gap, bottom - gap); q[3] = new Vector2(l1 + gap, bottom - gap);
                Vector2 move = Offset(slot);
                float swell = 1f;
                if (slot == cast.actor && cast.kind != TurnActionKind.Skip) swell += .045f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(cast.time / Mathf.Max(.1f, cast.impact)));
                Vector2 middle = (q[0] + q[1] + q[2] + q[3]) * .25f;
                for (int i = 0; i < 4; i++) q[i] = middle + (q[i] - middle) * swell + move;
            }
        }

        private Vector2 Offset(int slot)
        {
            ComicCard card = cards[slot];
            float inward = card.enemy ? 1f : -1f;
            Vector2 move = new Vector2(0f, -inward * (1f - ComicEffects.Smooth(card.entered)) * height * .5f);
            if (card.shock > 0f && card.alive) move += new Vector2(Mathf.Sin(card.shock * 26f) * 13f * card.shock, -inward * 12f * card.shock);
            if (slot == cast.actor && cast.kind == TurnActionKind.Basic)
            {
                // Pull back, then strike towards the middle.
                float p = Mathf.Max(0f, cast.time) / Mathf.Max(.1f, cast.impact);
                move.y += inward * (p < .45f ? -14f * Mathf.Sin(p / .45f * Mathf.PI) : p < 1.7f ? 46f * Mathf.Sin((p - .45f) / 1.25f * Mathf.PI) : 0f);
            }
            if (!card.alive) move.y -= inward * 9f * ComicEffects.Smooth(card.fallen);
            return move;
        }

        private Vector2 Centre(int slot)
        {
            Vector2[] q = shapes[slot];
            return (q[0] + q[1] + q[2] + q[3]) * .25f;
        }

        private float Radius(int slot)
        {
            Vector2[] q = shapes[slot];
            return Mathf.Min(q[3].y - q[0].y, q[1].x - q[0].x) * .43f;
        }

        public Rect ButtonRect(ComicButton button)
        {
            float x = Field + 10f, w = Rail - 20f;
            switch (button)
            {
                case ComicButton.Speed: return new Rect(x, topInset + 18f, w, 78f);
                case ComicButton.Pause: return new Rect(x, topInset + 108f, w, 78f);
                case ComicButton.Skip: return new Rect(x, height - bottomInset - 186f, w, 78f);
                default: return new Rect(x, height - bottomInset - 96f, w, 78f);
            }
        }

        public void Draw(ComicCanvas g)
        {
            float opening = Opening;
            bool acting = cast.actor >= 0 && cast.kind != TurnActionKind.Skip;
            bool cinematic = acting && cast.kind != TurnActionKind.Basic;
            distinct.Clear();
            foreach (int t in cast.targets) if (!distinct.Contains(t)) distinct.Add(t);
            Arrange(opening);

            g.Box(0f, 0f, Width, height, Night);
            g.Push();
            if (shake > 0f) g.Translate(Mathf.Sin(time * 91f) * shake * 16f, Mathf.Cos(time * 77f) * shake * 16f);
            Middle(g, opening);
            float hush = cinematic ? ComicEffects.Smooth(cast.time / .2f) * (1f - ComicEffects.Smooth((cast.time - cast.duration + .25f) / .25f)) : 0f;
            for (int pass = 0; pass < 2; pass++)
                for (int slot = 0; slot < cards.Length; slot++)
                    if ((slot == cast.actor) == (pass == 1))
                        Card(g, slot, slot == cast.actor || distinct.Contains(slot) || cast.echoes.Contains(slot) ? 0f : hush * (cast.Ultimate ? .55f : .35f));
            if (acting) Effects(g);
            foreach (ComicPopup p in popups) Popup(g, p);
            if (acting && cast.kind != TurnActionKind.Basic && !(cast.Ultimate && opening > .3f)) SkillName(g);
            g.Pop();
            Banner(g);
            DrawRail(g);
        }

        // ---- Middle

        /// <summary>Texture area that fills a box without stretching, centred on the given point.</summary>
        private static Rect Cover(float pictureAspect, float boxAspect, float focusX, float focusY)
        {
            float w = 1f, h = 1f;
            if (pictureAspect > boxAspect) w = boxAspect / pictureAspect; else h = pictureAspect / boxAspect;
            return new Rect(Mathf.Clamp(focusX - w * .5f, 0f, 1f - w), Mathf.Clamp(focusY - h * .5f, 0f, 1f - h), w, h);
        }

        private void Middle(ComicCanvas g, float opening)
        {
            float top = rows[2] - 6f, bottom = rows[3] + 6f, h = bottom - top;
            var box = new[] { new Vector2(0f, top), new Vector2(Field, top), new Vector2(Field, bottom), new Vector2(0f, bottom) };
            if (background != null)
                g.Picture(background, box, Cover(backgroundAspect, Field / h, .5f, .5f), Color.white);
            else g.Box(0f, top, Field, h, new Color(.13f, .08f, .3f), new Color(.05f, .04f, .16f));
            g.Box(0f, top, Field, h * .5f, new Color(.02f, .02f, .1f, .45f), new Color(.02f, .02f, .1f, .05f));
            g.Box(0f, top + h * .5f, Field, h * .5f, new Color(.02f, .02f, .1f, .05f), new Color(.02f, .02f, .1f, .5f));
            for (int j = 0; j < 22; j++)
                g.Glow(new Vector2(Mathf.Repeat(j * 113f + 12f * time, Field), bottom - Mathf.Repeat(j * 33f + 38f * time, h)), 5f + j % 4 * 2f, Gold, .5f);
            if (opening <= .01f || cast.actor < 0) return;

            HeroEffectStyle style = Style(cast.actor);
            bool enemy = cards[cast.actor].enemy;
            if (cast.splash != null)
            {
                float slide = (1f - opening) * Field * (enemy ? 1f : -1f), lean = 46f;
                var frame = new[] { new Vector2(slide + (enemy ? lean : 0f), top + 8f), new Vector2(slide + Field, top + 8f),
                    new Vector2(slide + Field - (enemy ? 0f : lean), bottom - 8f), new Vector2(slide, bottom - 8f) };
                float drift = .02f * Mathf.Sin(time * 1.4f);
                g.Picture(cast.splash, frame, Cover(cast.splashAspect, Field / Mathf.Max(1f, h - 16f), .5f + drift, .34f), ComicCanvas.Tint(Color.white, opening));
                // Speed lines rushing past the hero.
                for (int i = 0; i < 16; i++)
                {
                    float y = top + h * Mathf.Repeat(i * .383f, 1f), x = Mathf.Repeat(i * 271f + time * 1700f * (enemy ? -1f : 1f), Field + 400f) - 200f;
                    g.Line(new Vector2(x, y), new Vector2(x + 210f, y - 14f), 2f, 9f, ComicCanvas.Tint(style.main, 0f), ComicCanvas.Tint(i % 2 == 0 ? style.main : Color.white, .5f * opening), ComicCanvas.Ink.Glow);
                }
                g.Outline(frame, 12f, ComicCanvas.Tint(style.main, opening));
                g.Outline(frame, 4f, ComicCanvas.Tint(Color.white, opening * .8f));
            }
            Rect area = new Rect(0f, top, Field, h);
            ComicEffects.Field(g, style, area, opening * (cast.splash != null ? .6f : 1f), time);
            // The ultimate's name across the splash.
            float ribbon = bottom - 78f;
            g.Slant(-40f, ribbon - 42f, Field + 60f, 84f, 30f, new Color(.02f, .01f, .06f, .82f * opening), new Color(.02f, .01f, .06f, .55f * opening));
            g.Line(new Vector2(0f, ribbon - 42f), new Vector2(Field, ribbon - 42f), 5f, ComicCanvas.Tint(style.accent, opening));
            g.Line(new Vector2(0f, ribbon + 42f), new Vector2(Field, ribbon + 42f), 5f, ComicCanvas.Tint(style.accent, opening));
            g.Text(cast.name.ToUpperInvariant(), Field * .5f, ribbon, 60f, ComicCanvas.Tint(new Color(1f, .95f, .8f), opening), .5f, 4f, Field - 70f, .2f);
        }

        // ---- Cards

        private HeroEffectStyle Style(int slot) { return HeroEffectCatalog.For(cards[slot].heroId, cards[slot].element); }

        private static Vector2 Side(Vector2[] q, bool right, float t) { return right ? Vector2.Lerp(q[1], q[2], t) : Vector2.Lerp(q[0], q[3], t); }

        // Fills the part of a card between two heights, following its leaning sides.
        private static void Band(ComicCanvas g, Vector2[] q, float from, float to, Color top, Color bottom)
        { g.Fill(Side(q, false, from), Side(q, true, from), Side(q, true, to), Side(q, false, to), top, bottom); }

        private void Card(ComicCanvas g, int slot, float dim)
        {
            ComicCard card = cards[slot];
            if (!card.present || card.entered <= 0f) return;
            Vector2[] q = shapes[slot];
            Vector2 centre = Centre(slot);
            float h = q[3].y - q[0].y, wide = Mathf.Max(q[1].x, q[2].x) - Mathf.Min(q[0].x, q[3].x);
            float dead = card.alive ? 0f : ComicEffects.Smooth(card.fallen);
            g.Fill(q, Ink);
            Color tint = Color.Lerp(Color.white, new Color(.26f, .27f, .36f), dead);
            if (card.stone && card.alive) tint = new Color(.55f, .57f, .6f);
            tint = Color.Lerp(tint, new Color(.24f, .24f, .34f), dim); tint.a = 1f;
            if (card.art != null)
            {
                float breathe = 1f - .035f * (.5f + .5f * Mathf.Sin(time * 1.1f + slot * 1.7f)) * (card.alive ? 1f : 0f);
                Rect uv = Cover(card.artAspect, wide / Mathf.Max(1f, h), .5f, .3f);
                uv = new Rect(uv.x + uv.width * (1f - breathe) * .5f, uv.y + uv.height * (1f - breathe) * .3f, uv.width * breathe, uv.height * breathe);
                g.Picture(card.art, q, uv, tint);
            }
            else
            {
                Color a = Style(slot).main * .55f, b = Style(slot).main * .15f; a.a = b.a = 1f;
                Band(g, q, 0f, 1f, Color.Lerp(a, Ink, dead), b);
                HeroEffectStyle style = Style(slot);
                g.Glow(centre - new Vector2(0f, h * .1f), h * .4f, style.main, (1f - dead) * .7f);
                ComicEffects.Emblem(g, style.ultimateMotif, style.ultimateCount, centre - new Vector2(0f, h * .1f), h * .24f, time * .3f, style.main, style.accent, (1f - dead) * .9f);
            }
            if (card.stone && card.alive)
                for (int i = 0; i < 4; i++)
                    g.Line(new Vector2(centre.x + (i - 1.5f) * 46f, q[0].y + h * .16f), new Vector2(centre.x + (i - 1.8f) * 40f + 30f * (i % 2), q[3].y - h * .3f), 4f, 1f, new Color(.1f, .1f, .12f, .8f), new Color(.1f, .1f, .12f, .2f), ComicCanvas.Ink.Paint);
            if (card.shock > 0f && card.alive) g.Fill(q[0], q[1], q[2], q[3], new Color(1f, .3f, .25f, card.shock * .4f), new Color(1f, .6f, .5f, card.shock * .55f), ComicCanvas.Ink.Glow);

            Band(g, q, .56f, 1f, new Color(.01f, .01f, .05f, 0f), new Color(.01f, .01f, .05f, .92f));
            if (card.alive) Bars(g, slot, card, q, h);
            else g.Text("KO", centre.x, centre.y, 84f, new Color(1f, .42f, .42f, dead), .5f, 6f, 0f, .18f);

            bool actor = slot == cast.actor, target = cast.kind != TurnActionKind.Skip && distinct.Contains(slot);
            if (actor)
            {
                float pulse = .75f + .25f * Mathf.Sin(time * 9f);
                g.Outline(q, 34f, ComicCanvas.Tint(Gold, .55f * pulse), ComicCanvas.Ink.Glow);
                g.Outline(q, 11f, Gold);
                g.Outline(q, 3.5f, new Color(1f, 1f, .9f));
            }
            else
            {
                g.Outline(q, 8f, Ink);
                g.Outline(q, 4f, Color.Lerp(card.boss ? Gold : card.rarity, new Color(.2f, .2f, .28f), Mathf.Max(dead, dim * .6f)));
                if (target && cast.time < cast.impact + .3f)
                    g.Outline(q, 9f, ComicCanvas.Tint(cards[cast.actor].enemy == card.enemy ? new Color(.45f, 1f, .6f) : Red, .55f + .35f * Mathf.Sin(time * 14f)));
            }
            if (card.boss && card.alive)
            {
                // Just above the name: faces are at the top of a card.
                float bx = (Side(q, false, .9f).x + Side(q, true, .9f).x) * .5f, by = q[3].y - 103f;
                g.Slant(bx - 60f, by - 17f, 112f, 34f, 8f, new Color(.55f, .1f, .1f, .95f), new Color(.3f, .03f, .06f, .95f));
                g.Text("BOSS", bx, by, 24f, Gold);
            }
        }

        private void Bars(ComicCanvas g, int slot, ComicCard card, Vector2[] q, float h)
        {
            Vector2 left = Side(q, false, .9f), right = Side(q, true, .9f);
            float w = Mathf.Min(212f, right.x - left.x - 44f), x = (left.x + right.x) * .5f - w * .5f, y = q[3].y - 50f, lean = 5f;
            g.Text(card.name, x + w * .5f, y - 19f, 23f, new Color(1f, .96f, .86f), .5f, 2.5f, w);
            g.Slant(x - 4f, y - 4f, w + 8f, 36f, lean + 1f, new Color(.62f, .5f, .3f), new Color(.3f, .22f, .14f));
            g.Slant(x - 1.5f, y - 1.5f, w + 3f, 31f, lean, new Color(.05f, .04f, .1f), new Color(.09f, .06f, .13f));
            float hp = Mathf.Clamp01(card.hp), trail = Mathf.Clamp01(card.trailingHp);
            if (trail > hp) g.Slant(x, y, w * trail, 16f, lean * .5f, new Color(1f, .95f, .8f), new Color(1f, .75f, .5f));
            Color bright = card.enemy ? new Color(1f, .36f, .42f) : new Color(.5f, 1f, .52f), deep = card.enemy ? new Color(.74f, .06f, .17f) : new Color(.1f, .62f, .24f);
            if (hp > 0f) g.Slant(x, y, w * hp, 16f, lean * .5f, bright, deep);
            if (hp > 0f) g.Slant(x + 1.5f, y + 1.5f, w * hp - 1f, 4f, 1f, new Color(1f, 1f, 1f, .55f), new Color(1f, 1f, 1f, .1f));
            if (card.shield > .001f)
            {
                float s = Mathf.Clamp01(card.shield);
                g.Slant(x, y - 1f, w * s, 7f, 2f, new Color(.85f, 1f, 1f), Ice);
                g.Outline(q, 7f, ComicCanvas.Tint(Ice, .35f + .15f * Mathf.Sin(time * 3f + slot)), ComicCanvas.Ink.Glow);
            }
            float energy = Mathf.Clamp01(card.energy);
            bool ready = energy >= .999f;
            Color charge = ready ? Color.Lerp(Gold, Color.white, .5f + .5f * Mathf.Sin(time * 8f)) : new Color(1f, .74f, .22f);
            if (energy > 0f) g.Slant(x - 1f, y + 19f, w * energy, 8f, 2f, charge, ready ? Gold : new Color(.85f, .45f, .08f));
            if (ready) g.Line(new Vector2(x, y + 23f), new Vector2(x + w, y + 23f), 30f, ComicCanvas.Tint(Gold, .4f), ComicCanvas.Ink.Glow);
            float ty = q[0].y + 18f, tx = Side(q, true, .06f).x - 12f;
            for (int i = 0; i < card.tags.Count && i < 4; i++)
            {
                float tw = g.Measure(card.tags[i], 19f) + 20f;
                g.Box(tx - tw, ty, tw, 27f, new Color(.03f, .03f, .1f, .86f));
                g.Text(card.tags[i], tx - tw * .5f, ty + 13.5f, 19f, TagColor(card.tags[i]));
                ty += 31f;
            }
        }

        private static Color TagColor(string tag)
        {
            switch (tag)
            {
                case "BURN": return new Color(1f, .55f, .25f);
                case "FAST": case "RALLY": case "TAUNT": case "THORNS": case "REGEN": return new Color(.55f, 1f, .62f);
                case "SLOW": return new Color(.6f, .82f, 1f);
                default: return new Color(.86f, .66f, 1f);
            }
        }

        // ---- Effects

        private void Effects(ComicCanvas g)
        {
            HeroEffectStyle style = Style(cast.actor);
            bool ultimate = cast.Ultimate, basic = cast.kind == TurnActionKind.Basic;
            EffectPath path = style.Path(ultimate);
            Vector2 from = Centre(cast.actor);
            if (!basic) ComicEffects.Charge(g, style, ultimate, from, Radius(cast.actor), Charge, cast.time);
            float flight = ultimate ? .5f : basic ? .2f : .36f;
            int strikes = cast.effect == AbilityEffect.TripleStrike ? 3 : 1;
            bool gentle = Gentle(cast.effect);
            for (int i = 0; i < distinct.Count; i++)
            {
                int slot = distinct[i];
                Vector2 to = Centre(slot);
                for (int k = 0; k < strikes; k++)
                {
                    float land = cast.impact + k * .12f, v = (cast.time - land + flight) / flight, after = cast.time - land;
                    float alpha = Mathf.Clamp01(v * 5f) * (1f - ComicEffects.Smooth(after / .26f));
                    if (v > 0f && alpha > 0f && slot != cast.actor)
                    {
                        if (basic) ComicEffects.Cross(g, style, EffectPath.Slash, false, from, to, v, alpha * .7f, time, slot);
                        else if (gentle) ComicEffects.Cross(g, style, path == EffectPath.Notes || path == EffectPath.Feathers ? path : EffectPath.Petals, false, from, to, v, alpha, time, slot);
                        else ComicEffects.Cross(g, style, path, ultimate, from, to, v, alpha, time, slot + k * 5);
                    }
                    ComicEffects.Impact(g, style, path, cast.effect, ultimate, to, Radius(slot), after, time, slot * 7 + k * 3);
                }
            }
            if (distinct.Count > 0)
                foreach (int slot in cast.echoes)
                {
                    Vector2 near = Centre(distinct[0]), far = Centre(slot);
                    float after = cast.time - cast.impact - EchoDelay, v = after / EchoDelay + 1f;
                    float alpha = Mathf.Clamp01(v * 5f) * (1f - ComicEffects.Smooth(after / .22f));
                    if (v > 0f) ComicEffects.Cross(g, style, path, false, near, far, v, alpha, time, slot);
                    ComicEffects.Impact(g, style, path, cast.effect, false, far, Radius(slot) * .85f, after, time, slot * 7);
                }
            if (ultimate)
            {
                // A white-hot frame as the blow lands.
                float flash = 1f - Mathf.Abs(cast.time - cast.impact) / .12f;
                if (flash > 0f) g.Fill(new Vector2(0f, 0f), new Vector2(Field, 0f), new Vector2(Field, height), new Vector2(0f, height), ComicCanvas.Tint(style.main, flash * .5f), ComicCanvas.Tint(style.accent, flash * .5f), ComicCanvas.Ink.Glow);
            }
        }

        private static bool Gentle(AbilityEffect? e)
        {
            return e == AbilityEffect.HealLowest || e == AbilityEffect.HealTeam || e == AbilityEffect.ShieldTeam || e == AbilityEffect.ShieldSelf ||
                e == AbilityEffect.TauntGuard || e == AbilityEffect.Rally || e == AbilityEffect.EnergizeTeam;
        }

        private void SkillName(ComicCanvas g)
        {
            float a = Mathf.Clamp01(cast.time / .12f) * (1f - ComicEffects.Smooth((cast.time - cast.duration + .3f) / .25f));
            if (a <= 0f || cast.name.Length == 0) return;
            Vector2[] q = shapes[cast.actor];
            float size = 34f, w = Mathf.Min(420f, g.Measure(cast.name, size)) + 44f, y = q[0].y + 36f;
            float x = Mathf.Clamp(Centre(cast.actor).x, w * .5f + 12f, Field - w * .5f - 12f);
            Color main = Style(cast.actor).main;
            g.Slant(x - w * .5f, y - 25f, w, 50f, 12f, new Color(.03f, .02f, .09f, .9f * a), new Color(main.r * .35f, main.g * .35f, main.b * .35f, .9f * a));
            g.Line(new Vector2(x - w * .5f, y + 25f), new Vector2(x + w * .5f, y + 25f), 5f, ComicCanvas.Tint(main, a));
            g.Text(cast.name, x + 6f, y, size, ComicCanvas.Tint(new Color(1f, .95f, .8f), a), .5f, 3f, w - 36f, .15f);
        }

        private void Popup(ComicCanvas g, ComicPopup p)
        {
            if (p.slot < 0 || p.slot >= cards.Length || p.age < 0f || p.age >= p.life) return;
            float t = p.age / p.life, pop = 1f + .7f * Mathf.Pow(1f - Mathf.Clamp01(p.age / .16f), 2f), a = 1f - ComicEffects.Smooth((t - .68f) / .32f);
            Vector2 at = Centre(p.slot) + new Vector2(0f, -22f - 58f * ComicEffects.Smooth(t) + p.stack * 48f);
            at.x = Mathf.Clamp(at.x, 90f, Field - 90f);
            g.Text(p.text, at.x, at.y, (p.big ? 66f : 46f) * pop, ComicCanvas.Tint(p.color, a), .5f, p.big ? 5f : 4f, 330f, p.big ? .16f : 0f);
        }

        private void Banner(ComicCanvas g)
        {
            if (bannerProgress < 0f || bannerProgress >= 1f || string.IsNullOrEmpty(banner)) return;
            float show = ComicEffects.Smooth(bannerProgress / .16f) * (1f - ComicEffects.Smooth((bannerProgress - .8f) / .2f));
            float y = (rows[2] + rows[3]) * .5f, x = Mathf.Lerp(-Field, 0f, ComicEffects.Smooth(bannerProgress / .18f)) + Field * ComicEffects.Smooth((bannerProgress - .82f) / .18f);
            g.Slant(x - 30f, y - 62f, Field + 60f, 124f, 26f, new Color(.03f, .04f, .16f, .93f * show), new Color(.12f, .06f, .24f, .93f * show));
            g.Line(new Vector2(x, y - 62f), new Vector2(x + Field, y - 62f), 7f, ComicCanvas.Tint(Gold, show));
            g.Line(new Vector2(x, y + 62f), new Vector2(x + Field, y + 62f), 7f, ComicCanvas.Tint(Gold, show));
            g.Text(banner, x + Field * .5f, y, 68f, ComicCanvas.Tint(new Color(1f, .9f, .62f), show), .5f, 4f, Field - 80f, .18f);
        }

        // ---- Right rail

        private void Button(ComicCanvas g, ComicButton button)
        {
            Rect r = ButtonRect(button);
            Vector2 c = r.center;
            const float lean = 9f;
            g.Slant(r.x, r.y, r.width - lean, r.height, lean, new Color(.12f, .5f, 1f), new Color(.08f, .28f, .75f));
            g.Slant(r.x + 4f, r.y + 4f, r.width - lean - 8f, r.height - 8f, lean, new Color(.05f, .17f, .42f), new Color(.02f, .07f, .22f));
            switch (button)
            {
                case ComicButton.Speed: g.Text("x" + Mathf.Clamp(Mathf.RoundToInt(speed), 1, 9), c.x, c.y, 44f, Color.white, .5f, 0f, 0f, .15f); break;
                case ComicButton.Pause:
                    if (paused) Arrow(g, c + new Vector2(2f, 0f), 19f);
                    else { g.Box(c.x - 14f, c.y - 18f, 10f, 36f, Color.white); g.Box(c.x + 5f, c.y - 18f, 10f, 36f, Color.white); }
                    break;
                case ComicButton.Skip: Arrow(g, c - new Vector2(13f, 0f), 17f); Arrow(g, c + new Vector2(13f, 0f), 17f); break;
                default:
                    g.Line(c + new Vector2(-15f, -15f), c + new Vector2(15f, 15f), 9f, new Color(1f, .62f, .62f));
                    g.Line(c + new Vector2(-15f, 15f), c + new Vector2(15f, -15f), 9f, new Color(1f, .62f, .62f));
                    break;
            }
        }

        private static void Arrow(ComicCanvas g, Vector2 c, float s)
        { g.Polygon(new[] { c + new Vector2(-s * .7f, -s), c + new Vector2(s, 0f), c + new Vector2(-s * .7f, s) }, Color.white); }

        private void DrawRail(ComicCanvas g)
        {
            float middle = Field + Rail * .5f;
            g.Box(Field, 0f, Rail, height, new Color(.035f, .08f, .19f), new Color(.02f, .035f, .11f));
            g.Line(new Vector2(Field, 0f), new Vector2(Field, height), 7f, Gold);
            Button(g, ComicButton.Speed); Button(g, ComicButton.Pause);
            float y = topInset + 212f;
            g.Text("ROUND", middle, y, 26f, new Color(.72f, .86f, 1f));
            g.Text(round.ToString(), middle, y + 42f, 56f, Gold, .5f, 3f);
            g.Text("/ " + maxRounds, middle, y + 82f, 21f, new Color(.6f, .7f, .85f));

            float top = y + 122f, bottom = ButtonRect(ComicButton.Skip).y - (footer.Length > 0 ? 74f : 18f);
            if (order.Count > 0)
            {
                float step = Mathf.Min(98f, (bottom - top) / Mathf.Max(8, order.Count)), r = Mathf.Min(37f, step * .39f);
                g.Line(new Vector2(Field + 48f, top + step * .5f), new Vector2(Field + 48f, top + step * (order.Count - .5f)), 5f, new Color(.75f, .6f, .3f, .8f));
                for (int i = 0; i < order.Count; i++) Turn(g, order[i], i, top + step * (i + .5f), r, step);
            }
            if (footer.Length > 0)
            {
                g.Text("BOSS DMG", middle, bottom + 20f, 21f, new Color(.72f, .86f, 1f), .5f, 0f, Rail - 16f);
                g.Text(footer, middle, bottom + 48f, 30f, Gold, .5f, 0f, Rail - 16f);
            }
            Button(g, ComicButton.Skip); Button(g, ComicButton.Leave);
        }

        private void Turn(ComicCanvas g, ComicTurn turn, int index, float y, float r, float step)
        {
            ComicCard card = cards[turn.slot];
            bool now = index == 0 && turn.slot == cast.actor;
            Vector2 at = new Vector2(Field + 48f, y);
            if (now) g.Box(Field + 5f, y - step * .48f, Rail - 5f, step * .96f, new Color(.5f, .35f, .08f, .95f), new Color(.25f, .15f, .04f, .95f));
            float shade = turn.acted && !now ? .42f : 1f;
            Color edge = now ? Gold : card.enemy ? Red : Ice;
            g.Disc(at, r + 5f, Color.Lerp(Ink, edge, shade), Color.Lerp(Ink, edge, shade));
            if (card.art != null)
                g.PictureDisc(card.art, at, r, new Rect(.24f, .06f, .52f, .52f), new Color(shade, shade, shade, 1f));
            else { Color plain = Style(turn.slot).main * .5f * shade; plain.a = 1f; g.Disc(at, r, plain, plain); }
            Color speedColor = card.speedChange > 0 ? new Color(.5f, 1f, .6f) : card.speedChange < 0 ? new Color(1f, .5f, .5f) : Color.white;
            speedColor.a = shade < 1f ? .55f : 1f;
            g.Text(card.speed.ToString(), Field + 109f, y + 1f, 29f, speedColor, .5f, 2.5f, 38f);
            if (card.speedChange != 0)
            {
                float d = card.speedChange > 0 ? -1f : 1f;
                Vector2 tip = new Vector2(Field + 108f, y + d * 32f);
                g.Line(tip, tip + new Vector2(-10f, -d * 10f), 6f, speedColor); g.Line(tip, tip + new Vector2(10f, -d * 10f), 6f, speedColor);
            }
        }
    }
}

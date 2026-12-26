using System;
using System.Collections.Generic;
using UnityEngine;

namespace MythicChronicles
{
    /// <summary>
    /// Draws a hero's cast on a ComicCanvas: the charge around the caster, the crossing
    /// to each target and the impact. Stateless, so the same moment always looks the same.
    /// </summary>
    public static class ComicEffects
    {
        private const float Tau = Mathf.PI * 2f;
        private const ComicCanvas.Ink Light = ComicCanvas.Ink.Glow;
        private static readonly List<Vector2> points = new List<Vector2>(40);

        public static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
        private static float Noise(int i) { return Mathf.Repeat(Mathf.Sin(i * 47.127f) * 712.43f, 1f); }
        private static Vector2 Polar(float angle, float radius) { return new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius); }
        private static Color A(Color c, float alpha) { return ComicCanvas.Tint(c, Mathf.Clamp01(alpha)); }

        private static void Beam(ComicCanvas g, Vector2 a, Vector2 b, float w, float end, Color color, float alpha)
        {
            g.Line(a, b, w * 3.6f, end * 3.6f, A(color, alpha * .3f), A(color, alpha * .3f), Light);
            g.Line(a, b, w * 1.3f, end * 1.3f, A(color, alpha * .9f), A(color, alpha * .9f), Light);
            g.Line(a, b, w * .5f, end * .5f, new Color(1f, 1f, 1f, alpha * .8f), new Color(1f, 1f, 1f, alpha * .8f), Light);
        }

        // Draws the stretch of a curve just behind a moving head.
        private static Vector2 Trail(ComicCanvas g, Func<float, Vector2> curve, float head, float tail, float width, Color color, float alpha)
        {
            points.Clear();
            for (int i = 0; i <= 22; i++) points.Add(curve(Mathf.Clamp01(head - tail * (1f - i / 22f))));
            g.Path(points, 0f, width * 3.4f, A(color, 0f), A(color, alpha * .34f), Light);
            g.Path(points, 0f, width * 1.25f, A(color, 0f), A(color, alpha), Light);
            g.Path(points, 0f, width * .5f, new Color(1f, 1f, 1f, 0f), new Color(1f, 1f, 1f, alpha * .85f), Light);
            return points[22];
        }

        private static void Shard(ComicCanvas g, Vector2 at, float angle, float length, float width, Color color, float alpha, ComicCanvas.Ink ink = Light)
        {
            Vector2 d = Polar(angle, 1f), n = new Vector2(-d.y, d.x) * width * .5f;
            Vector2 back = at - d * length * .3f, tip = at + d * length * .7f;
            g.Polygon(new[] { back, at + n, tip, at - n }, A(color, alpha), ink);
        }

        private static void Petal(ComicCanvas g, Vector2 root, float angle, float length, float width, Color color, float alpha)
        {
            Vector2 d = Polar(angle, length), n = new Vector2(-d.y, d.x).normalized * width;
            g.Polygon(new[] { root, root + d * .35f + n * .8f, root + d * .65f + n * .75f, root + d,
                root + d * .65f - n * .75f, root + d * .35f - n * .8f }, A(color, alpha * .55f), Light);
            g.Line(root, root + d * .92f, width * .5f, 0f, A(Color.white, alpha * .55f), A(color, alpha * .3f), Light);
        }

        private static void Star(ComicCanvas g, Vector2 p, float size, Color color, float alpha)
        {
            g.Line(p - new Vector2(size, 0f), p + new Vector2(size, 0f), size * .24f, A(color, alpha), Light);
            g.Line(p - new Vector2(0f, size * 1.35f), p + new Vector2(0f, size * 1.35f), size * .24f, A(color, alpha), Light);
            g.Glow(p, size * 1.2f, color, alpha * .7f);
        }

        private static void Flames(ComicCanvas g, Vector2 p, float radius, float time, int count, Color color, Color accent, float alpha)
        {
            for (int i = 0; i < count; i++)
            {
                float u = Mathf.Repeat(time * (1.1f + Noise(i) * .8f) + Noise(i + 40), 1f);
                Vector2 root = p + new Vector2((Noise(i + 9) * 2f - 1f) * radius, radius * (.75f - u * 1.7f));
                float size = radius * (.62f * (1f - u) + .12f);
                float sway = Mathf.Sin(time * 11f + i * 1.7f) * .35f;
                g.Glow(root, size, i % 3 == 0 ? accent : color, alpha * (1f - u) * .8f);
                Petal(g, root + new Vector2(0f, size * .4f), -Mathf.PI * .5f + sway, size * 1.5f, size * .3f, i % 2 == 0 ? accent : color, alpha * (1f - u));
            }
        }

        // From one point to another through jagged steps that jump a few times a second.
        private static void Lightning(ComicCanvas g, Vector2 a, Vector2 b, float width, float time, int seed, Color color, float alpha)
        {
            int beat = Mathf.FloorToInt(time * 22f) * 13 + seed * 7;
            Vector2 d = b - a, n = new Vector2(-d.y, d.x).normalized;
            float reach = Mathf.Min(70f, d.magnitude * .16f);
            points.Clear();
            const int steps = 11;
            for (int i = 0; i <= steps; i++)
            {
                float u = i / (float)steps, edge = Mathf.Sin(Mathf.PI * u);
                points.Add(a + d * u + n * (Noise(beat + i) - .5f) * 2f * reach * Mathf.Min(1f, edge * 2f));
            }
            g.Path(points, width * 5f, width * 4f, A(color, alpha * .28f), A(color, alpha * .28f), Light);
            g.Path(points, width * 1.5f, width, A(color, alpha), A(color, alpha), Light);
            g.Path(points, width * .6f, width * .4f, A(Color.white, alpha), A(Color.white, alpha), Light);
            for (int i = 2; i < steps; i += 3)
            {
                Vector2 fork = points[i] + d.normalized * (24f + 36f * Noise(beat + i * 3)) + n * (Noise(beat - i) - .5f) * 130f;
                g.Line(points[i], fork, width * .9f, 0f, A(color, alpha * .8f), A(color, 0f), Light);
            }
        }

        // ---- Emblem

        public static void Emblem(ComicCanvas g, EffectMotif motif, int count, Vector2 p, float s, float q, Color color, Color accent, float alpha)
        {
            if (alpha <= .01f || s <= 1f) return;
            float w = Mathf.Max(3f, s * .075f), spin = q * 1.6f;
            for (int i = 0; i < count; i++)
            {
                float f = (i + .5f) / count, a = spin + Tau * i / count, off = 2f * f - 1f;
                Vector2 v = Polar(a, s), side = p + new Vector2(off * s, 0f);
                Color c = i % 2 == 0 ? color : accent;
                switch (motif)
                {
                    case EffectMotif.Wings:
                        for (int k = -1; k <= 1; k += 2)
                        {
                            Vector2 tip = p + new Vector2(k * s * (.7f + f * 1.05f), s * (.55f - 1.5f * f) - s * .18f * Mathf.Sin(q * 5f));
                            Vector2 root = p + new Vector2(k * s * .18f, s * .15f);
                            float angle = Mathf.Atan2(tip.y - root.y, tip.x - root.x);
                            Petal(g, root, angle, (tip - root).magnitude, s * .13f, c, alpha);
                        }
                        break;
                    case EffectMotif.Sun:
                        Shard(g, p + v * .92f, a, s * (i % 2 == 0 ? .95f : .6f), s * .2f, c, alpha * .8f);
                        if (i == 0) { g.Ring(p, s * .6f, w * 1.5f, A(color, alpha), Light); g.Glow(p, s * .75f, accent, alpha * .8f); }
                        break;
                    case EffectMotif.Talons:
                        g.Arc(side + new Vector2(s * .55f, 0f), s * .95f, s * 1.25f, Mathf.PI * .68f, Mathf.PI * .66f, w * 3.2f, A(c, alpha), Light, true, .25f);
                        g.Arc(side + new Vector2(s * .55f, 0f), s * .95f, s * 1.25f, Mathf.PI * .72f, Mathf.PI * .58f, w, A(Color.white, alpha * .8f), Light, true, .25f);
                        break;
                    case EffectMotif.Fangs:
                        float shut = Mathf.Lerp(1.25f, .15f, Smooth(q * 1.8f));
                        Shard(g, side + new Vector2(0f, -s * shut), Mathf.PI * .5f, s * .9f, s * .3f, c, alpha);
                        Shard(g, side + new Vector2(0f, s * shut), -Mathf.PI * .5f, s * .9f, s * .3f, c, alpha);
                        break;
                    case EffectMotif.Moon:
                        g.Arc(p, s * (.6f + f * .5f), s * (.6f + f * .5f), a, 3.5f, w * 3f, A(c, alpha * .9f), Light, true);
                        if (i == 0) g.Glow(p, s * .7f, color, alpha * .5f);
                        break;
                    case EffectMotif.Coil:
                        points.Clear();
                        for (int j = 0; j <= 16; j++) { float u = j / 16f; points.Add(p + Polar(a + u * 3.1f, u * s * 1.25f)); }
                        g.Path(points, w * 3f, 0f, A(c, alpha * .35f), A(c, 0f), Light);
                        g.Path(points, w * 1.5f, w * .3f, A(c, alpha), A(c, alpha * .3f), Light);
                        break;
                    case EffectMotif.Lotus:
                        Petal(g, p + v * .12f, a, s, s * .24f, c, alpha);
                        break;
                    case EffectMotif.Portal:
                        float r = s * (.55f + f * .65f);
                        g.Arc(p, r * .72f, r, a, Tau, w * (i == 0 ? 1.8f : 1f), A(c, alpha), Light);
                        if (i == 0) g.Disc(p, r * .95f, new Color(.02f, .0f, .06f, alpha * .75f), new Color(.02f, 0f, .06f, 0f));
                        break;
                    case EffectMotif.Spear:
                        Vector2 low = side + new Vector2(0f, s * 1.1f), high = side - new Vector2(0f, s * (1.25f - .4f * Mathf.Abs(off)));
                        g.Line(low, high, w * .9f, w * .9f, A(c, 0f), A(c, alpha), Light);
                        Shard(g, high, -Mathf.PI * .5f, s * .55f, s * .24f, c, alpha);
                        break;
                    case EffectMotif.Shield:
                        Vector2 next = p + Polar(a + Tau / Mathf.Max(3, count), s);
                        if (count < 3) { g.Ring(p, s * (.7f + f * .5f), w * 1.4f, A(c, alpha), Light); break; }
                        g.Line(p + v, next, w * 1.5f, A(c, alpha), Light);
                        g.Fill(p, p + v, next, p, A(c, alpha * .22f), A(c, alpha * .02f), Light);
                        break;
                    case EffectMotif.Bolt:
                        Lightning(g, side - new Vector2(0f, s * 1.3f), p + new Vector2(off * s * .4f, s), w, q * 2f, i, c, alpha);
                        break;
                    case EffectMotif.Hammer:
                        Vector2 d = Polar(a + q * 2f, 1f), n = new Vector2(-d.y, d.x), end = p + d * s * 1.05f;
                        g.Line(p - d * s * .3f, end, w * 1.5f, A(accent, alpha), Light);
                        g.Fill(end - n * s * .45f - d * s * .2f, end + n * s * .45f - d * s * .2f, end + n * s * .45f + d * s * .2f, end - n * s * .45f + d * s * .2f, A(color, alpha), A(color, alpha * .7f), Light);
                        break;
                    case EffectMotif.Eye:
                        float open = .2f + .5f * Smooth(q * 3f), k2 = 1f + f * .5f;
                        g.Arc(p + new Vector2(0f, s * .5f * (1f - open)), s * 1.15f * k2, s * open * k2 + s * .3f, Mathf.PI * 1.08f, Mathf.PI * .84f, w * 1.6f, A(c, alpha), Light, true);
                        g.Arc(p - new Vector2(0f, s * .5f * (1f - open)), s * 1.15f * k2, s * open * k2 + s * .3f, Mathf.PI * .08f, Mathf.PI * .84f, w * 1.6f, A(c, alpha), Light, true);
                        if (i == 0) { g.Glow(p, s * .55f, color, alpha); Shard(g, p, Mathf.PI * .5f, s * .5f, s * .12f, Color.black, alpha * .8f, ComicCanvas.Ink.Paint); }
                        break;
                    case EffectMotif.Clock:
                        g.Line(p + v * .82f, p + v, w, A(c, alpha), Light);
                        if (i == 0)
                        {
                            g.Ring(p, s * 1.08f, w, A(color, alpha), Light);
                            g.Line(p, p + Polar(q * 9f, s * .8f), w * 1.2f, A(accent, alpha), Light);
                            g.Line(p, p + Polar(q * 2.4f, s * .5f), w * 1.6f, A(color, alpha), Light);
                        }
                        break;
                    case EffectMotif.Scales:
                        float tilt = .3f * Mathf.Sin(q * 6f) * (1f - q) * off;
                        Vector2 pivot = side + new Vector2(0f, s * (tilt - .35f));
                        g.Line(p - new Vector2(0f, s * .5f), pivot, w, A(color, alpha), Light);
                        g.Line(pivot, pivot + new Vector2(0f, s * .5f), w * .5f, A(accent, alpha), Light);
                        g.Arc(pivot + new Vector2(0f, s * .5f), s * .3f, s * .24f, 0f, Mathf.PI, w * 1.6f, A(accent, alpha), Light);
                        if (i == 0) g.Line(p - new Vector2(0f, s * .8f), p + new Vector2(0f, s * .9f), w * 1.3f, A(color, alpha), Light);
                        break;
                    default:
                        Star(g, p + v * (.7f + .3f * Mathf.Sin(i + q * 5f)), s * .22f, c, alpha);
                        break;
                }
            }
        }

        // ---- Charge

        public static void Charge(ComicCanvas g, HeroEffectStyle style, bool ultimate, Vector2 p, float radius, float amount, float time)
        {
            if (amount <= .01f) return;
            float s = radius * (.55f + .45f * amount);
            g.Glow(p, s * 1.9f, style.main, amount * (ultimate ? .8f : .5f));
            Emblem(g, style.Motif(ultimate), style.Count(ultimate), p, s, time, style.main, style.accent, amount * .9f);
            int sparks = ultimate ? 18 : 9;
            for (int i = 0; i < sparks; i++)
            {
                // Motes drawn into the caster.
                float u = Mathf.Repeat(time * 1.5f + Noise(i), 1f), a = i * 2.4f + time;
                Vector2 at = p + Polar(a, s * (2f - 1.5f * u));
                g.Line(at, p + Polar(a, s * (2.15f - 1.5f * u)), 5f, 1f, A(style.accent, amount * u), A(style.main, 0f), Light);
            }
        }

        // ---- Crossing

        /// <param name="v">0 as it leaves the caster, 1 as it lands.</param>
        public static void Cross(ComicCanvas g, HeroEffectStyle style, EffectPath path, bool ultimate, Vector2 from, Vector2 to, float v, float alpha, float time, int seed)
        {
            if (alpha <= .01f) return;
            Vector2 d = to - from, dir = d.normalized, n = new Vector2(-dir.y, dir.x);
            float power = ultimate ? 1.45f : 1f, head = Smooth(v);
            Color main = style.main, accent = style.accent;
            Func<float, float, float, Vector2> bend = (r, sideways, lift) =>
                from + d * r + n * sideways * Mathf.Sin(Mathf.PI * r) + new Vector2(0f, lift * Mathf.Sin(Mathf.PI * r));
            switch (path)
            {
                case EffectPath.Rays:
                    for (int j = -1; j <= 1; j++)
                    {
                        float spread = j * 46f * power;
                        Trail(g, r => bend(r, spread, 0f), head, .85f, (j == 0 ? 15f : 7f) * power, j == 0 ? main : accent, alpha);
                    }
                    break;
                case EffectPath.Tide:
                    for (int j = -2; j <= 2; j++)
                    {
                        float k = j;
                        Trail(g, r => bend(r, k * 34f * power + 16f * Mathf.Sin(r * 11f + time * 7f + k), 0f), head, .6f,
                            (12f - 2f * Mathf.Abs(j)) * power, j % 2 == 0 ? main : accent, alpha * .9f);
                    }
                    Vector2 crest = bend(head, 0f, 0f);
                    float angle = Mathf.Atan2(dir.y, dir.x);
                    for (int j = 0; j < 3; j++)
                        g.Arc(crest - dir * j * 22f, 34f, 92f * power, -Mathf.PI * .5f, Mathf.PI, (16f - 4f * j) * power, A(j == 0 ? Color.white : main, alpha * .7f), Light, true, angle);
                    break;
                case EffectPath.Bolt:
                    Vector2 reach = Vector2.Lerp(from, to, Mathf.Clamp01(v * 1.7f));
                    for (int j = 0; j < (ultimate ? 3 : 2); j++)
                        Lightning(g, from + Polar(j * 2.1f, 20f), reach, (j == 0 ? 8f : 4f) * power, time, seed + j, j == 0 ? main : accent, alpha);
                    break;
                case EffectPath.Volley:
                    int arrows = ultimate ? 5 : 3;
                    for (int j = 0; j < arrows; j++)
                    {
                        float side = (j - (arrows - 1) * .5f) * 34f, late = j % 2 * .08f;
                        Vector2 tip = Trail(g, r => bend(r, side * 1.4f, 0f) + n * side * (1f - r) * .5f, Smooth(v * 1.08f - late), .3f, 6f * power, j % 2 == 0 ? main : accent, alpha);
                        Shard(g, tip, Mathf.Atan2(dir.y, dir.x), 46f * power, 16f * power, Color.white, alpha);
                    }
                    break;
                case EffectPath.Lance:
                    Vector2 point = Trail(g, r => bend(r, 0f, 0f), head, .7f, 17f * power, main, alpha);
                    Shard(g, point, Mathf.Atan2(dir.y, dir.x), 110f * power, 38f * power, accent, alpha);
                    Shard(g, point, Mathf.Atan2(dir.y, dir.x), 90f * power, 14f * power, Color.white, alpha);
                    for (int k = -1; k <= 1; k += 2)
                        g.Line(point - dir * 20f, point - dir * 110f + n * k * 60f * power, 7f, 0f, A(main, alpha * .8f), A(main, 0f), Light);
                    break;
                case EffectPath.Slash:
                    for (int j = 0; j < (ultimate ? 3 : 2); j++)
                    {
                        float s = j % 2 == 0 ? 1f : -1f, w = 115f - j * 36f;
                        Trail(g, r => bend(r, s * w, 0f), head, .38f, 13f * power, j == 0 ? main : accent, alpha);
                    }
                    break;
                case EffectPath.Fangs:
                    for (int k = -1; k <= 1; k += 2)
                    {
                        float s = k;
                        Vector2 jaw = Trail(g, r => bend(r, s * 92f, 0f), head, .45f, 14f * power, k > 0 ? main : accent, alpha);
                        Shard(g, jaw, Mathf.Atan2(dir.y, dir.x) - k * .5f, 74f * power, 26f * power, Color.white, alpha);
                    }
                    break;
                case EffectPath.Serpent:
                    for (int k = -1; k <= 1; k += 2)
                    {
                        float s = k;
                        Vector2 snake = Trail(g, r => bend(r, 0f, 0f) + n * s * 38f * power * Mathf.Sin(r * 13f + time * 6f), head, .75f, 12f * power, k > 0 ? main : accent, alpha);
                        g.Glow(snake, 34f * power, k > 0 ? main : accent, alpha);
                    }
                    break;
                case EffectPath.Vortex:
                    Vector2 eye = bend(head, 40f, 0f);
                    for (int j = 0; j < 5; j++)
                        g.Arc(eye, (26f + j * 17f) * power, (15f + j * 10f) * power, time * (9f - j) + j, 3.9f, (11f - j) * power, A(j % 2 == 0 ? main : accent, alpha * (1f - j * .13f)), Light, true, .3f * Mathf.Sin(time * 3f));
                    Trail(g, r => bend(r, 40f, 0f), head, .5f, 9f, main, alpha * .6f);
                    break;
                case EffectPath.Souls:
                    for (int j = 0; j < (ultimate ? 6 : 4); j++)
                    {
                        float s = (Noise(seed + j) - .5f) * 250f, phase = j * 1.9f;
                        Vector2 soul = Trail(g, r => bend(r, s + 20f * Mathf.Sin(r * 9f + phase), 0f), Smooth(v * 1.12f - Noise(j) * .12f), .42f, 9f * power, j % 2 == 0 ? main : accent, alpha * .85f);
                        g.Glow(soul, 40f * power, j % 2 == 0 ? main : accent, alpha);
                        g.Disc(soul - n * 7f, 4.5f, new Color(0f, 0f, 0f, alpha), new Color(0f, 0f, 0f, alpha));
                        g.Disc(soul + n * 7f, 4.5f, new Color(0f, 0f, 0f, alpha), new Color(0f, 0f, 0f, alpha));
                    }
                    break;
                case EffectPath.Frost:
                    Trail(g, r => bend(r, 24f * Mathf.Sin(r * 6f), 0f), head, .55f, 9f * power, main, alpha);
                    for (int j = 0; j < 9; j++)
                    {
                        float r = head - j * .055f;
                        if (r < 0f) break;
                        Vector2 at = bend(r, 24f * Mathf.Sin(r * 6f), 0f) + n * (Noise(j + seed) - .5f) * 70f;
                        Shard(g, at, Mathf.Atan2(dir.y, dir.x) + (Noise(j) - .5f) * 1.1f, (58f - j * 4f) * power, 20f * power, j % 2 == 0 ? main : accent, alpha * (1f - j * .08f));
                    }
                    break;
                case EffectPath.Petals:
                    for (int j = 0; j < (ultimate ? 16 : 10); j++)
                    {
                        float r = Mathf.Clamp01(head * 1.15f - Noise(j) * .4f);
                        Vector2 at = bend(r, (Noise(j + 5) - .5f) * 230f, 0f) + Polar(time * 5f + j, 16f);
                        Petal(g, at, time * 4f + j * 1.3f, 34f * power, 10f * power, j % 2 == 0 ? main : accent, alpha * Mathf.Min(1f, r * 6f));
                    }
                    Trail(g, r => bend(r, 0f, 0f), head, .5f, 5f, accent, alpha * .7f);
                    break;
                case EffectPath.Feathers:
                    for (int j = 0; j < (ultimate ? 11 : 6); j++)
                    {
                        float s = (j - (ultimate ? 5 : 2.5f)) * 36f;
                        Vector2 f = Trail(g, r => bend(r, s, 0f), Smooth(v * 1.12f - Noise(j) * .12f), .22f, 5f, j % 2 == 0 ? main : accent, alpha * .8f);
                        Petal(g, f - dir * 30f, Mathf.Atan2(dir.y, dir.x), 62f * power, 9f * power, j % 2 == 0 ? main : Color.white, alpha);
                    }
                    break;
                case EffectPath.Comets:
                    for (int j = 0; j < (ultimate ? 5 : 3); j++)
                    {
                        // Fall in from above the target rather than from the caster.
                        Vector2 sky = to + new Vector2((Noise(seed + j) - .5f) * 520f, -520f - 90f * j), land = to + Polar(j * 2.4f, 26f);
                        Vector2 rock = Trail(g, r => Vector2.Lerp(sky, land, r), Mathf.Clamp01(v * 1.2f - j * .05f), .5f, 15f * power, j % 2 == 0 ? main : accent, alpha);
                        g.Glow(rock, 46f * power, j % 2 == 0 ? main : accent, alpha);
                    }
                    break;
                case EffectPath.Crescent:
                    for (int j = 0; j < 3; j++)
                        g.Arc(bend(head - j * .07f, 0f, 0f), 72f * power, 72f * power, Mathf.Atan2(dir.y, dir.x) - 1.25f, 2.5f, (26f - 7f * j) * power, A(j == 0 ? Color.white : j == 1 ? main : accent, alpha * (1f - j * .25f)), Light, true);
                    Trail(g, r => bend(r, 0f, 0f), head, .4f, 8f, main, alpha * .6f);
                    break;
                case EffectPath.Flame:
                    Vector2 fire = Trail(g, r => bend(r, 30f * Mathf.Sin(r * 8f + time * 4f), 0f), head, .6f, 19f * power, main, alpha);
                    Trail(g, r => bend(r, -34f * Mathf.Sin(r * 7f + time * 5f), 0f), head, .5f, 11f * power, accent, alpha);
                    Flames(g, fire, 44f * power, time, 7, main, accent, alpha);
                    break;
                case EffectPath.Runes:
                    for (int j = 0; j < (ultimate ? 6 : 4); j++)
                    {
                        float r = head - j * .13f;
                        if (r < 0f) break;
                        Vector2 at = bend(r, 0f, 0f);
                        float size = (44f - 4f * j) * power, turn = time * 3f + j;
                        for (int k = 0; k < 3; k++)
                            g.Line(at + Polar(turn + k * Tau / 3f, size), at + Polar(turn + (k + 1) * Tau / 3f, size), 6f, A(j % 2 == 0 ? main : accent, alpha), Light);
                        g.Ring(at, size, 4f, A(accent, alpha * .8f), Light);
                    }
                    Trail(g, r => bend(r, 0f, 0f), head, .8f, 4f, main, alpha * .7f);
                    break;
                case EffectPath.Chains:
                    for (int k = -1; k <= 1; k += 2)
                        for (int j = 0; j <= 18; j++)
                        {
                            float r = j / 18f;
                            if (r > head) break;
                            Vector2 at = bend(r, k * 62f, 0f);
                            bool flat = j % 2 == 0;
                            g.Arc(at, flat ? 17f : 7f, flat ? 9f : 13f, 0f, Tau, 5f, A(k > 0 ? main : accent, alpha), Light, false, Mathf.Atan2(dir.y, dir.x));
                        }
                    break;
                case EffectPath.Notes:
                    for (int j = 0; j < 4; j++)
                    {
                        float r = head - j * .12f;
                        if (r < 0f) break;
                        g.Arc(from + d * r, 40f + 90f * r, 40f + 90f * r, Mathf.Atan2(dir.y, dir.x) - .8f, 1.6f, (13f - 2f * j) * power, A(j % 2 == 0 ? main : accent, alpha * (1f - j * .2f)), Light, true);
                        Star(g, bend(r, 60f * Mathf.Sin(j * 2f + time * 4f), 0f), 15f, accent, alpha);
                    }
                    break;
                default: // Quake
                    points.Clear();
                    for (int i = 0; i <= 14; i++)
                    {
                        float r = i / 14f * head;
                        points.Add(from + d * r + n * (Noise(seed + i) - .5f) * 74f * Mathf.Sin(Mathf.PI * i / 14f));
                    }
                    g.Path(points, 20f * power, 34f * power, A(main, alpha * .4f), A(main, alpha * .7f), Light);
                    g.Path(points, 7f * power, 14f * power, A(accent, alpha), A(Color.white, alpha), Light);
                    for (int i = 2; i < points.Count; i += 2)
                        Shard(g, points[i] - new Vector2(0f, 18f * Mathf.Abs(Mathf.Sin(time * 9f + i))), -1.57f + (Noise(i) - .5f), 40f * power, 24f * power, new Color(.32f, .24f, .24f), alpha, ComicCanvas.Ink.Paint);
                    break;
            }
        }

        // ---- Impact

        /// <param name="age">Seconds since this strike landed.</param>
        public static void Impact(ComicCanvas g, HeroEffectStyle style, EffectPath path, AbilityEffect? effect, bool ultimate, Vector2 p, float radius, float age, float time, int seed)
        {
            float life = ultimate ? .9f : effect.HasValue ? .68f : .42f;
            if (age < 0f || age > life) return;
            float q = age / life, fade = 1f - Smooth((q - .35f) / .65f), burst = 1f - Mathf.Pow(1f - Mathf.Clamp01(age / .28f), 3f);
            Color main = style.main, accent = style.accent;
            switch (effect)
            {
                case AbilityEffect.HealLowest: case AbilityEffect.HealTeam: Heal(g, style, p, radius, q, fade, seed); return;
                case AbilityEffect.ShieldTeam: case AbilityEffect.ShieldSelf: case AbilityEffect.TauntGuard: Ward(g, style, ultimate, p, radius, q, fade, burst); return;
                case AbilityEffect.Rally: case AbilityEffect.EnergizeTeam: Boost(g, style, p, radius, q, fade, effect == AbilityEffect.EnergizeTeam); return;
            }
            g.Glow(p, radius * (1.1f + burst), main, (1f - Mathf.Clamp01(age / .3f)) * .95f);
            int rays = ultimate ? 20 : effect.HasValue ? 13 : 9;
            for (int i = 0; i < rays; i++)
            {
                float a = i * Tau / rays + Noise(seed + i) * .5f, far = radius * (.55f + burst * (.65f + .75f * Noise(i + seed)));
                g.Line(p + Polar(a, far * .5f), p + Polar(a, far), 0f, 13f * (1f - q), A(accent, 0f), A(i % 2 == 0 ? main : accent, fade), Light);
            }
            g.Ring(p, radius * (.35f + burst * 1.05f), 20f * (1f - q), A(main, fade * .9f), Light);
            if (!effect.HasValue)
            {
                g.Arc(p, radius, radius * .5f, -.9f, 1.9f, 20f * (1f - q), A(Color.white, fade), Light, true, -.6f);
                return;
            }
            Emblem(g, style.Motif(ultimate), style.Count(ultimate), p, radius * (.55f + .3f * burst), q * 1.2f, main, accent, fade * .85f);
            Residue(g, path, style, ultimate, p, radius, q, fade, time, seed);
            switch (effect.Value)
            {
                case AbilityEffect.BurningWave: Flames(g, p, radius * .8f, time, 9, new Color(1f, .4f, .08f), new Color(1f, .8f, .3f), fade * .9f); break;
                case AbilityEffect.FrostStrike: Crystals(g, p, radius, burst, fade, seed, new Color(.62f, .93f, 1f)); break;
                case AbilityEffect.StunStrike:
                    for (int i = 0; i < 5; i++)
                        Star(g, p + new Vector2(Mathf.Cos(time * 6f + i * Tau / 5f) * radius * .62f, -radius * .62f + Mathf.Sin(time * 6f + i * Tau / 5f) * radius * .16f), 15f, new Color(1f, .93f, .45f), fade);
                    break;
                case AbilityEffect.WeakeningCurse: case AbilityEffect.Eclipse:
                    g.Disc(p, radius * .9f, new Color(.03f, 0f, .09f, fade * .62f), new Color(.03f, 0f, .09f, 0f));
                    for (int i = 0; i < 3; i++) g.Arc(p, radius * (.9f - i * .2f), radius * (.9f - i * .2f), -time * (4f + i), 3.6f, 9f, A(i == 1 ? accent : main, fade), Light, true);
                    break;
                case AbilityEffect.Execution: case AbilityEffect.HuntWeakest:
                    for (int k = -1; k <= 1; k += 2)
                        g.Line(p + new Vector2(-radius * 1.1f * burst, k * radius * .95f * burst), p + new Vector2(radius * 1.1f * burst, -k * radius * .95f * burst), 17f * (1f - q), A(Color.white, fade), Light);
                    break;
            }
        }

        private static void Crystals(ComicCanvas g, Vector2 p, float radius, float burst, float fade, int seed, Color color)
        {
            for (int i = 0; i < 9; i++)
            {
                float a = -Mathf.PI * .5f + (i - 4) * .33f, size = radius * (.75f + .55f * Noise(seed + i)) * burst;
                Vector2 root = p + new Vector2((i - 4) * radius * .17f, radius * .7f);
                Shard(g, root + Polar(a, size * .3f), a, size, radius * .2f, color, fade * .75f);
                g.Line(root, root + Polar(a, size * .95f), 5f, 0f, A(Color.white, fade), A(Color.white, 0f), Light);
            }
        }

        private static void Residue(ComicCanvas g, EffectPath path, HeroEffectStyle style, bool ultimate, Vector2 p, float radius, float q, float fade, float time, int seed)
        {
            Color main = style.main, accent = style.accent;
            float power = ultimate ? 1.3f : 1f;
            switch (path)
            {
                case EffectPath.Tide:
                    for (int i = 0; i < 12; i++)
                    {
                        float a = Mathf.PI + Mathf.PI * (i + .5f) / 12f, up = q * (1f - q) * 3.4f;
                        Vector2 drop = p + new Vector2(Mathf.Cos(a) * radius * 1.4f * q * power, radius * .5f + Mathf.Sin(a) * radius * up * power);
                        g.Glow(drop, 21f * power, i % 2 == 0 ? main : accent, fade);
                    }
                    for (int i = 0; i < 3; i++)
                        g.Arc(p + new Vector2(0f, radius * .55f), radius * (.5f + q + i * .2f), radius * (.16f + q * .3f), Mathf.PI, Mathf.PI, 13f - 3f * i, A(i == 0 ? Color.white : main, fade), Light, true);
                    break;
                case EffectPath.Bolt:
                    for (int i = 0; i < (ultimate ? 3 : 1); i++)
                        Lightning(g, p + new Vector2((i - 1) * 70f * (ultimate ? 1f : 0f), -radius * 2.6f), p, 7f * power, time, seed + i, i == 0 ? main : accent, fade);
                    break;
                case EffectPath.Flame: Flames(g, p, radius * .75f * power, time, 8, main, accent, fade); break;
                case EffectPath.Frost: Crystals(g, p, radius, 1f, fade, seed, main); break;
                case EffectPath.Slash:
                    for (int i = 0; i < (ultimate ? 4 : 2); i++)
                        g.Arc(p + Polar(i * 1.8f, 14f), radius * 1.2f, radius * .42f, -1.2f, 2.4f, 21f * (1f - q), A(i % 2 == 0 ? Color.white : main, fade), Light, true, -.7f + i * 1.1f);
                    break;
                case EffectPath.Souls: case EffectPath.Chains:
                    for (int i = 0; i < 6; i++)
                    {
                        float x = (Noise(seed + i) - .5f) * radius * 1.7f, rise = q * radius * (1f + Noise(i));
                        g.Line(p + new Vector2(x, radius * .5f - rise), p + new Vector2(x * .8f, radius * .95f - rise), 20f, 0f, A(i % 2 == 0 ? main : accent, fade * .8f), A(main, 0f), Light);
                    }
                    break;
                case EffectPath.Petals: case EffectPath.Feathers:
                    for (int i = 0; i < 9; i++)
                        Petal(g, p + Polar(i * 2.4f, radius * (.3f + q * 1.1f)) + new Vector2(0f, q * q * 70f), i + time * 3f, 32f * power, 10f, i % 2 == 0 ? main : accent, fade);
                    break;
                case EffectPath.Quake:
                    for (int i = 0; i < 9; i++)
                    {
                        Vector2 rock = p + new Vector2((i - 4) * radius * .3f * (1f + q), radius * .6f - radius * 3.2f * q * (1f - q) * (.5f + Noise(i)));
                        Shard(g, rock, i + time * 5f, 44f * power, 28f, new Color(.36f, .27f, .27f), fade, ComicCanvas.Ink.Paint);
                    }
                    break;
                case EffectPath.Volley: case EffectPath.Lance:
                    for (int i = 0; i < 5; i++)
                        Shard(g, p + Polar(i * 2.4f, radius * (.2f + .3f * Noise(i))), -1.57f + (Noise(seed + i) - .5f), 80f * power * (1f - q * .4f), 13f, i % 2 == 0 ? main : Color.white, fade);
                    break;
                case EffectPath.Vortex: case EffectPath.Serpent:
                    for (int i = 0; i < 4; i++)
                        g.Arc(p + new Vector2(0f, radius * (.6f - i * .38f)), radius * (.45f + .16f * i), radius * .19f, time * 8f + i, 4.3f, 12f, A(i % 2 == 0 ? main : accent, fade), Light, true);
                    break;
                default:
                    for (int i = 0; i < 10; i++)
                        Star(g, p + Polar(i * 2.4f, radius * (.25f + 1.05f * q * (.4f + Noise(seed + i)))), 13f * (1f - q) + 3f, i % 2 == 0 ? accent : main, fade);
                    break;
            }
        }

        private static void Heal(ComicCanvas g, HeroEffectStyle style, Vector2 p, float radius, float q, float fade, int seed)
        {
            Color green = new Color(.42f, 1f, .62f);
            g.Glow(p, radius * 1.25f, green, fade * .5f);
            g.Box(p.x - radius * .62f, p.y - radius * 1.1f, radius * 1.24f, radius * 2.1f, A(green, 0f), A(style.main, fade * .16f));
            Emblem(g, style.skillMotif, Mathf.Max(3, style.skillCount), p + new Vector2(0f, radius * .4f), radius * .55f, q * 1.5f, style.main, style.accent, fade * .6f);
            for (int i = 0; i < 9; i++)
            {
                float u = Mathf.Repeat(q * 1.4f + Noise(seed + i), 1f), size = 9f + 9f * Noise(i + 3), a = fade * Mathf.Sin(Mathf.PI * u);
                Vector2 at = p + new Vector2((Noise(i + seed * 3) - .5f) * radius * 1.7f, radius * (.9f - 1.9f * u));
                g.Box(at.x - size, at.y - size * .32f, size * 2f, size * .64f, A(green, a));
                g.Box(at.x - size * .32f, at.y - size, size * .64f, size * 2f, A(green, a));
            }
        }

        private static void Ward(ComicCanvas g, HeroEffectStyle style, bool ultimate, Vector2 p, float radius, float q, float fade, float burst)
        {
            float s = radius * (1.35f - .3f * burst);
            Color blue = Color.Lerp(style.main, new Color(.4f, .9f, 1f), .5f);
            for (int i = 0; i < 6; i++)
            {
                Vector2 a = p + Polar(i * Tau / 6f + .52f, s), b = p + Polar((i + 1) * Tau / 6f + .52f, s);
                g.Fill(p, a, b, p, A(blue, fade * .3f), A(blue, 0f), Light);
                g.Line(a, b, 11f, A(blue, fade), Light);
                g.Line(a, b, 4f, A(Color.white, fade), Light);
                g.Line(p + (a - p) * .5f, a, 2f, 5f, A(blue, 0f), A(blue, fade * .7f), Light);
            }
            float sweep = p.y - s + 2f * s * q;
            g.Line(new Vector2(p.x - s * .7f, sweep), new Vector2(p.x + s * .7f, sweep), 16f, A(Color.white, fade * .5f), Light);
            Emblem(g, style.Motif(ultimate), style.Count(ultimate), p, radius * .5f, q, style.main, style.accent, fade * .7f);
        }

        private static void Boost(ComicCanvas g, HeroEffectStyle style, Vector2 p, float radius, float q, float fade, bool energy)
        {
            Color color = energy ? new Color(1f, .84f, .36f) : new Color(1f, .55f, .3f);
            g.Glow(p, radius * 1.2f, color, fade * .45f);
            Emblem(g, style.skillMotif, style.skillCount, p, radius * .5f, q, style.main, style.accent, fade * .6f);
            for (int i = 0; i < 6; i++)
            {
                float u = Mathf.Repeat(q * 1.5f + i / 6f, 1f), a = fade * Mathf.Sin(Mathf.PI * u), x = p.x + (i % 3 - 1) * radius * .6f, y = p.y + radius * (.9f - 1.8f * u);
                if (energy) Star(g, new Vector2(x, y), 18f, color, a);
                else
                    for (int k = 0; k < 2; k++)
                    {
                        g.Line(new Vector2(x - 20f, y + 14f + k * 18f), new Vector2(x, y - 4f + k * 18f), 9f, A(color, a), Light);
                        g.Line(new Vector2(x, y - 4f + k * 18f), new Vector2(x + 20f, y + 14f + k * 18f), 9f, A(color, a), Light);
                    }
            }
        }

        // ---- Whole-field layer behind an ultimate

        public static void Field(ComicCanvas g, HeroEffectStyle style, Rect area, float amount, float time)
        {
            if (amount <= .01f) return;
            Color main = style.main, accent = style.accent;
            Vector2 mid = area.center;
            switch (style.ultimatePath)
            {
                case EffectPath.Tide:
                    for (int j = 0; j < 4; j++)
                    {
                        points.Clear();
                        for (int i = 0; i <= 18; i++)
                            points.Add(new Vector2(area.x + area.width * i / 18f, Mathf.Lerp(area.yMax, area.y, amount * (.9f - j * .17f)) + 30f * Mathf.Sin(i * .8f + time * 6f + j * 1.7f)));
                        g.Path(points, 74f, 74f, A(j % 2 == 0 ? main : accent, .3f * amount), A(j % 2 == 0 ? main : accent, .3f * amount), Light);
                        g.Path(points, 10f, 10f, A(Color.white, .5f * amount), A(Color.white, .5f * amount), Light);
                    }
                    break;
                case EffectPath.Bolt:
                    for (int j = 0; j < 3; j++)
                        Lightning(g, new Vector2(area.x + area.width * Noise(j + Mathf.FloorToInt(time * 7f)), area.y), new Vector2(area.x + area.width * Noise(j * 3 + Mathf.FloorToInt(time * 7f)), area.yMax), 5f, time, j, j == 1 ? accent : main, amount * .8f);
                    break;
                case EffectPath.Flame: Flames(g, new Vector2(mid.x, area.yMax - 40f), area.width * .5f, time * .6f, 22, main, accent, amount * .45f); break;
                case EffectPath.Frost: case EffectPath.Petals: case EffectPath.Feathers:
                    for (int i = 0; i < 26; i++)
                    {
                        float u = Mathf.Repeat(time * .45f + Noise(i), 1f);
                        Vector2 at = new Vector2(area.x + area.width * Mathf.Repeat(Noise(i + 7) + u * .25f, 1f), area.y + area.height * u);
                        if (style.ultimatePath == EffectPath.Frost) Star(g, at, 11f, i % 2 == 0 ? main : accent, amount);
                        else Petal(g, at, time * 2f + i, 38f, 11f, i % 2 == 0 ? main : accent, amount);
                    }
                    break;
                case EffectPath.Vortex: case EffectPath.Souls: case EffectPath.Chains: case EffectPath.Serpent:
                    g.Disc(mid, area.width * .6f, new Color(.02f, 0f, .06f, .55f * amount), new Color(.02f, 0f, .06f, 0f));
                    for (int j = 0; j < 6; j++)
                        g.Arc(mid, 90f + j * 52f, 40f + j * 24f, time * (5f - j * .5f) + j, 3.4f, 16f, A(j % 2 == 0 ? main : accent, amount * .55f), Light, true);
                    break;
                default:
                    for (int i = 0; i < 16; i++)
                    {
                        float a = i * Tau / 16f + time * .35f;
                        g.Line(mid + Polar(a, 60f), mid + Polar(a, area.width * .75f), 8f, 54f, A(i % 2 == 0 ? main : accent, amount * .3f), A(main, 0f), Light);
                    }
                    g.Glow(mid, area.width * .5f, main, amount * .5f);
                    break;
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using GUI = MythicChronicles.ComicGui;

namespace MythicChronicles
{
    // Procedural "ornate" IMGUI skin: gold filigree-style frames, gradient fills,
    // vignette backdrops and display-text helpers. All textures are generated in
    // code at runtime, so no imported UI art is required and nothing here copies
    // any reference game's assets.
    public static class OrnateGuiSkin
    {
        private static readonly Dictionary<string, Texture2D> cache =
            new Dictionary<string, Texture2D>();
        private static readonly Color gold = new Color(.85f, .66f, .28f);
        private static readonly Color goldBright = new Color(1f, .87f, .55f);
        private static readonly Color goldDark = new Color(.45f, .32f, .12f);
        private static readonly Color panelFill = new Color(.09f, .07f, .12f, .94f);

        public static Color Gold { get { return gold; } }
        public static Color GoldBright { get { return goldBright; } }

        // 9-slice framed panel texture: outer gold border, dark inner line,
        // translucent dark fill, small diamond accents at the corner centers.
        public static Texture2D Frame(string key, Color border, Color fill,
            int size = 64, int thickness = 5)
        {
            Texture2D found;
            if (cache.TryGetValue(key, out found)) return found;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            int half = size / 2;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int d = Mathf.Min(x, y, size - 1 - x, size - 1 - y);
                    Color c = fill;
                    if (d < thickness)
                    {
                        float t = d / (float)thickness;
                        c = Color.Lerp(goldDark, border, t);
                        if (d == thickness - 1) c = goldBright;
                    }
                    else if (d < thickness + 2) c = goldDark * .6f;
                    // corner diamonds
                    bool cornerZone = (x < half / 2 || x >= size - half / 2) &&
                        (y < half / 2 || y >= size - half / 2);
                    if (cornerZone)
                    {
                        int cx = x < half / 2 ? half / 4 : size - 1 - half / 4;
                        int cy = y < half / 2 ? half / 4 : size - 1 - half / 4;
                        if (Mathf.Abs(x - cx) + Mathf.Abs(y - cy) < 3)
                            c = goldBright;
                    }
                    px[y * size + x] = c;
                }
            tex.SetPixels(px);
            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            cache[key] = tex;
            return found != null ? found : tex;
        }

        // Soft radial glow used behind featured hero art.
        public static Texture2D Glow(string key, Color center, int size = 128)
        {
            Texture2D found;
            if (cache.TryGetValue(key, out found)) return found;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float half = size * .5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - half) * (x - half) +
                        (y - half) * (y - half)) / half;
                    float a = Mathf.Clamp01(1f - d);
                    a *= a;
                    px[y * size + x] = new Color(center.r, center.g, center.b,
                        center.a * a);
                }
            tex.SetPixels(px);
            tex.Apply();
            cache[key] = tex;
            return found != null ? found : tex;
        }

        // Edge-darkening vignette laid over full-screen backdrops.
        public static Texture2D Vignette(int size = 128)
        {
            const string key = "vignette";
            Texture2D found;
            if (cache.TryGetValue(key, out found)) return found;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float half = size * .5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - half) / half;
                    float dy = Mathf.Abs(y - half) / half;
                    float edge = Mathf.Max(dx, dy);
                    float a = Mathf.SmoothStep(0f, .75f, edge * edge);
                    px[y * size + x] = new Color(0f, 0f, 0f, a);
                }
            tex.SetPixels(px);
            tex.Apply();
            cache[key] = tex;
            return found != null ? found : tex;
        }

        // Vertical gradient backdrop (top color to bottom color).
        public static Texture2D Backdrop(string key, Color top, Color bottom,
            int h = 64)
        {
            Texture2D found;
            if (cache.TryGetValue(key, out found)) return found;
            var tex = new Texture2D(1, h, TextureFormat.RGBA32, false);
            var px = new Color[h];
            for (int y = 0; y < h; y++)
                px[y] = Color.Lerp(bottom, top, y / (float)(h - 1));
            tex.SetPixels(px);
            tex.Apply();
            cache[key] = tex;
            return found != null ? found : tex;
        }

        // Rounded enamel stat-bar fill: vertical sheen (bright top, dark
        // bottom) with soft rounded caps, so HP/energy bars read as inset
        // enamel strips instead of flat color rects.
        public static Texture2D StatBar(string key, Color baseColor)
        {
            Texture2D found;
            if (cache.TryGetValue(key, out found)) return found;
            const int w = 64, h = 12;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float v = (float)y / (h - 1);
                    float sheen = v > .62f ? 1.4f : (v > .3f ? 1.05f : .72f);
                    float cap = Mathf.Clamp01(Mathf.Min(x, w - 1 - x) / (h * .5f));
                    Color c = baseColor * sheen;
                    c.a = baseColor.a * cap;
                    tex.SetPixel(x, y, c);
                }
            tex.Apply();
            cache[key] = tex;
            return tex;
        }

        // Dark rounded inset channel that stat bars sit inside.
        public static Texture2D BarChannel(string key)
        {
            Texture2D found;
            if (cache.TryGetValue(key, out found)) return found;
            const int w = 64, h = 12;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float v = (float)y / (h - 1);
                    float shade = Mathf.Lerp(.10f, .03f, v);
                    float cap = Mathf.Clamp01(Mathf.Min(x, w - 1 - x) / (h * .5f));
                    tex.SetPixel(x, y, new Color(shade, shade, shade * 1.6f, .9f * cap));
                }
            tex.Apply();
            cache[key] = tex;
            return tex;
        }

        // ---- Authored UI art (Assets/Resources/Chronicles/UI) ----
        // Original, generated-for-this-game art; loaded when present, with the
        // procedural skin above as the fallback when an asset is missing.
        private static readonly Dictionary<string, Texture2D> artCache =
            new Dictionary<string, Texture2D>();

        public static Texture2D Art(string name)
        {
            Texture2D t;
            if (artCache.TryGetValue(name, out t)) return t;
            t = Resources.Load<Texture2D>("Chronicles/UI/" + name);
            artCache[name] = t;
            return t;
        }

        // Full-screen scene backdrop, dimmed so text reads over it.
        public static void ScreenBackground(string name)
        { GUI.Backdrop(Art(name), name == "bg_home" ? .08f : name == "bg_summon" ? .2f : .45f); }

        private static readonly GUIStyle[] styles = new GUIStyle[5];

        // Panels are painted by ComicGui, which goes by the style's name.
        private static GUIStyle Boxed(int slot, string name, int side, int top)
        {
            return styles[slot] ?? (styles[slot] = new GUIStyle(GUI.skin.box) { name = name,
                padding = new RectOffset(side, side, top, top) });
        }

        /// <summary>Dark strip with gold edges, for currency and navigation.</summary>
        public static void Bar(Rect r) { GUI.Box(r, "", Boxed(0, GUI.Strip, 0, 0)); }

        public static GUIStyle ButtonStyle() { return ButtonStyle(true); }

        public static GUIStyle ButtonStyle(bool primary)
        {
            int slot = primary ? 3 : 4;
            if (styles[slot] != null) return styles[slot];
            var s = new GUIStyle(GUI.skin.button) { name = primary ? GUI.Primary : GUI.Secondary };
            s.normal.textColor = primary ? new Color(1f, .93f, .72f) : new Color(.82f, .9f, 1f);
            return styles[slot] = s;
        }

        // Page titles: the battle banner's leaning ribbon.
        public static void Title(Rect r, string text, int size) { GUI.Ribbon(r, text, size); }
        public static void TitlePlate(Rect r, string text, int size) { GUI.Ribbon(r, text, size); }

        /// <summary>List rows, toasts and short stat bands.</summary>
        public static GUIStyle RowBox() { return Boxed(1, GUI.Row, 14, 4); }

        /// <summary>Reward-grid cells and filter chips.</summary>
        public static GUIStyle CellBox() { return Boxed(2, GUI.Cell, 3, 3); }

        public static void Panel(Rect r, string key, Color border, Color fill)
        {
            Color old = GUI.backgroundColor;
            GUI.backgroundColor = border;
            GUI.Box(r, "", RowBox());
            GUI.backgroundColor = old;
        }

        // Pulsing warm glow behind a call-to-action control.
        public static void PulseGlow(Rect r, Color color, float speed = 2.2f)
        {
            Color old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f,
                .55f + .45f * Mathf.Sin(Time.time * speed));
            GUI.DrawTexture(r, Glow("pulse_glow", color));
            GUI.color = old;
        }

        // Lightweight drifting ember particles for IMGUI screens.
        public static void Embers(Rect r, int count, float speed, Color tint)
        {
            Texture2D dot = Glow("ember_dot", new Color(1f, .8f, .4f, .8f), 32);
            Color old = GUI.color;
            for (int i = 0; i < count; i++)
            {
                float seed = i * 37.31f;
                float t = (Time.time * speed + seed) % 1f;
                float drift = Mathf.Sin(Time.time * .7f + seed) * .04f;
                float x = r.x + ((Mathf.Sin(seed * 12.9f) * .5f + .5f) + drift) *
                    r.width;
                float y = r.y + r.height - t * r.height;
                float size = 4f + (Mathf.Sin(seed * 7.7f) * .5f + .5f) * 7f;
                GUI.color = new Color(tint.r, tint.g, tint.b,
                    tint.a * Mathf.Clamp01((1f - t) * t * 4f));
                GUI.DrawTexture(new Rect(x, y, size, size), dot);
            }
            GUI.color = old;
        }

        // Standard modal backdrop: dark gradient + vignette.
        public static void ModalBackdrop(float width, float height)
        {
            GUI.DrawTexture(new Rect(0, 0, width, height),
                Backdrop("bg", new Color(.05f, .04f, .09f), new Color(.13f, .09f, .14f)));
            GUI.DrawTexture(new Rect(0, 0, width, height), Vignette());
        }
    }
}

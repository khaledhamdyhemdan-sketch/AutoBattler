using System.Collections.Generic;
using UnityEngine;
using Native = UnityEngine.GUI;

namespace MythicChronicles
{
    /// <summary>
    /// Draws the menus in the same comic style as the battle. It answers to the
    /// familiar GUI calls: Unity's GUI still handles the taps, but everything seen is
    /// painted on a ComicSurface, so menus and battle share one look and one renderer.
    /// Files opt in with "using GUI = MythicChronicles.ComicGui;".
    /// </summary>
    public static class ComicGui
    {
        public sealed class Skin
        {
            public readonly GUIStyle label = new GUIStyle { name = "label", wordWrap = true };
            public readonly GUIStyle button = new GUIStyle { name = Secondary, fontSize = 15, fontStyle = FontStyle.Bold,
                wordWrap = true, alignment = TextAnchor.MiddleCenter, padding = new RectOffset(9, 9, 3, 3) };
            public readonly GUIStyle box = new GUIStyle { name = Panel, fontSize = 14, wordWrap = true,
                alignment = TextAnchor.MiddleCenter, padding = new RectOffset(14, 14, 10, 10) };

            public Skin()
            {
                label.normal.textColor = Cream;
                button.normal.textColor = Cream;
                box.normal.textColor = Cream;
            }
        }

        // The style's name chooses how a button or box is painted.
        public const string Primary = "comic primary", Secondary = "comic secondary", Action = "comic action",
            Panel = "comic panel", Row = "comic row", Cell = "comic cell", Strip = "comic strip";

        public static readonly Color Gold = new Color(1f, .83f, .47f), Ice = new Color(.38f, .8f, 1f), Cream = new Color(.95f, .94f, 1f),
            Night = new Color(.02f, .025f, .1f), Ink = new Color(.015f, .015f, .05f);

        private static Skin sharedSkin;
        public static Skin skin { get { return sharedSkin ?? (sharedSkin = new Skin()); } }

        public static Color color = Color.white, backgroundColor = Color.white;
        private static bool allowed = true, live = true;
        public static bool enabled
        {
            get { return allowed; }
            set { allowed = value; if (live) Native.enabled = value; }
        }

        private static ComicCanvas g;
        /// <summary>The canvas while a frame is being painted, otherwise null.</summary>
        public static ComicCanvas Canvas { get { return g; } }

        /// <summary>The whole screen in page units; the 540x960 page sits inside it.</summary>
        public static Rect Screen { get; private set; }
        /// <summary>Height a tall phone adds below the 960 units every page can count on.</summary>
        public static float Extra { get; private set; }

        private struct Clip { public Rect area; public ComicCanvas.Mark mark; }
        private static readonly Stack<Clip> clips = new Stack<Clip>();
        private static readonly List<string> lines = new List<string>();

        // Finger state. A drag scrolls a list and cancels the tap it began with.
        private static bool down, dragging;
        private static float dragged, speed, lastY;
        private static Rect gripped;

        /// <summary>
        /// Starts an event. canvas is null when nothing should be painted, and
        /// handleInput is false when painting outside OnGUI, as captures do.
        /// </summary>
        public static void Begin(ComicCanvas canvas, Rect screen, float extra, bool handleInput)
        {
            g = canvas; Screen = screen; Extra = extra; live = handleInput;
            color = backgroundColor = Color.white; enabled = true;
            clips.Clear(); covered = false;
            if (g != null) g.Translate(-screen.x, -screen.y);
            if (!live) return;
            Event e = Event.current;
            if (e.rawType == EventType.MouseDown) { down = true; dragging = false; dragged = 0f; speed = 0f; lastY = e.mousePosition.y; gripped = default(Rect); }
            if (e.rawType == EventType.MouseUp) down = false;
        }

        public static void End() { g = null; }

        /// <summary>Moves everything after it down, taps included.</summary>
        public static void Shift(float y)
        {
            if (live) Native.matrix = Native.matrix * Matrix4x4.Translate(new Vector3(0f, y, 0f));
            if (g != null) g.Translate(0f, y);
            Screen = new Rect(Screen.x, Screen.y - y, Screen.width, Screen.height);
        }

        private static Color Shade(Color c)
        {
            Color shade = c * color;
            if (!allowed) shade = Color.Lerp(shade, new Color(.3f, .32f, .42f, shade.a), .45f);
            if (!allowed) shade.a *= .7f;
            return shade;
        }

        // ---- Shapes

        /// <summary>A card shape leaning like the battle cards.</summary>
        public static Vector2[] Leaning(Rect r, float lean)
        {
            return new[] { new Vector2(r.x + lean, r.y), new Vector2(r.xMax, r.y), new Vector2(r.xMax - lean, r.yMax), new Vector2(r.x, r.yMax) };
        }

        private static Vector2[] Cut(Rect r, float corner)
        {
            return new[] { new Vector2(r.x + corner, r.y), new Vector2(r.xMax, r.y), new Vector2(r.xMax, r.yMax - corner),
                new Vector2(r.xMax - corner, r.yMax), new Vector2(r.x, r.yMax), new Vector2(r.x, r.y + corner) };
        }

        public static void Line(Vector2 a, Vector2 b, float width, Color c)
        { if (g != null) g.Line(a, b, width, Shade(c)); }

        /// <summary>Paints the whole screen, past the page's edges.</summary>
        public static void Flood(Color c) { if (g != null) g.Box(Screen.x, Screen.y, Screen.width, Screen.height, Shade(c)); }

        /// <summary>Where a picture painted for the 540x960 page lands once it covers the screen.</summary>
        public static Rect OnScene(Rect r)
        {
            float k = Mathf.Max(Screen.width / 540f, Screen.height / 960f);
            Vector2 middle = Screen.center, at = middle + (r.center - new Vector2(270f, 480f)) * k;
            return new Rect(at.x - r.width * .5f, at.y - r.height * .5f, r.width, r.height);
        }

        public static void Backdrop(Texture picture, float shade)
        {
            if (g == null) return;
            Flood(Night);
            if (picture != null) DrawTexture(Screen, picture, ScaleMode.ScaleAndCrop);
            float middle = Screen.y + Screen.height * .4f;
            g.Box(Screen.x, Screen.y, Screen.width, middle - Screen.y, new Color(.02f, .02f, .11f, Mathf.Min(1f, shade + .3f)), new Color(.02f, .02f, .11f, shade));
            g.Box(Screen.x, middle, Screen.width, Screen.yMax - middle, new Color(.02f, .02f, .11f, shade), new Color(.02f, .02f, .11f, Mathf.Min(1f, shade + .4f)));
            float time = Time.unscaledTime;
            for (int j = 0; j < 18; j++)
                g.Glow(new Vector2(Screen.x + Mathf.Repeat(j * 71f + 8f * time, Screen.width), Screen.yMax - Mathf.Repeat(j * 97f + 24f * time, Screen.height)), 3f + j % 4 * 1.5f, Gold, .45f);
        }

        /// <summary>A leaning ribbon with gold edges, for page titles.</summary>
        public static void Ribbon(Rect r, string text, float size)
        {
            if (g == null) return;
            const float lean = 14f;
            g.Slant(r.x - lean * .5f, r.y, r.width, r.height, lean, Shade(new Color(.04f, .07f, .25f, .95f)), Shade(new Color(.15f, .07f, .3f, .95f)));
            g.Line(new Vector2(r.x + lean * .5f, r.y), new Vector2(r.xMax + lean * .5f, r.y), 4f, Shade(Gold));
            g.Line(new Vector2(r.x - lean * .5f, r.yMax), new Vector2(r.xMax - lean * .5f, r.yMax), 4f, Shade(Gold));
            g.Text(text, r.center.x, r.center.y, size, Shade(new Color(1f, .92f, .68f)), .5f, 2.2f, r.width - 34f, .16f);
        }

        private static void Plate(Rect r, GUIStyle style)
        {
            if (g == null) return;
            bool tinted = backgroundColor != Color.white;
            Color tint = backgroundColor;
            switch (style.name)
            {
                case Primary: case Secondary: case Action:
                    bool pressed = live && down && !dragging && allowed && r.Contains(Event.current.mousePosition);
                    bool action = style.name == Action;
                    float lean = Mathf.Min(9f, r.height * .17f), edge = r.height > 34f ? 2.2f : 1.6f;
                    Color rim = action ? new Color(1f, .93f, .68f) : style.name == Primary ? Gold : new Color(.25f, .6f, 1f);
                    Color top = action ? new Color(1f, .62f, .12f) : style.name == Primary ? new Color(.1f, .32f, .78f) : new Color(.06f, .18f, .44f);
                    Color low = action ? new Color(.72f, .2f, .05f) : style.name == Primary ? new Color(.04f, .1f, .36f) : new Color(.025f, .07f, .22f);
                    if (tinted) { rim = Color.Lerp(tint, Color.white, .35f); top = Color.Lerp(top, tint, .6f); low = Color.Lerp(low, tint * .45f, .6f); low.a = 1f; }
                    if (pressed) { top = Color.Lerp(top, Color.white, .3f); low = Color.Lerp(low, Color.white, .15f); }
                    float w = r.width - lean;
                    if (action && allowed) g.Slant(r.x - 5f, r.y - 5f, w + 10f, r.height + 10f, lean, Shade(new Color(1f, .7f, .25f, .16f + .1f * Mathf.Sin(Time.unscaledTime * 3f))), Shade(new Color(1f, .5f, .1f, .22f)));
                    g.Slant(r.x, r.y, w, r.height, lean, Shade(rim), Shade(Color.Lerp(rim, Ink, .45f)));
                    g.Slant(r.x + edge, r.y + edge, w - edge * 2f, r.height - edge * 2f, lean, Shade(top), Shade(low));
                    g.Slant(r.x + edge + lean * .55f, r.y + edge, w - edge * 2f, r.height * .4f, lean * .42f, Shade(new Color(1f, 1f, 1f, .09f)), Shade(new Color(1f, 1f, 1f, .015f)));
                    break;
                case Strip:
                    g.Box(r.x, r.y, r.width, r.height, Shade(new Color(.03f, .07f, .2f, .94f)), Shade(new Color(.015f, .03f, .11f, .94f)));
                    g.Line(new Vector2(r.x, r.y), new Vector2(r.xMax, r.y), 2.5f, Shade(new Color(.75f, .6f, .3f)));
                    g.Line(new Vector2(r.x, r.yMax), new Vector2(r.xMax, r.yMax), 2.5f, Shade(new Color(.75f, .6f, .3f)));
                    break;
                case Panel: case Row: case Cell:
                    float corner = Mathf.Min(style.name == Panel ? 16f : style.name == Row ? 10f : 7f, r.height * .3f);
                    Vector2[] shape = Cut(r, corner);
                    Color fill = new Color(.03f, .05f, .17f, .9f), line = style.name == Panel ? new Color(.82f, .67f, .38f) : new Color(.27f, .42f, .72f);
                    if (tinted) { fill = Color.Lerp(fill, tint * .35f, style.name == Panel ? .22f : .5f); fill.a = .92f; line = Color.Lerp(tint, Color.white, .2f); }
                    g.Polygon(shape, Shade(fill));
                    g.Box(r.x + corner, r.y, r.width - corner, Mathf.Min(r.height * .5f, 60f), Shade(new Color(.3f, .45f, 1f, .13f)), Shade(new Color(.3f, .45f, 1f, 0f)));
                    g.Outline(shape, 2.4f, Shade(line));
                    if (style.name == Panel)
                    {
                        g.Line(new Vector2(r.x + corner, r.y), new Vector2(r.x + corner + 46f, r.y), 5f, Shade(Gold));
                        g.Line(new Vector2(r.xMax - corner - 46f, r.yMax), new Vector2(r.xMax - corner, r.yMax), 5f, Shade(Gold));
                    }
                    break;
            }
        }

        /// <summary>A hero as a leaning battle card. Null art leaves the element's color.</summary>
        public static void Card(Rect r, float lean, Texture art, Color rim, string name, string left, string right, bool lit, float dim)
        {
            if (g == null) return;
            Vector2[] q = Leaning(r, lean);
            g.Fill(q, Shade(Ink));
            Color tint = Color.Lerp(Color.white, new Color(.2f, .21f, .32f), dim);
            if (art != null) g.Picture(art, q, Cover(art, r.width / Mathf.Max(1f, r.height), .1f), Shade(tint));
            else g.Fill(q[0], q[1], q[2], q[3], Shade(rim * .5f), Shade(Ink));
            float foot = Mathf.Min(r.height * .5f, 74f), cut = lean * foot / Mathf.Max(1f, r.height);
            g.Fill(new Vector2(r.x + cut, r.yMax - foot), new Vector2(r.xMax - lean + cut, r.yMax - foot), q[2], q[3],
                Shade(new Color(.01f, .01f, .05f, 0f)), Shade(new Color(.01f, .01f, .05f, .95f)));
            float size = Mathf.Clamp(r.width * .105f, 10f, 17f), middle = r.center.x - lean * .5f + size * .25f;
            bool details = !string.IsNullOrEmpty(left) || !string.IsNullOrEmpty(right);
            float base1 = r.yMax - (details ? size * 2f : size);
            if (!string.IsNullOrEmpty(name))
                g.Text(name, middle, base1, size * 1.12f, Shade(new Color(1f, .96f, .86f)), .5f, 1.5f, r.width - lean - 10f);
            if (!string.IsNullOrEmpty(left))
                g.Text(left, string.IsNullOrEmpty(right) ? middle : r.x + 8f, r.yMax - size * .85f, size * .85f, Shade(Color.Lerp(rim, Color.white, .3f)), string.IsNullOrEmpty(right) ? .5f : 0f, 1.2f, (r.width - lean - 14f) * (string.IsNullOrEmpty(right) ? 1f : .5f));
            if (!string.IsNullOrEmpty(right))
                g.Text(right, r.xMax - lean - 6f, r.yMax - size * .85f, size * .85f, Shade(Cream), 1f, 1.2f, (r.width - lean - 14f) * .5f);
            if (lit)
            {
                g.Outline(q, 13f, Shade(ComicCanvas.Tint(Gold, .4f + .15f * Mathf.Sin(Time.unscaledTime * 4f))), ComicCanvas.Ink.Glow);
                g.Outline(q, 5f, Shade(Gold));
                g.Outline(q, 1.6f, Shade(new Color(1f, 1f, .9f)));
            }
            else
            {
                g.Outline(q, 4.5f, Shade(Ink));
                g.Outline(q, 2.4f, Shade(Color.Lerp(rim, new Color(.25f, .26f, .36f), dim)));
            }
        }

        /// <summary>A row of small stars.</summary>
        public static void Stars(float x, float y, int count, float size)
        {
            if (g == null) return;
            for (int i = 0; i < count; i++)
            {
                var at = new Vector2(x + i * size * 1.05f, y);
                var points = new Vector2[10];
                for (int k = 0; k < 10; k++)
                {
                    float a = -Mathf.PI * .5f + k * Mathf.PI / 5f, d = size * (k % 2 == 0 ? .5f : .22f);
                    points[k] = at + new Vector2(Mathf.Cos(a) * d, Mathf.Sin(a) * d);
                }
                // Two halves: a fan from one tip would spill over the notches.
                var fan = new Vector2[12];
                fan[0] = at;
                for (int k = 0; k <= 10; k++) fan[k + 1] = points[k % 10];
                g.Polygon(fan, Shade(new Color(1f, .82f, .3f)));
            }
        }

        // ---- Text

        public static void Label(Rect r, string text) { Label(r, text, skin.label); }

        public static void Label(Rect r, string text, GUIStyle style)
        {
            if (g == null || string.IsNullOrEmpty(text)) return;
            RectOffset pad = style.padding;
            r = new Rect(r.x + pad.left, r.y + pad.top, Mathf.Max(8f, r.width - pad.left - pad.right), Mathf.Max(6f, r.height - pad.top - pad.bottom));
            float size = style.fontSize > 0 ? style.fontSize : 14f, tallest = r.height + pad.top + pad.bottom;
            float smallest = Mathf.Max(8f, size * .62f);
            Wrap(text, size, r.width, style.wordWrap);
            // Text that would spill out of its box shrinks to fit instead.
            while (size > smallest && lines.Count * size * 1.18f > tallest)
            {
                size = Mathf.Max(smallest, size * .94f);
                Wrap(text, size, r.width, style.wordWrap);
            }
            TextAnchor anchor = style.alignment;
            int column = (int)anchor % 3, row = (int)anchor / 3;
            float step = size * 1.18f, high = step * lines.Count;
            float y = (row == 0 ? r.y : row == 1 ? r.center.y - high * .5f : r.yMax - high) + step * .5f;
            float x = column == 0 ? r.x : column == 1 ? r.center.x : r.xMax;
            Color c = Shade(style.normal.textColor);
            float lean = size >= 24f ? .14f : 0f, outline = size >= 17f ? 1.3f : 0f;
            for (int i = 0; i < lines.Count; i++, y += step)
            {
                if (outline <= 0f) g.Text(lines[i], x + 1f, y + 1.2f, size, new Color(0f, 0f, .03f, c.a * .8f), column * .5f, 0f, r.width);
                g.Text(lines[i], x, y, size, c, column * .5f, outline, r.width, lean);
            }
        }

        private static void Wrap(string text, float size, float width, bool wrap)
        {
            lines.Clear();
            foreach (string paragraph in text.Split('\n'))
            {
                if (!wrap || g.Measure(paragraph, size) <= width) { lines.Add(paragraph); continue; }
                string line = "";
                foreach (string word in paragraph.Split(' '))
                {
                    string longer = line.Length == 0 ? word : line + " " + word;
                    if (line.Length > 0 && g.Measure(longer, size) > width) { lines.Add(line); line = word; }
                    else line = longer;
                }
                lines.Add(line);
            }
        }

        // ---- Controls

        public static void Box(Rect r, string text) { Box(r, text, skin.box); }
        public static void Box(Rect r, string text, GUIStyle style) { Plate(r, style); Label(r, text, style); }

        public static bool Button(Rect r, string text) { return Button(r, text, skin.button); }

        public static bool Button(Rect r, string text, GUIStyle style)
        {
            Plate(r, style);
            Label(r, text, style);
            return Tapped(r);
        }

        private static bool covered;
        /// <summary>Taps inside this place belong to a panel drawn later. Clear with an empty rect.</summary>
        public static void Reserve(Rect place)
        {
            covered = live && place.width > 0f && place.Contains(Event.current.mousePosition);
        }

        private static bool Tapped(Rect r)
        {
            if (!live) return false;
            if (!covered) return Native.Button(r, GUIContent.none, GUIStyle.none);
            // Still drawn as a control, so control ids stay the same between events.
            Native.enabled = false;
            Native.Button(r, GUIContent.none, GUIStyle.none);
            Native.enabled = allowed;
            return false;
        }

        public static bool Toggle(Rect r, bool on, string text)
        {
            var box = new Rect(r.x, r.center.y - 13f, 26f, 26f);
            Plate(box, CellStyle);
            if (g != null && on)
            {
                g.Line(new Vector2(box.x + 6f, box.center.y), new Vector2(box.x + 12f, box.yMax - 7f), 5f, Shade(Gold));
                g.Line(new Vector2(box.x + 12f, box.yMax - 7f), new Vector2(box.xMax - 4f, box.y + 6f), 5f, Shade(Gold));
            }
            Label(new Rect(r.x + 36f, r.y, r.width - 36f, r.height), text, ToggleStyle);
            return Tapped(r) ? !on : on;
        }

        private static GUIStyle cellStyle, toggleStyle;
        private static GUIStyle CellStyle { get { return cellStyle ?? (cellStyle = new GUIStyle(skin.box) { name = Cell }); } }
        private static GUIStyle ToggleStyle
        { get { return toggleStyle ?? (toggleStyle = new GUIStyle(skin.label) { fontSize = 15, alignment = TextAnchor.MiddleLeft }); } }

        public static float HorizontalSlider(Rect r, float value, float min, float max)
        {
            float share = Mathf.InverseLerp(min, max, value), y = r.center.y;
            if (g != null)
            {
                g.Slant(r.x - 2f, y - 7f, r.width + 4f, 14f, 3f, Shade(new Color(.62f, .5f, .3f)), Shade(new Color(.3f, .22f, .14f)));
                g.Slant(r.x, y - 5f, r.width, 10f, 2f, Shade(Night), Shade(Night));
                g.Slant(r.x, y - 5f, r.width * share, 10f, 2f, Shade(new Color(.4f, .8f, 1f)), Shade(new Color(.1f, .35f, .9f)));
                g.Disc(new Vector2(r.x + r.width * share, y), 13f, Shade(Color.white), Shade(Gold));
            }
            if (!live || !allowed) return value;
            Event e = Event.current;
            var reach = new Rect(r.x - 14f, r.y - 8f, r.width + 28f, r.height + 16f);
            if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && reach.Contains(e.mousePosition))
            {
                value = Mathf.Lerp(min, max, Mathf.Clamp01((e.mousePosition.x - r.x) / r.width));
                e.Use();
            }
            return value;
        }

        // ---- Pictures

        // Texture area that fills a box of the given shape. focusY 0 keeps the top, where faces are.
        private static Rect Cover(Texture picture, float shape, float focusY)
        {
            float own = picture.width / (float)Mathf.Max(1, picture.height), w = 1f, h = 1f;
            if (own > shape) w = shape / own; else h = own / shape;
            return new Rect((1f - w) * .5f, (1f - h) * focusY, w, h);
        }

        public static void DrawTexture(Rect r, Texture picture) { DrawTexture(r, picture, ScaleMode.StretchToFill); }
        public static void DrawTexture(Rect r, Texture picture, ScaleMode mode, bool alpha) { DrawTexture(r, picture, mode); }

        public static void DrawTexture(Rect r, Texture picture, ScaleMode mode)
        {
            if (g == null || picture == null) return;
            if (ReferenceEquals(picture, Texture2D.whiteTexture)) { g.Box(r.x, r.y, r.width, r.height, Shade(Color.white)); return; }
            var uv = new Rect(0f, 0f, 1f, 1f);
            if (mode == ScaleMode.ScaleAndCrop) uv = Cover(picture, r.width / Mathf.Max(1f, r.height), .5f);
            else if (mode == ScaleMode.ScaleToFit)
            {
                float own = picture.width / (float)Mathf.Max(1, picture.height), w = Mathf.Min(r.width, r.height * own), h = w / own;
                r = new Rect(r.center.x - w * .5f, r.center.y - h * .5f, w, h);
            }
            g.Picture(picture, Leaning(r, 0f), uv, Shade(Color.white));
        }

        /// <summary>uv has its origin at the bottom, as in Unity's GUI.</summary>
        public static void DrawTextureWithTexCoords(Rect r, Texture picture, Rect uv)
        {
            if (g != null && picture != null)
                g.Picture(picture, Leaning(r, 0f), new Rect(uv.x, 1f - uv.yMax, uv.width, uv.height), Shade(Color.white));
        }

        // ---- Groups

        /// <summary>Turns what is drawn until EndTurn about a point, in degrees.</summary>
        public static void BeginTurn(float degrees, Vector2 pivot)
        {
            if (g == null) return;
            g.Push();
            g.Translate(pivot.x, pivot.y); g.Rotate(degrees * Mathf.Deg2Rad); g.Translate(-pivot.x, -pivot.y);
        }

        public static void EndTurn() { if (g != null) g.Pop(); }

        private static void Enter(Rect area, Vector2 origin)
        {
            if (g == null) return;
            Rect target = new Rect(g.Point(area.x, area.y), Vector2.zero);
            target.max = g.Point(area.xMax, area.yMax);
            clips.Push(new Clip { area = target, mark = g.Here() });
            g.Push();
            g.Translate(origin.x, origin.y);
        }

        private static void Leave()
        {
            if (g == null) return;
            g.Pop();
            Clip clip = clips.Pop();
            g.Trim(clip.mark, clip.area);
        }

        public static void BeginGroup(Rect r) { if (live) Native.BeginGroup(r); Enter(r, r.position); }
        public static void EndGroup() { if (live) Native.EndGroup(); Leave(); }

        private static Rect scrollArea, scrollContent;
        private static Vector2 scrollAt;

        public static Vector2 BeginScrollView(Rect area, Vector2 at, Rect content)
        {
            float room = Mathf.Max(0f, content.height - area.height);
            if (live)
            {
                Event e = Event.current;
                Vector2 finger = e.mousePosition;
                if (e.type == EventType.MouseDown && area.Contains(finger)) { gripped = area; lastY = finger.y; }
                bool held = gripped == area;
                if (held && e.type == EventType.MouseDrag)
                {
                    float move = finger.y - lastY;
                    lastY = finger.y;
                    dragged += Mathf.Abs(move);
                    if (!dragging && dragged > 9f) { dragging = true; GUIUtility.hotControl = 0; }
                    if (dragging) { at.y -= move; speed = Mathf.Lerp(speed, -move / Mathf.Max(.004f, Time.unscaledDeltaTime), .5f); }
                }
                // Keeps gliding after the finger lifts.
                if (held && !down && e.type == EventType.Repaint && Mathf.Abs(speed) > 8f)
                {
                    at.y += speed * Time.unscaledDeltaTime;
                    speed *= Mathf.Exp(-4.5f * Time.unscaledDeltaTime);
                }
            }
            at.y = Mathf.Clamp(at.y, 0f, room);
            if (live) at = Native.BeginScrollView(area, at, content, false, false, GUIStyle.none, GUIStyle.none);
            scrollArea = area; scrollContent = content; scrollAt = at;
            Enter(area, new Vector2(area.x - at.x - content.x, area.y - at.y - content.y));
            return at;
        }

        public static void EndScrollView()
        {
            if (live) Native.EndScrollView();
            Leave();
            if (g == null || scrollContent.height <= scrollArea.height + 1f) return;
            float share = scrollArea.height / scrollContent.height, bar = Mathf.Max(28f, scrollArea.height * share);
            float y = scrollArea.y + (scrollArea.height - bar) * Mathf.Clamp01(scrollAt.y / (scrollContent.height - scrollArea.height));
            g.Box(scrollArea.xMax - 5f, scrollArea.y, 3f, scrollArea.height, new Color(.1f, .15f, .35f, .6f));
            g.Box(scrollArea.xMax - 6f, y, 5f, bar, Gold, new Color(.7f, .5f, .2f));
        }
    }
}

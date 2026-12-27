using System.Collections.Generic;
using UnityEngine;

namespace MythicChronicles
{
    /// <summary>Supplies glyph quads so the canvas does not depend on a live font.</summary>
    public interface IComicFont
    {
        Texture Texture { get; }
        /// <summary>Pixel size the metrics below are measured at.</summary>
        float Size { get; }
        /// <summary>Rect is relative to the pen on the baseline, y down. Corners run top-left, top-right, bottom-right, bottom-left.</summary>
        bool Glyph(char c, out Rect box, out Vector2 uvA, out Vector2 uvB, out Vector2 uvC, out Vector2 uvD, out float advance);
    }

    /// <summary>
    /// Immediate-mode 2D drawing that collects triangles, in design pixels with y
    /// down. It makes no Unity engine calls, so a frame can also be rasterized
    /// outside Unity to review it. ComicSurface turns the batches into meshes.
    /// </summary>
    public sealed class ComicCanvas
    {
        /// <summary>Paint covers what is below, Glow adds light, Text samples a font.</summary>
        public enum Ink { Paint, Glow, Text }

        public sealed class Batch
        {
            public Ink ink;
            /// <summary>Null means the soft brush: opaque in the middle, fading at both u edges.</summary>
            public Texture texture;
            public readonly List<Vector3> vertices = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<Color32> colors = new List<Color32>();
            public readonly List<int> triangles = new List<int>();
        }

        private const int MaxBatchVertices = 60000;
        private readonly List<Batch> pool = new List<Batch>();
        private int used;
        public int BatchCount { get { return used; } }
        public Batch this[int index] { get { return pool[index]; } }
        public IComicFont Font;

        // Current transform: scale and rotate about a pivot, then offset.
        private float ma = 1f, mb, mc, md = 1f, mx, my;
        private readonly Stack<float[]> saved = new Stack<float[]>();
        /// <summary>Multiplies the alpha of everything drawn.</summary>
        public float Alpha = 1f;

        public void Clear()
        {
            for (int i = 0; i < used; i++)
            {
                Batch b = pool[i];
                b.vertices.Clear(); b.uv.Clear(); b.colors.Clear(); b.triangles.Clear();
                b.texture = null;
            }
            used = 0;
            saved.Clear();
            ma = md = 1f; mb = mc = mx = my = 0f; Alpha = 1f;
        }

        public void Push() { saved.Push(new[] { ma, mb, mc, md, mx, my, Alpha }); }

        public void Pop()
        {
            float[] m = saved.Pop();
            ma = m[0]; mb = m[1]; mc = m[2]; md = m[3]; mx = m[4]; my = m[5]; Alpha = m[6];
        }

        public void Translate(float x, float y) { mx += ma * x + mc * y; my += mb * x + md * y; }

        public void Scale(float x, float y) { ma *= x; mb *= x; mc *= y; md *= y; }

        public void Rotate(float radians)
        {
            float c = Mathf.Cos(radians), s = Mathf.Sin(radians);
            float a = ma * c + mc * s, b = mb * c + md * s;
            mc = -ma * s + mc * c; md = -mb * s + md * c;
            ma = a; mb = b;
        }

        public void ScaleAbout(Vector2 pivot, float scale)
        {
            Translate(pivot.x, pivot.y); Scale(scale, scale); Translate(-pivot.x, -pivot.y);
        }

        /// <summary>Where a point lands after the current transform.</summary>
        public Vector2 Point(float x, float y) { return new Vector2(ma * x + mc * y + mx, mb * x + md * y + my); }

        // ---- Clipping: note where the drawing stands, draw, then trim what was added.

        public struct Mark { public int batch, triangle; }

        public Mark Here() { return new Mark { batch = used - 1, triangle = used > 0 ? pool[used - 1].triangles.Count : 0 }; }

        private readonly List<int> kept = new List<int>();
        private readonly List<int> shape = new List<int>(), cut = new List<int>();

        /// <summary>Cuts everything drawn since the mark to an area, in transformed units.</summary>
        public void Trim(Mark mark, Rect area)
        {
            for (int i = Mathf.Max(0, mark.batch); i < used; i++)
            {
                Batch b = pool[i];
                int from = i == mark.batch ? mark.triangle : 0;
                kept.Clear();
                for (int t = from; t < b.triangles.Count; t += 3)
                {
                    shape.Clear();
                    shape.Add(b.triangles[t]); shape.Add(b.triangles[t + 1]); shape.Add(b.triangles[t + 2]);
                    for (int side = 0; side < 4 && shape.Count > 0; side++) CutSide(b, area, side);
                    for (int k = 2; k < shape.Count; k++) { kept.Add(shape[0]); kept.Add(shape[k - 1]); kept.Add(shape[k]); }
                }
                b.triangles.RemoveRange(from, b.triangles.Count - from);
                b.triangles.AddRange(kept);
            }
        }

        private static float Inside(Vector3 p, Rect area, int side)
        { return side == 0 ? p.y - area.yMin : side == 1 ? area.yMax - p.y : side == 2 ? p.x - area.xMin : area.xMax - p.x; }

        private void CutSide(Batch b, Rect area, int side)
        {
            bool whole = true;
            foreach (int v in shape) if (Inside(b.vertices[v], area, side) < 0f) { whole = false; break; }
            if (whole) return;
            cut.Clear();
            for (int i = 0; i < shape.Count; i++)
            {
                int p = shape[i], q = shape[(i + 1) % shape.Count];
                float dp = Inside(b.vertices[p], area, side), dq = Inside(b.vertices[q], area, side);
                if (dp >= 0f) cut.Add(p);
                if (dp >= 0f == dq >= 0f) continue;
                float t = dp / (dp - dq);
                cut.Add(b.vertices.Count);
                b.vertices.Add(Vector3.Lerp(b.vertices[p], b.vertices[q], t));
                b.uv.Add(Vector2.Lerp(b.uv[p], b.uv[q], t));
                b.colors.Add(Color32.Lerp(b.colors[p], b.colors[q], t));
            }
            shape.Clear();
            shape.AddRange(cut);
        }

        private Batch Use(Ink ink, Texture texture, int vertices)
        {
            if (used > 0)
            {
                Batch last = pool[used - 1];
                if (last.ink == ink && ReferenceEquals(last.texture, texture) &&
                    last.vertices.Count + vertices <= MaxBatchVertices) return last;
            }
            if (used == pool.Count) pool.Add(new Batch());
            Batch next = pool[used++];
            next.ink = ink; next.texture = texture;
            return next;
        }

        private void Vertex(Batch b, float x, float y, float u, float v, Color color)
        {
            b.vertices.Add(new Vector3(ma * x + mc * y + mx, mb * x + md * y + my, 0f));
            b.uv.Add(new Vector2(u, v));
            b.colors.Add(new Color32(Channel(color.r), Channel(color.g), Channel(color.b), Channel(color.a * Alpha)));
        }

        private static byte Channel(float v) { return (byte)(Mathf.Clamp01(v) * 255f + .5f); }

        private static void Quad(Batch b, int first)
        {
            b.triangles.Add(first); b.triangles.Add(first + 1); b.triangles.Add(first + 2);
            b.triangles.Add(first); b.triangles.Add(first + 2); b.triangles.Add(first + 3);
        }

        // ---- Shapes. Corner order is always top-left, top-right, bottom-right, bottom-left.

        public void Fill(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color top, Color bottom, Ink ink = Ink.Paint)
        {
            Batch batch = Use(ink, null, 4);
            int first = batch.vertices.Count;
            Vertex(batch, a.x, a.y, .5f, .5f, top); Vertex(batch, b.x, b.y, .5f, .5f, top);
            Vertex(batch, c.x, c.y, .5f, .5f, bottom); Vertex(batch, d.x, d.y, .5f, .5f, bottom);
            Quad(batch, first);
        }

        public void Fill(Vector2[] quad, Color color) { Fill(quad[0], quad[1], quad[2], quad[3], color, color); }

        public void Box(float x, float y, float w, float h, Color color) { Box(x, y, w, h, color, color); }

        public void Box(float x, float y, float w, float h, Color top, Color bottom)
        {
            Fill(new Vector2(x, y), new Vector2(x + w, y), new Vector2(x + w, y + h), new Vector2(x, y + h), top, bottom);
        }

        /// <summary>A bar whose ends lean the same way as the cards.</summary>
        public void Slant(float x, float y, float w, float h, float lean, Color top, Color bottom)
        {
            Fill(new Vector2(x + lean, y), new Vector2(x + w + lean, y), new Vector2(x + w, y + h), new Vector2(x, y + h), top, bottom);
        }

        public void Polygon(IList<Vector2> points, Color color, Ink ink = Ink.Paint)
        {
            Batch b = Use(ink, null, points.Count);
            int first = b.vertices.Count;
            for (int i = 0; i < points.Count; i++) Vertex(b, points[i].x, points[i].y, .5f, .5f, color);
            for (int i = 2; i < points.Count; i++)
            { b.triangles.Add(first); b.triangles.Add(first + i - 1); b.triangles.Add(first + i); }
        }

        /// <summary>
        /// Draws part of a texture into a leaning card. Subdivided, so the picture stays
        /// straight instead of folding along the diagonal. uv rect has its origin top-left.
        /// </summary>
        public void Picture(Texture texture, Vector2[] quad, Rect uv, Color color)
        {
            const int steps = 6;
            Batch b = Use(Ink.Paint, texture, (steps + 1) * (steps + 1));
            int first = b.vertices.Count;
            float left = Mathf.Min(quad[0].x, quad[3].x), right = Mathf.Max(quad[1].x, quad[2].x);
            for (int j = 0; j <= steps; j++)
                for (int i = 0; i <= steps; i++)
                {
                    float s = i / (float)steps, t = j / (float)steps;
                    Vector2 p = Vector2.Lerp(Vector2.Lerp(quad[0], quad[1], s), Vector2.Lerp(quad[3], quad[2], s), t);
                    float u = (p.x - left) / Mathf.Max(1f, right - left);
                    Vertex(b, p.x, p.y, uv.x + uv.width * u, 1f - (uv.y + uv.height * t), color);
                }
            for (int j = 0; j < steps; j++)
                for (int i = 0; i < steps; i++)
                {
                    int k = first + j * (steps + 1) + i;
                    b.triangles.Add(k); b.triangles.Add(k + 1); b.triangles.Add(k + steps + 2);
                    b.triangles.Add(k); b.triangles.Add(k + steps + 2); b.triangles.Add(k + steps + 1);
                }
        }

        public void PictureDisc(Texture texture, Vector2 centre, float radius, Rect uv, Color color)
        {
            const int steps = 28;
            Batch b = Use(Ink.Paint, texture, steps + 1);
            int first = b.vertices.Count;
            Vertex(b, centre.x, centre.y, uv.center.x, 1f - uv.center.y, color);
            for (int i = 0; i < steps; i++)
            {
                float a = i * 2f * Mathf.PI / steps, c = Mathf.Cos(a), s = Mathf.Sin(a);
                Vertex(b, centre.x + c * radius, centre.y + s * radius,
                    uv.center.x + c * uv.width * .5f, 1f - (uv.center.y + s * uv.height * .5f), color);
            }
            for (int i = 0; i < steps; i++)
            { b.triangles.Add(first); b.triangles.Add(first + 1 + i); b.triangles.Add(first + 1 + (i + 1) % steps); }
        }

        /// <summary>A soft-edged stroke. Widths are full widths at each end.</summary>
        public void Line(Vector2 a, Vector2 b, float widthA, float widthB, Color from, Color to, Ink ink)
        {
            Vector2 d = b - a;
            float length = d.magnitude;
            if (length < .01f) return;
            Vector2 n = new Vector2(-d.y, d.x) / length * .5f;
            Batch batch = Use(ink, null, 4);
            int first = batch.vertices.Count;
            Vertex(batch, a.x - n.x * widthA, a.y - n.y * widthA, 0f, .5f, from);
            Vertex(batch, a.x + n.x * widthA, a.y + n.y * widthA, 1f, .5f, from);
            Vertex(batch, b.x + n.x * widthB, b.y + n.y * widthB, 1f, .5f, to);
            Vertex(batch, b.x - n.x * widthB, b.y - n.y * widthB, 0f, .5f, to);
            Quad(batch, first);
        }

        public void Line(Vector2 a, Vector2 b, float width, Color color, Ink ink = Ink.Paint)
        { Line(a, b, width, width, color, color, ink); }

        /// <summary>Closed outline with mitred corners.</summary>
        public void Outline(Vector2[] quad, float width, Color color, Ink ink = Ink.Paint)
        {
            for (int i = 0; i < quad.Length; i++)
            {
                Vector2 a = quad[i], b = quad[(i + 1) % quad.Length];
                Vector2 d = (b - a).normalized * width * .35f;
                Line(a - d, b + d, width, color, ink);
            }
        }

        /// <summary>A joined stroke through many points, so bends have no gaps or bright overlaps.</summary>
        public void Path(IList<Vector2> points, float widthA, float widthB, Color from, Color to, Ink ink)
        {
            int n = points.Count;
            if (n < 2) return;
            Batch b = Use(ink, null, n * 2);
            int first = b.vertices.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 d = points[Mathf.Min(i + 1, n - 1)] - points[Mathf.Max(i - 1, 0)];
                float length = Mathf.Max(.01f, d.magnitude), t = i / (n - 1f);
                Vector2 side = new Vector2(-d.y, d.x) / length * Mathf.Lerp(widthA, widthB, t) * .5f;
                Color color = Color.Lerp(from, to, t);
                Vertex(b, points[i].x - side.x, points[i].y - side.y, 0f, .5f, color);
                Vertex(b, points[i].x + side.x, points[i].y + side.y, 1f, .5f, color);
            }
            for (int i = 0; i < n - 1; i++)
            {
                int k = first + i * 2;
                b.triangles.Add(k); b.triangles.Add(k + 1); b.triangles.Add(k + 3);
                b.triangles.Add(k); b.triangles.Add(k + 3); b.triangles.Add(k + 2);
            }
        }

        /// <summary>Elliptical arc. taper thins both ends, for crescents and slashes.</summary>
        public void Arc(Vector2 centre, float rx, float ry, float angle, float sweep, float width, Color color, Ink ink, bool taper = false, float tilt = 0f)
        {
            int steps = Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(sweep) * 7f), 5, 44);
            Batch b = Use(ink, null, (steps + 1) * 2);
            int first = b.vertices.Count;
            float ct = Mathf.Cos(tilt), st = Mathf.Sin(tilt);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps, a = angle + sweep * t, c = Mathf.Cos(a), s = Mathf.Sin(a);
                float w = width * .5f * (taper ? Mathf.Sin(Mathf.PI * t) : 1f);
                float ix = (rx - w) * c, iy = (ry - w) * s, ox = (rx + w) * c, oy = (ry + w) * s;
                Vertex(b, centre.x + ix * ct - iy * st, centre.y + ix * st + iy * ct, 0f, .5f, color);
                Vertex(b, centre.x + ox * ct - oy * st, centre.y + ox * st + oy * ct, 1f, .5f, color);
            }
            for (int i = 0; i < steps; i++)
            {
                int k = first + i * 2;
                b.triangles.Add(k); b.triangles.Add(k + 1); b.triangles.Add(k + 3);
                b.triangles.Add(k); b.triangles.Add(k + 3); b.triangles.Add(k + 2);
            }
        }

        public void Ring(Vector2 centre, float radius, float width, Color color, Ink ink = Ink.Paint)
        { Arc(centre, radius, radius, 0f, Mathf.PI * 2f, width, color, ink); }

        /// <summary>Radial fade from the middle color to the edge color.</summary>
        public void Disc(Vector2 centre, float radius, Color middle, Color edge, Ink ink = Ink.Paint)
        {
            const int steps = 26;
            Batch b = Use(ink, null, steps + 1);
            int first = b.vertices.Count;
            Vertex(b, centre.x, centre.y, .5f, .5f, middle);
            for (int i = 0; i < steps; i++)
            {
                float a = i * 2f * Mathf.PI / steps;
                Vertex(b, centre.x + Mathf.Cos(a) * radius, centre.y + Mathf.Sin(a) * radius, .5f, .5f, edge);
            }
            for (int i = 0; i < steps; i++)
            { b.triangles.Add(first); b.triangles.Add(first + 1 + i); b.triangles.Add(first + 1 + (i + 1) % steps); }
        }

        /// <summary>A light: bright core falling away quickly.</summary>
        public void Glow(Vector2 centre, float radius, Color color, float alpha)
        {
            alpha = Mathf.Clamp01(alpha);
            if (alpha <= .003f || radius <= .5f) return;
            Disc(centre, radius, Tint(color, alpha * .38f), Tint(color, 0f), Ink.Glow);
            Disc(centre, radius * .5f, Tint(color, alpha * .5f), Tint(color, 0f), Ink.Glow);
            Disc(centre, radius * .2f, new Color(1f, 1f, 1f, alpha * .6f), Tint(color, 0f), Ink.Glow);
        }

        public static Color Tint(Color c, float alpha) { return new Color(c.r, c.g, c.b, alpha); }

        // ---- Text

        public float Measure(string text, float size)
        {
            if (Font == null || string.IsNullOrEmpty(text)) return 0f;
            float width = 0f;
            foreach (char ch in text)
            {
                Rect box; Vector2 a, b, c, d; float advance;
                if (Font.Glyph(ch, out box, out a, out b, out c, out d, out advance)) width += advance;
            }
            return width * size / Font.Size;
        }

        /// <summary>One line, vertically centred on y. anchor 0 = left, .5 = middle, 1 = right. Shrinks to fit maxWidth.</summary>
        public void Text(string text, float x, float y, float size, Color color, float anchor = .5f,
            float outline = 0f, float maxWidth = 0f, float lean = 0f)
        {
            if (Font == null || string.IsNullOrEmpty(text) || color.a <= 0f) return;
            float width = Measure(text, size);
            if (maxWidth > 0f && width > maxWidth) { size *= maxWidth / width; width = maxWidth; }
            float left = x - width * anchor, baseline = y + size * .35f;
            if (outline > 0f)
            {
                Color ink = new Color(.02f, .02f, .07f, color.a * .9f);
                float d = outline * .7f;
                Run(text, left - outline, baseline, size, ink, lean); Run(text, left + outline, baseline, size, ink, lean);
                Run(text, left, baseline - outline, size, ink, lean); Run(text, left, baseline + outline, size, ink, lean);
                Run(text, left - d, baseline - d, size, ink, lean); Run(text, left + d, baseline - d, size, ink, lean);
                Run(text, left - d, baseline + d, size, ink, lean); Run(text, left + d, baseline + d, size, ink, lean);
            }
            Run(text, left, baseline, size, color, lean);
        }

        private void Run(string text, float x, float baseline, float size, Color color, float lean)
        {
            float k = size / Font.Size;
            Batch batch = Use(Ink.Text, Font.Texture, text.Length * 4);
            foreach (char ch in text)
            {
                Rect box; Vector2 a, b, c, d; float advance;
                if (!Font.Glyph(ch, out box, out a, out b, out c, out d, out advance)) continue;
                int first = batch.vertices.Count;
                float l = x + box.xMin * k, r = x + box.xMax * k, t = box.yMin * k, e = box.yMax * k;
                Vertex(batch, l - t * lean, baseline + t, a.x, a.y, color);
                Vertex(batch, r - t * lean, baseline + t, b.x, b.y, color);
                Vertex(batch, r - e * lean, baseline + e, c.x, c.y, color);
                Vertex(batch, l - e * lean, baseline + e, d.x, d.y, color);
                Quad(batch, first);
                x += advance * k;
            }
        }
    }
}

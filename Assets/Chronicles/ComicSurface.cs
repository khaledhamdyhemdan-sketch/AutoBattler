using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MythicChronicles
{
    /// <summary>
    /// Puts a ComicCanvas on screen: one mesh per batch, in order, under an
    /// orthographic camera. The drawing fills the camera whatever the phone's shape.
    /// </summary>
    public sealed class ComicSurface : MonoBehaviour
    {
        // Shorter screens than this keep the height and leave space at the sides.
        private const float MinHeight = 1300f;

        private sealed class DynamicFont : IComicFont
        {
            private readonly int Pixels;
            private readonly Font font;
            private readonly string letters;

            public DynamicFont(int pixels)
            {
                Pixels = pixels;
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                var text = new System.Text.StringBuilder();
                for (char c = ' '; c < 127; c++) text.Append(c);
                text.Append("\u2022\u2013\u2014\u2605\u2606\u25cf\u2019\u00e9\u00fc\u00f6");
                letters = text.ToString();
            }

            public Texture Texture { get { return font.material.mainTexture; } }
            public float Size { get { return Pixels; } }

            /// <summary>Keeps every letter in the atlas so its layout is settled before drawing.</summary>
            public void Prepare() { font.RequestCharactersInTexture(letters, Pixels, FontStyle.Bold); }

            public bool Glyph(char c, out Rect box, out Vector2 uvA, out Vector2 uvB, out Vector2 uvC, out Vector2 uvD, out float advance)
            {
                CharacterInfo info;
                if (!font.GetCharacterInfo(c, out info, Pixels, FontStyle.Bold))
                {
                    box = default(Rect); uvA = uvB = uvC = uvD = default(Vector2); advance = 0f;
                    return false;
                }
                box = new Rect(info.minX, -info.maxY, info.maxX - info.minX, info.maxY - info.minY);
                uvA = info.uvTopLeft; uvB = info.uvTopRight; uvC = info.uvBottomRight; uvD = info.uvBottomLeft;
                advance = info.advance;
                return true;
            }
        }

        private sealed class Sheet { public GameObject node; public Mesh mesh; public MeshRenderer renderer; }
        private struct Look { public ComicCanvas.Ink ink; public Texture texture; }

        private readonly List<Sheet> sheets = new List<Sheet>();
        private readonly Dictionary<Look, Material> materials = new Dictionary<Look, Material>();
        private readonly ComicCanvas canvas = new ComicCanvas();
        private DynamicFont font;
        /// <summary>Letter size in the font atlas. Set before the first frame; menus use smaller text than battles.</summary>
        public int fontPixels = 64;
        private Shader shader;
        private Texture2D paintBrush, glowBrush;

        /// <summary>Starts a frame. Draw on the result, then call Show.</summary>
        public ComicCanvas Begin()
        {
            if (font == null)
            {
                font = new DynamicFont(fontPixels);
                canvas.Font = font;
                shader = Resources.Load<Shader>("Chronicles/Comic/ComicInk");
                if (shader == null) shader = ChroniclesShaders.FindAny("Chronicles/ComicInk", "Sprites/Default");
                paintBrush = Brush(false); glowBrush = Brush(true);
            }
            font.Prepare();
            canvas.Clear();
            return canvas;
        }

        /// <summary>How tall the drawing is, given its width, on a screen of this shape.</summary>
        public static float HeightFor(float designWidth, float aspect)
        { return Mathf.Max(MinHeight, designWidth / Mathf.Max(.2f, aspect)); }

        /// <summary>Maps design pixels to screen pixels, for buttons drawn by the surface.</summary>
        public static Matrix4x4 ScreenMatrix(float designWidth, int screenWidth, int screenHeight)
        {
            float scale = screenHeight / HeightFor(designWidth, screenWidth / (float)Mathf.Max(1, screenHeight));
            return Matrix4x4.TRS(new Vector3((screenWidth - designWidth * scale) * .5f, 0f, 0f),
                Quaternion.identity, new Vector3(scale, scale, 1f));
        }

        public void Show(Camera view, float designWidth, float designHeight)
        {
            float unit = 2f * view.orthographicSize / designHeight;
            // In front of wherever this camera stands, so two screens can exist side by side.
            Vector3 eye = view.transform.position;
            transform.position = new Vector3(eye.x - designWidth * unit * .5f, eye.y + view.orthographicSize, 0f);
            transform.localScale = new Vector3(unit, -unit, 1f);
            var everywhere = new Bounds(new Vector3(designWidth * .5f, designHeight * .5f, 0f), new Vector3(designWidth * 4f, designHeight * 4f, 1f));
            for (int i = 0; i < canvas.BatchCount; i++)
            {
                ComicCanvas.Batch batch = canvas[i];
                Sheet sheet = SheetAt(i);
                sheet.mesh.Clear();
                sheet.mesh.SetVertices(batch.vertices);
                sheet.mesh.SetUVs(0, batch.uv);
                sheet.mesh.SetColors(batch.colors);
                sheet.mesh.SetTriangles(batch.triangles, 0, false);
                sheet.mesh.bounds = everywhere;
                sheet.renderer.sharedMaterial = MaterialFor(batch);
                sheet.node.SetActive(true);
            }
            for (int i = canvas.BatchCount; i < sheets.Count; i++) sheets[i].node.SetActive(false);
            if (materials.Count > MaxMaterials) ForgetUnused();
        }

        // Browsing many portraits would otherwise keep every one of them in memory.
        private const int MaxMaterials = 160;

        private void ForgetUnused()
        {
            var shown = new HashSet<Material>();
            for (int i = 0; i < canvas.BatchCount; i++) shown.Add(sheets[i].renderer.sharedMaterial);
            var stale = new List<Look>();
            foreach (KeyValuePair<Look, Material> pair in materials) if (!shown.Contains(pair.Value)) stale.Add(pair.Key);
            foreach (Look look in stale) { Discard(materials[look]); materials.Remove(look); }
            foreach (Sheet sheet in sheets) if (!sheet.node.activeSelf) sheet.renderer.sharedMaterial = null;
        }

        private Sheet SheetAt(int index)
        {
            if (index < sheets.Count) return sheets[index];
            var node = new GameObject("Comic sheet " + index);
            node.transform.SetParent(transform, false);
            var mesh = new Mesh { name = node.name };
            mesh.MarkDynamic();
            node.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = node.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.sortingOrder = index;
            var sheet = new Sheet { node = node, mesh = mesh, renderer = renderer };
            sheets.Add(sheet);
            return sheet;
        }

        private Material MaterialFor(ComicCanvas.Batch batch)
        {
            bool glow = batch.ink == ComicCanvas.Ink.Glow;
            Texture texture = batch.texture != null ? batch.texture : glow ? glowBrush : paintBrush;
            var look = new Look { ink = batch.ink, texture = texture };
            Material material;
            if (materials.TryGetValue(look, out material)) return material;
            material = shader == null ? null : new Material(shader) { mainTexture = texture };
            if (material != null && material.HasProperty("_Dst"))
            {
                material.SetFloat("_Dst", (float)(glow ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
                material.SetFloat("_Text", batch.ink == ComicCanvas.Ink.Text ? 1f : 0f);
            }
            materials.Add(look, material);
            return material;
        }

        // A line's cross-section: solid with a soft edge, plus a wide haze for glow.
        private static Texture2D Brush(bool glow)
        {
            const int width = 128;
            var texture = new Texture2D(width, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < width; x++)
            {
                float off = Mathf.Abs((x + .5f) / width * 2f - 1f), edge = Mathf.Clamp01((1f - off) / .45f);
                float solid = edge * edge * (3f - 2f * edge);
                texture.SetPixel(x, 0, new Color(1f, 1f, 1f, glow ? .3f * solid + .7f * (1f - off) * (1f - off) : solid));
            }
            texture.Apply();
            return texture;
        }

        private void OnDestroy()
        {
            foreach (Sheet sheet in sheets) Discard(sheet.mesh);
            foreach (Material material in materials.Values) Discard(material);
            Discard(paintBrush); Discard(glowBrush);
        }

        private static void Discard(Object thing)
        {
            if (thing == null) return;
            if (Application.isPlaying) Destroy(thing); else DestroyImmediate(thing);
        }
    }
}

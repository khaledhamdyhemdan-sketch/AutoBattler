using System.Collections.Generic;
using UnityEngine;

namespace MythicChronicles
{
    // A single transparent mesh per battle. Positions are in arena world space.
    internal sealed class LoomEffects
    {
        enum Shape { Blade, Pillar, Gate, Storm, Wave, Vortex, Bloom, Ward, Ice, Volley, Drain, Orbit }
        struct Cue
        {
            public Vector3 start, point;
            public Transform follow;
            public Shape shape;
            public float age, life, phase, size;
            public Color color;
            public int rays;
            public bool release;
        }
        readonly List<Cue> cues = new List<Cue>(36);
        readonly List<Vector3> vertices = new List<Vector3>(32000);
        readonly List<Color32> colors = new List<Color32>(32000);
        readonly List<Vector2> uv = new List<Vector2>(32000);
        readonly List<int> indices = new List<int>(48000);
        readonly Mesh mesh;
        readonly Material material;
        readonly Transform camera;
        readonly GameObject root;
        Color tint;
        Vector3 view, right, up;
        const float Tau = 2 * Mathf.PI;

        public LoomEffects(Transform owner, Camera cam)
        {
            camera = cam.transform;
            var shader = Resources.Load<Shader>("Chronicles/LoomGlow");
            if (!shader) { Debug.LogWarning("Missing Chronicles/LoomGlow"); return; }
            root = new GameObject("Loom skill ribbons");
            root.transform.SetParent(owner, true);
            mesh = new Mesh { name = "Loom dynamic ribbons" };
            mesh.MarkDynamic();
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            material = new Material(shader);
            var renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        public void Dispose()
        {
            if (mesh) Object.Destroy(mesh);
            if (material) Object.Destroy(material);
            if (root) Object.Destroy(root);
        }

        static Shape Style(string id, AbilityEffect e, bool big)
        {
            if (e == AbilityEffect.HealTeam || e == AbilityEffect.HealLowest) return Shape.Bloom;
            if (e == AbilityEffect.ShieldSelf || e == AbilityEffect.ShieldTeam || e == AbilityEffect.TauntGuard) return Shape.Ward;
            if (e == AbilityEffect.EnergizeTeam || e == AbilityEffect.Rally) return Shape.Orbit;
            if (big)
            {
                switch (id)
                {
                    case "zeus": case "thor": case "raijin": return Shape.Storm;
                    case "ra": case "apollo": case "amaterasu": case "amun": return Shape.Pillar;
                    case "artemis": case "robinhood": case "houyi": case "chingshih": return Shape.Volley;
                    case "poseidon": case "sobek": case "tsukuyomi": return Shape.Wave;
                    case "skadi": case "hel": return Shape.Ice;
                    case "set": case "apep": case "susanoo": return Shape.Vortex;
                    case "anubis": case "hades": case "izanami": return Shape.Gate;
                }
            }
            switch (e)
            {
                case AbilityEffect.LifeDrain: return Shape.Drain;
                case AbilityEffect.FrostStrike: return Shape.Ice;
                case AbilityEffect.StunStrike: return Shape.Storm;
                case AbilityEffect.Eclipse: return Shape.Gate;
                case AbilityEffect.WeakeningCurse: return Shape.Vortex;
                case AbilityEffect.BurningWave: return Shape.Wave;
                case AbilityEffect.AreaBlast: return Shape.Pillar;
                default: return Shape.Blade;
            }
        }

        public void Emit(string id, string element, AbilityEffect effect, bool big, Transform caster, Transform target, int beat, bool release)
        {
            if (!mesh || !caster || !target) return;
            int seed = 7;
            foreach (char ch in id) seed = (seed * 31 + ch) & 65535;
            Shape shape = Style(id, effect, big);
            float hue = element == "Fire" ? .045f : element == "Water" ? .55f :
                element == "Nature" ? .36f : element == "Light" ? .125f :
                element == "Darkness" ? .77f : .47f;
            if (shape == Shape.Bloom) hue = .41f;
            if (shape == Shape.Ice) hue = .53f;
            if (id == "anubis" && big) hue = .74f;
            if (cues.Count == 36) cues.RemoveAt(0);
            cues.Add(new Cue {
                start = caster.position + Vector3.up, point = target.position,
                follow = shape == Shape.Bloom || shape == Shape.Ward || shape == Shape.Orbit ? target : null,
                release = release, shape = shape, age = -beat * .085f, life = big ? 1.02f : .57f,
                size = big ? 1.08f : .73f, phase = (seed % 29) * .217f + beat * 2.1f,
                color = Color.HSVToRGB(Mathf.Repeat(hue + (seed % 11 - 5) * .006f,1), .83f, 1),
                rays = 5 + seed % 5
            });
        }

        public void Tick(float dt)
        {
            if (!mesh || !camera || (cues.Count == 0 && vertices.Count == 0)) return;
            view = camera.forward; right = camera.right; up = camera.up;
            vertices.Clear(); colors.Clear(); indices.Clear(); uv.Clear();
            for (int i = cues.Count - 1; i >= 0; --i)
            {
                Cue c = cues[i];
                if (c.age >= c.life) { cues.RemoveAt(i); continue; }
                if (c.age >= 0) Draw(c, c.age / c.life);
                c.age += dt;
                cues[i] = c;
            }
            mesh.Clear();
            if (vertices.Count == 0) return;
            mesh.SetVertices(vertices); mesh.SetColors(colors); mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0);
        }

        void Line(Vector3 a, Vector3 b, float w, float end)
        {
            int i = vertices.Count;
            if (i >= 64000) return;
            Vector3 side = Vector3.Cross(view, b-a).normalized;
            vertices.Add(a-side*w); vertices.Add(a+side*w);
            vertices.Add(b-side*end); vertices.Add(b+side*end);
            Color32 col = tint;
            for (int k = 0; k < 4; k++) { colors.Add(col); uv.Add(new Vector2(k%2,0)); }
            indices.Add(i); indices.Add(i+1); indices.Add(i+2);
            indices.Add(i+2); indices.Add(i+1); indices.Add(i+3);
        }
        static Vector3 Rad(float a) { return new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)); }
        Vector3 Face(float a) { return right*Mathf.Cos(a)+up*Mathf.Sin(a); }

        void Arc(Vector3 p, Vector3 x, Vector3 y, float angle, float sweep, float width)
        {
            Vector3 prev = p + x*Mathf.Cos(angle) + y*Mathf.Sin(angle);
            for (int j=1;j<=24;j++)
            {
                float a = angle + sweep*j/24f;
                Vector3 next = p + x*Mathf.Cos(a) + y*Mathf.Sin(a);
                float w = width * (sweep >= Tau ? 1 : Mathf.Sin(Mathf.PI*(j-.5f)/24));
                Line(prev,next,w,w);
                prev=next;
            }
        }

        void Draw(Cue c, float t)
        {
            float s=c.size, q=1-(1-t)*(1-t), spin=c.phase+q*4;
            Vector3 Y=Vector3.up, floor=(c.follow ? c.follow.position : c.point)+Y*.09f;
            Vector3 p=floor+Y*.84f;
            tint=c.color;
            tint.a=(1-t*t)*.73f;
            if (c.release && t < .43f)
            {
                float f=t/.43f;
                float radius=s*(.32f+.48f*f);
                Arc(c.start,right*radius,up*radius,spin,5.6f,.085f*s*(1-f));
                if ((p-c.start).sqrMagnitude > 1.5f)
                {
                    Vector3 a=c.start;
                    for(int j=1;j<=12;j++)
                    {
                        float u=j/12f;
                        Vector3 b=Vector3.Lerp(c.start,p,u)+Y*(.45f*s*Mathf.Sin(u*Mathf.PI));
                        Line(a,b,.048f*s*(1-f),.04f*s*(1-f));
                        a=b;
                    }
                }
            }
            float r=s*(.38f+.76f*q);
            Arc(floor,Vector3.right*r,Vector3.forward*r,spin,Tau,.048f*s*(1-t));
            for(int i=0;i<c.rays;i++)
            {
                float a=spin+Tau*i/c.rays;
                Vector3 v=Rad(a);
                Line(floor+v*r,floor+v*(r+.14f*s),.045f*s,0);
                Vector3 d=Face(a-q*3);
                Vector3 spark=p+d*s*(.15f+q*(.7f+i%3*.24f))-Y*t*t*.6f;
                Line(spark,spark+d*.23f*(1-t),.036f*s,0);
            }
            float w=s*(1-t);
            switch(c.shape)
            {
                case Shape.Pillar:
                    Line(floor,floor+Y*(2+3*s),.51f*w,.15f*w);
                    for(int i=0;i<3;i++)
                    {
                        Vector3 center=floor+Y*(.25f+i*.6f+q*1.6f);
                        Arc(center,Vector3.right*r,Vector3.forward*r,spin+i,4.9f,.075f*w);
                    }
                    break;
                case Shape.Gate:
                    Arc(p,right*r,up*r*1.36f,spin,Tau,.105f*w);
                    for(int i=0;i<c.rays;i++)
                    {
                        float a=spin+i*Tau/c.rays;
                        Line(p+Face(a)*r,p+Face(a+.48f)*r*(1-q),.093f*w,0);
                    }
                    break;
                case Shape.Storm:
                    for(int k=0;k<3;k++)
                    {
                        Vector3 last=p;
                        for(int j=1;j<=9;j++)
                        {
                            Vector3 next=p+Y*j*.38f+right*(Mathf.Sin(j*37+k*4+Mathf.Floor(t*16))*.29f+(k-1)*j*.12f);
                            Line(last,next,.098f*w,.052f*w); last=next;
                        }
                    }
                    break;
                case Shape.Vortex:
                case Shape.Bloom:
                    for(int k=0;k<3;k++)
                    {
                        Vector3 last=floor;
                        for(int j=1;j<=22;j++)
                        {
                            float u=j/22f, a=spin+k*Tau/3;
                            bool flower=c.shape==Shape.Bloom;
                            Vector3 next=floor+Y*u*(1.3f+q)+Rad(a+u*(flower?1:9))*s*(flower?Mathf.Sin(u*Mathf.PI):.2f+u*.72f);
                            Line(last,next,.068f*w,.052f*w); last=next;
                        }
                    }
                    break;
                case Shape.Ward:
                case Shape.Orbit:
                    for(int k=0;k<3;k++)
                    {
                        Vector3 x=Rad(spin+k*Tau/3);
                        Arc(p,x*s,Y*1.11f,spin,c.shape==Shape.Ward?Tau:4.4f,.059f*w);
                    }
                    break;
                case Shape.Ice:
                case Shape.Volley:
                    for(int i=0;i<7;i++)
                    {
                        Vector3 v=Rad(c.phase+i*Tau/7);
                        Vector3 foot=floor+v*.54f*s;
                        if(c.shape==Shape.Ice) Line(foot,foot+(Y+v*.42f)*(.76f+q+i%3*.33f)*s,.21f*w,0);
                        else Line(foot,foot+(Y+right*.42f)*(3.3f-q*3),.096f*w,0);
                    }
                    break;
                case Shape.Drain:
                    for(int i=0;i<3;i++)
                    {
                        float u=Mathf.Repeat(t*1.6f+i/3f,1);
                        Vector3 a=Vector3.Lerp(p,c.start,u)+Y*Mathf.Sin(u*Mathf.PI);
                        Line(a,Vector3.Lerp(a,c.start,.32f),.124f*w,0);
                    }
                    break;
                case Shape.Wave:
                    for(int i=0;i<3;i++)
                        Arc(floor+Y*(.16f+i*.28f),right*(r+i*.16f),Y*(.45f+q),spin*.12f,3.18f,.145f*w);
                    break;
                default:
                    Vector3 axis=Face(c.phase);
                    Arc(p,axis*1.56f*s,Face(c.phase+1.57f)*.55f*s,spin-c.phase-2.7f,3.7f,.21f*w);
                    Line(p-axis*s,p+axis*s,.14f*w,0);
                    break;
            }
        }
    }
}

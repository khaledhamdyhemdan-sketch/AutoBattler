using System.Collections.Generic;
using UnityEngine;

namespace MythicChronicles
{
    // A single transparent mesh per battle. Positions are in arena world space.
    internal sealed class LoomEffects
    {
        enum Shape { Blade, Pillar, Gate, Storm, Wave, Vortex, Bloom, Ward, Ice, Volley, Drain, Orbit }
        enum Motif { Wings, Sun, Talons, Fangs, Moon, Coil, Lotus, Portal, Spear, Shield, Bolt, Hammer, Eye, Clock, Scales, Stars }

        static Motif Resolve(string id, bool big, out int count)
        {
            switch (id)
            {
                case "horus": count = big ? 6 : 3; return big ? Motif.Wings : Motif.Talons;
                case "anubis": count = big ? 3 : 2; return big ? Motif.Portal : Motif.Scales;
                case "ra": count = big ? 12 : 6; return big ? Motif.Sun : Motif.Sun;
                case "sobek": count = big ? 6 : 3; return big ? Motif.Fangs : Motif.Shield;
                case "set": count = big ? 3 : 2; return big ? Motif.Coil : Motif.Talons;
                case "isis": count = big ? 7 : 4; return big ? Motif.Wings : Motif.Lotus;
                case "sekhmet": count = big ? 4 : 3; return big ? Motif.Fangs : Motif.Talons;
                case "nephthys": count = big ? 5 : 2; return big ? Motif.Stars : Motif.Moon;
                case "bastet": count = big ? 3 : 4; return big ? Motif.Moon : Motif.Talons;
                case "maat": count = big ? 4 : 2; return big ? Motif.Scales : Motif.Scales;
                case "athena": count = big ? 6 : 1; return big ? Motif.Shield : Motif.Spear;
                case "artemis": count = big ? 5 : 1; return big ? Motif.Moon : Motif.Spear;
                case "hades": count = big ? 4 : 2; return big ? Motif.Portal : Motif.Coil;
                case "persephone": count = big ? 8 : 5; return big ? Motif.Lotus : Motif.Lotus;
                case "heracles": count = big ? 8 : 2; return big ? Motif.Sun : Motif.Fangs;
                case "freyja": count = big ? 5 : 4; return big ? Motif.Wings : Motif.Stars;
                case "thor": count = big ? 3 : 1; return big ? Motif.Hammer : Motif.Hammer;
                case "odin": count = big ? 2 : 3; return big ? Motif.Stars : Motif.Wings;
                case "hel": count = big ? 5 : 1; return big ? Motif.Fangs : Motif.Moon;
                case "skadi": count = big ? 6 : 1; return big ? Motif.Stars : Motif.Spear;
                case "amaterasu": count = big ? 10 : 2; return big ? Motif.Sun : Motif.Coil;
                case "susanoo": count = big ? 4 : 2; return big ? Motif.Coil : Motif.Talons;
                case "sunwukong": count = big ? 6 : 1; return big ? Motif.Spear : Motif.Coil;
                case "guanyin": count = big ? 9 : 3; return big ? Motif.Lotus : Motif.Lotus;
                case "nezha": count = big ? 7 : 2; return big ? Motif.Lotus : Motif.Sun;
                case "morgana": count = big ? 4 : 2; return big ? Motif.Moon : Motif.Coil;
                case "merlin": count = big ? 12 : 3; return big ? Motif.Clock : Motif.Stars;
                case "arthur": count = big ? 5 : 3; return big ? Motif.Spear : Motif.Shield;
                case "cleopatra": count = big ? 3 : 2; return big ? Motif.Scales : Motif.Spear;
                case "joan": count = big ? 7 : 2; return big ? Motif.Sun : Motif.Shield;
                case "amun": count = big ? 9 : 1; return big ? Motif.Sun : Motif.Moon;
                case "apep": count = big ? 5 : 2; return big ? Motif.Coil : Motif.Fangs;
                case "zeus": count = big ? 5 : 1; return big ? Motif.Bolt : Motif.Bolt;
                case "nyx": count = big ? 8 : 2; return big ? Motif.Stars : Motif.Moon;
                case "baldr": count = big ? 5 : 4; return big ? Motif.Shield : Motif.Sun;
                case "fenrir": count = big ? 8 : 2; return big ? Motif.Fangs : Motif.Talons;
                case "izanagi": count = big ? 2 : 4; return big ? Motif.Portal : Motif.Shield;
                case "izanami": count = big ? 5 : 2; return big ? Motif.Portal : Motif.Moon;
                case "nuwa": count = big ? 5 : 4; return big ? Motif.Stars : Motif.Lotus;
                case "hundun": count = big ? 4 : 3; return big ? Motif.Coil : Motif.Fangs;
                case "apollo": count = big ? 8 : 1; return big ? Motif.Sun : Motif.Spear;
                case "poseidon": count = big ? 3 : 3; return big ? Motif.Spear : Motif.Shield;
                case "medusa": count = big ? 3 : 1; return big ? Motif.Eye : Motif.Eye;
                case "heimdall": count = big ? 6 : 3; return big ? Motif.Portal : Motif.Sun;
                case "loki": count = big ? 3 : 2; return big ? Motif.Fangs : Motif.Coil;
                case "eir": count = big ? 6 : 3; return big ? Motif.Lotus : Motif.Stars;
                case "tsukuyomi": count = big ? 4 : 1; return big ? Motif.Moon : Motif.Moon;
                case "raijin": count = big ? 4 : 2; return big ? Motif.Bolt : Motif.Bolt;
                case "tamamo": count = big ? 9 : 3; return big ? Motif.Coil : Motif.Coil;
                case "inari": count = big ? 7 : 4; return big ? Motif.Portal : Motif.Lotus;
                case "benzaiten": count = big ? 3 : 2; return big ? Motif.Coil : Motif.Moon;
                case "hachiman": count = big ? 5 : 2; return big ? Motif.Spear : Motif.Shield;
                case "erlangshen": count = big ? 3 : 1; return big ? Motif.Spear : Motif.Eye;
                case "zhongkui": count = big ? 4 : 4; return big ? Motif.Talons : Motif.Shield;
                case "change": count = big ? 3 : 1; return big ? Motif.Portal : Motif.Moon;
                case "fuxi": count = big ? 4 : 8; return big ? Motif.Stars : Motif.Clock;
                case "houyi": count = big ? 9 : 1; return big ? Motif.Sun : Motif.Spear;
                case "ladyofthelake": count = big ? 1 : 2; return big ? Motif.Spear : Motif.Coil;
                case "babayaga": count = big ? 2 : 5; return big ? Motif.Moon : Motif.Fangs;
                case "lancelot": count = big ? 2 : 1; return big ? Motif.Spear : Motif.Talons;
                case "scheherazade": count = big ? 9 : 3; return big ? Motif.Stars : Motif.Stars;
                case "robinhood": count = big ? 7 : 2; return big ? Motif.Spear : Motif.Spear;
                case "sinbad": count = big ? 4 : 1; return big ? Motif.Wings : Motif.Talons;
                case "guinevere": count = big ? 7 : 3; return big ? Motif.Shield : Motif.Lotus;
                case "alexander": count = big ? 6 : 3; return big ? Motif.Spear : Motif.Spear;
                case "hannibal": count = big ? 7 : 3; return big ? Motif.Fangs : Motif.Moon;
                case "leonidas": count = big ? 8 : 3; return big ? Motif.Shield : Motif.Shield;
                case "musashi": count = big ? 5 : 2; return big ? Motif.Talons : Motif.Talons;
                case "saladin": count = big ? 5 : 2; return big ? Motif.Shield : Motif.Wings;
                case "boudica": count = big ? 3 : 4; return big ? Motif.Talons : Motif.Sun;
                case "chingshih": count = big ? 6 : 1; return big ? Motif.Bolt : Motif.Talons;
                case "hypatia": count = big ? 7 : 6; return big ? Motif.Stars : Motif.Clock;
                default: count = 4; return Motif.Stars;
            }
        }

        struct Cue
        {
            public Vector3 start, point;
            public Transform follow;
            public Shape shape;
            public float age, life, phase, size;
            public Color color;
            public Motif motif;
            public int rays, count;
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
            int count;
            Motif motif = Resolve(id, big, out count);
            cues.Add(new Cue {
                motif = motif, count = count,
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

        // One signature at the source per cast. Individual hits still mark their own recipients.
        void Signature(Cue c, float t, float q)
        {
            int n = c.count;
            float s = c.size * (.76f + .34f * Mathf.Sin(Mathf.PI * q));
            float w = s * .084f * (1-t);
            Vector3 p = c.start + up * (.55f + q * .52f);
            Vector3 X = right*s, Y = up*s;
            float angle = q*2.4f + c.phase;
            for (int i=0; i<n; ++i)
            {
                float f = (i+.5f)/n;
                float a = angle + Tau*f;
                float offset = (2*f-1);
                Vector3 v = Face(a)*s;
                Vector3 b = p + X*offset;
                switch (c.motif)
                {
                    case Motif.Wings:
                        for (int sign=-1; sign<=1; sign+=2)
                        {
                            Vector3 tip = p + sign*X*(.5f+f)*(1+.48f*q) + Y*(1.3f*f-.6f+.45f*Mathf.Sin(q*5));
                            Vector3 bend = Vector3.Lerp(p,tip,.51f)+Y*.32f;
                            Line(p,bend,w*.35f,w); Line(bend,tip,w,0);
                        }
                        break;
                    case Motif.Sun:
                        Line(p+v*.44f,p+v*(.92f+(i%2)*.34f),w,0);
                        if(i==0) Arc(p,X*.46f,Y*.46f,0,Tau,w);
                        break;
                    case Motif.Talons:
                        Arc(b-X*offset*.54f,X*.45f+Y*.86f,Y*.38f-X*.54f,q*3+f*.5f,2.65f,w*1.6f);
                        break;
                    case Motif.Fangs:
                        for(int sign=-1;sign<=1;sign+=2)
                            Line(b+Y*sign*(1.3f-q),b+Y*sign*(.73f-q*.8f),w*1.44f,0);
                        break;
                    case Motif.Moon:
                        Arc(p,X*(.5f+f*.49f),Y*(.5f+f*.49f),a,3.7f,w*1.4f);
                        break;
                    case Motif.Coil:
                        Vector3 last=p;
                        for(int j=1;j<=12;j++)
                        {
                            float u=j/12f;
                            Vector3 next=p+Face(a+u*2.7f)*u*s*(.88f+.44f*q);
                            Line(last,next,w*(1-u+.08f),w*(1-u)); last=next;
                        }
                        break;
                    case Motif.Lotus:
                        Vector3 side=Face(a+1.57f)*s*.24f;
                        Line(p,p+v*.55f+side,0,w); Line(p,p+v*.55f-side,0,w);
                        Line(p+v*.55f+side,p+v,w,0); Line(p+v*.55f-side,p+v,w,0);
                        break;
                    case Motif.Portal:
                        float r=.3f+f*.8f;
                        Vector3 top=p+Y*r;
                        Line(top-X*r*.65f,top+X*r*.65f,w,w);
                        for(int sign=-1;sign<=1;sign+=2)
                            Line(top+sign*X*r*.51f,p+sign*X*r*.51f-Y*r,w,w*.4f);
                        break;
                    case Motif.Spear:
                        Vector3 tipPoint=b+Y*(1.35f-.45f*Mathf.Abs(offset)-q);
                        Line(tipPoint-Y*1.28f,tipPoint,w*.37f,w*.47f);
                        Line(tipPoint-Y*.4f,tipPoint,w*1.36f,0);
                        break;
                    case Motif.Shield:
                        if (n==2) { Arc(p,X*(.64f+f*.4f),Y*(.72f+f*.45f),0,Tau,w); break; }
                        Vector3 edge=p+Face(a+Tau/n)*s;
                        Line(p+v,edge,w,w); Line(p,p+v,0,w*.7f);
                        break;
                    case Motif.Bolt:
                        Vector3 joint=b+Y*.24f+X*Mathf.Sin(i+Mathf.Floor(t*15))*.25f;
                        Line(b+Y,joint,w*.3f,w); Line(joint,joint+X*.26f,w,w);
                        Line(joint+X*.26f,p-Y*.6f,w,0);
                        break;
                    case Motif.Hammer:
                        Vector3 shaft=Face(a+q*2)*s;
                        Vector3 cross=Face(a+q*2+1.57f)*s*.34f;
                        Line(p,p+shaft,w*.65f,w*.65f);
                        Line(p+shaft-cross,p+shaft+cross,w*2.7f,w*2.7f);
                        break;
                    case Motif.Eye:
                        Arc(p,X*(.68f+.4f*f),Y*(.12f+.36f*Mathf.Sin(q*3)),0,Tau,w);
                        if(i==0) Line(p-Y*.32f,p+Y*.32f,w*1.5f,w*.2f);
                        break;
                    case Motif.Clock:
                        Line(p+v*.8f,p+v,w,w);
                        if(i==0) { Line(p,p+Face(q*11)*s*.84f,w,w); Line(p,p+Face(q*3)*s*.5f,w,w); }
                        break;
                    case Motif.Scales:
                        float tilt=.38f*Mathf.Sin(q*7)*(1-q);
                        Vector3 pivot=b+Y*(offset*tilt);
                        Line(p,pivot,w,w); Line(pivot,pivot-Y*.6f,w*.32f,w*.32f);
                        Arc(pivot-Y*.52f,X*.24f,Y*.18f,Mathf.PI,Mathf.PI,w);
                        break;
                    case Motif.Stars:
                        Vector3 star=p+v*(.7f+.31f*Mathf.Sin(i+q*5));
                        Line(star-X*.16f,star+X*.16f,w*.6f,w*.6f);
                        Line(star-Y*.23f,star+Y*.23f,w,w);
                        break;
                }
            }
        }

        void Draw(Cue c, float t)
        {
            float s=c.size, q=1-(1-t)*(1-t), spin=c.phase+q*4;
            Vector3 Y=Vector3.up, floor=(c.follow ? c.follow.position : c.point)+Y*.09f;
            Vector3 p=floor+Y*.84f;
            tint=c.color;
            tint.a=(1-t*t)*.73f;
            if (c.release) Signature(c,t,q);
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
            if (!c.release && cues.Count > 8)
            {
                tint.a *= .68f;
                s *= .78f;
                c.rays = 3;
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
            // Keep the impact visible without stacking full-height effects in dense fights.
            if (!c.release && cues.Count > 14 && c.shape != Shape.Blade)
            {
                Line(floor,p+Y*.62f,.18f*w,0);
                return;
            }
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

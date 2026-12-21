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
            public Transform follow, source, socket;
            public Shape shape;
            public float age, life, phase, size;
            public Color color;
            public Motif motif;
            public int rays, count;
            public bool release, major;
            public string hero;
            public int salt;
        }
        readonly List<Cue> cues = new List<Cue>(36);
        readonly List<Vector3> vertices = new List<Vector3>(32000);
        readonly List<Color32> colors = new List<Color32>(32000);
        readonly List<Vector2> uv = new List<Vector2>(32000);
        readonly List<int> indices = new List<int>(48000);
        readonly Mesh mesh;
        readonly Light castLight;
        float brightness;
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
            var glow = new GameObject("Cast light");
            glow.transform.SetParent(root.transform, false);
            castLight = glow.AddComponent<Light>();
            castLight.type = LightType.Point;
            castLight.range = 6f;
            castLight.shadows = LightShadows.None;
            castLight.enabled = false;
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

        public void Emit(string id, string element, AbilityEffect effect, bool big, Transform caster, Transform target, int beat, bool release, Transform socket = null)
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
            bool featured = id=="ra" || id=="poseidon" || id=="zeus" || id=="anubis" || id=="isis";
            cues.Add(new Cue {
                hero = featured ? id : null, major = big, salt = cues.Count*31,
                motif = motif, count = count,
                source = caster, socket = socket,
                start = socket ? socket.position : caster.position + Vector3.up*.42f,
                point = target.position - Vector3.up,
                follow = featured || shape == Shape.Bloom || shape == Shape.Ward || shape == Shape.Orbit ? target : null,
                release = release, shape = shape, age = -beat * .085f, life = featured ? (big ? 1.28f : .8f) : (big ? 1.02f : .57f),
                size = big ? 1.08f : .73f, phase = (seed % 29) * .217f + beat * 2.1f,
                color = Color.HSVToRGB(Mathf.Repeat(hue + (seed % 11 - 5) * .006f,1), .83f, 1),
                rays = 5 + seed % 5
            });
        }

        public void Tick(float dt)
        {
            if (!mesh || !camera || (cues.Count == 0 && vertices.Count == 0)) return;
            view = camera.forward; right = camera.right; up = camera.up;
            brightness = 0;
            vertices.Clear(); colors.Clear(); indices.Clear(); uv.Clear();
            for (int i = cues.Count - 1; i >= 0; --i)
            {
                Cue c = cues[i];
                if (c.age >= c.life) { cues.RemoveAt(i); continue; }
                if (c.socket) c.start = c.socket.position;
                else if (c.source) c.start = c.source.position + Vector3.up*.42f;
                if (c.age >= 0) Draw(c, c.age / c.life);
                c.age += dt;
                cues[i] = c;
            }
            castLight.enabled = brightness > .01f;
            castLight.intensity = brightness;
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

        static float Sat(float x) { return x < 0 ? 0 : x > 1 ? 1 : x; }
        static float Noise(int i) { return Mathf.Repeat(Mathf.Sin(i*47.127f)*712.43f,1); }
        void Paint(float hue,float alpha,float saturation=.94f)
        {
            tint=Color.HSVToRGB(hue,saturation,1);
            tint.a=Sat(alpha);
        }

        void Solar(Cue c,Vector3 foot,float t,float fade,int detail)
        {
            Vector3 y=Vector3.up;
            Vector3 sun=c.start+y*(c.major ? 1.24f+.23f*Mathf.Sin(t*5) : .63f);
            float r=(c.major ? 1.08f : .42f)*(.28f+.72f*Sat(t*8))*Sat((.69f-t)*5);
            if(c.release && r>0)
            {
                Paint(.056f,.35f*fade);
                Line(sun-up*r,sun+up*r,2.5f*r,2.5f*r);
                for(int i=-22;i<=22;i++)
                {
                    float d=i/22f;
                    float span=Mathf.Sqrt(1-d*d);
                    Vector3 p=sun+up*r*d;
                    Paint(.034f+.095f*span,.74f);
                    Line(p-right*r*span,p+right*r*span,.25f*r,.25f*r);
                }
                for(int j=0;j<detail*3;j++)
                {
                    float a=j*Tau/(detail*3)+t;
                    Vector3 v=Face(a);
                    Paint(.043f+.08f*Noise(j),.84f*fade);
                    Line(sun+v*r*.63f,sun+v*r*(1.15f+Noise(j)*.85f),.12f*r,0);
                }
                Paint(.12f,.8f);
                Arc(sun,right*r,up*r,0,Tau,.085f);
            }
            if(t<.55f)
            {
                float k=Sat((.55f-t)*4)*Sat((t-.12f)*9);
                Vector3 src=c.major?sun:foot+y*3.4f;
                Paint(.04f,.42f*k);
                Line(src,foot,.32f,.68f);
                Paint(.12f,.95f*k,.65f);
                Line(src,foot,.055f,.16f);
                Arc(foot,Vector3.right*(.4f+2*t),Vector3.forward*(.4f+2*t),0,Tau,.12f*k);
            }
            for(int i=0;i<detail*2;i++)
            {
                float u=Mathf.Repeat(t*2.8f+Noise(i),1);
                Vector3 basePoint=foot+Rad(i*2.4f)*(.26f+.45f*Noise(i+8));
                Vector3 mid=basePoint+y*(.38f+.6f*u)+right*.12f*Mathf.Sin(t*33+i);
                Vector3 tip=mid+y*(.32f+u*Noise(i+9))+right*.24f*Mathf.Cos(t*22+i);
                Paint(.022f,.77f*fade*(1-u));
                Line(basePoint,mid,.38f,.21f); Line(mid,tip,.21f,0);
                Paint(.112f,fade*(1-u));
                Line(basePoint,mid,.16f,0);
                Line(tip,tip+y*.13f,.043f*fade,0);
            }
        }

        void Tide(Cue c,Vector3 foot,float t,float fade,int detail)
        {
            Vector3 y=Vector3.up;
            float rise=Sat(.19f+t*4)*Sat((1-t)*2.1f);
            if(c.release && !c.socket)
            {
                Vector3 p=c.start;
                Paint(.49f,fade);
                Line(p-y*1.32f,p+y*1.04f,.075f,.09f);
                for(int i=-1;i<=1;i++)
                {
                    Vector3 b=p+right*.36f*i;
                    Line(p-y*.12f,b+y*.15f,.088f,.08f);
                    Line(b+y*.15f,b+y*(1.05f-.19f*Mathf.Abs(i)),.119f,0);
                }
            }
            int n=detail*3;
            for(int i=0;i<n;i++)
            {
                float a=(float)i/n*Tau;
                float angle=c.major ? a+t*4 : a*.55f+t*.65f;
                float height=rise*(1.57f+.47f*Mathf.Sin(a*2+t*9)+.22f*Mathf.Sin(a*5-t*11));
                Vector3 dir=Rad(angle);
                Vector3 basePoint=foot+dir*(.91f+.44f*(1-rise));
                Vector3 face=foot+Rad(angle+.32f)*1.14f+y*height*.73f;
                Vector3 lip=foot+Rad(angle+.53f)*.86f+y*height;
                Vector3 curl=lip-dir*.31f-y*.18f;
                Paint(.56f,.32f*fade);
                Vector3 nextBase=foot+Rad(angle+Tau/n)*(.91f+.44f*(1-rise));
                Line(basePoint,nextBase,.35f,.35f);
                Paint(.621f,.33f*fade);
                Line(basePoint,face,.47f,.36f);
                Paint(.527f,.43f*fade);
                Line(face,lip,.3f,.13f);
                Paint(.49f,.75f*fade,.53f);
                Line(lip,curl,.11f,.024f);
                float u=Mathf.Repeat(t*2.6f+Noise(i),1);
                Vector3 drop=lip+dir*u*.62f+y*(u*(1-u)*2.7f);
                Line(drop,drop+y*.09f,.046f*fade,.014f);
                if(i%3==0) Line(basePoint,face,.045f,0);
            }
        }

        void Thunder(Cue c,Vector3 foot,float t,float fade,int detail)
        {
            Vector3 y=Vector3.up;
            float pulse=(.32f+.68f*Sat(1-Mathf.Repeat(t*2,1)*1.6f))*fade;
            if(c.major)
            {
                for(int j=0;j<detail;j++)
                {
                    Vector3 cloud=foot+y*(4.9f+.28f*Mathf.Sin(j*3+t*8))+right*(Noise(j+c.salt)-.5f)*2.6f;
                    Paint(.68f,.13f*pulse);
                    Line(cloud-right*.62f,cloud+right*.62f,.42f,.59f);
                }
            }
            int seed=(int)Mathf.Floor(t*21)+c.salt;
            Vector3 last=foot;
            for(int i=1;i<=detail+4;i++)
            {
                float u=(float)i/(detail+4);
                Vector3 next=foot+y*u*(c.major?5.6f:2.9f)+right*(Noise(seed+i)-.5f)*.79f;
                if(!c.major) next=Vector3.Lerp(foot,c.start,u)+up*(Noise(seed+i)-.5f)*.58f;
                Paint(.674f,.42f*pulse);
                Line(last,next,.39f,.37f);
                Paint(.535f,pulse,.41f);
                Line(last,next,.116f,.086f);
                if(i%3==1)
                {
                    Vector3 fork=next+right*(Noise(seed-i)-.5f)*1.45f-y*.36f;
                    Line(next,fork,.058f,.035f);
                    Line(fork,fork+Rad(i)*.49f-y*.41f,.035f,0);
                }
                last=next;
            }
            for(int i=0;i<detail;i++)
            {
                Vector3 v=Rad(i*2.4f);
                Vector3 joint=foot+v*.52f+Rad(i+seed)*.17f;
                Paint(.59f,fade*(.45f+pulse));
                Line(foot,joint,.097f,.04f); Line(joint,foot+v*(1+t),.048f,0);
                Vector3 fleck=foot+v*t*1.6f+y*(t*(1-t)*Noise(i)*6);
                Line(fleck,fleck+y*.18f,.048f,0);
            }
        }

        void Judgement(Cue c,Vector3 foot,float t,float fade,int detail)
        {
            Vector3 y=Vector3.up;
            float open=Sat(.16f+t*5)*Sat((1-t)*3);
            if(!c.major)
            {
                for(int j=0;j<6;j++)
                {
                    Vector3 a=foot+Rad(j*Tau/6+t)*.8f;
                    Vector3 b=foot+Rad((j+1)*Tau/6+t)*.8f;
                    Paint(.475f,.48f*fade);
                    Line(a,a+y*open*1.56f,.58f,.4f);
                    Paint(.117f,fade);
                    Line(a+y*open*1.56f,b+y*open*1.56f,.052f,.052f);
                    Line(a+y*open*1.56f,foot+y*open*2.05f,.04f,.04f);
                }
                return;
            }
            Vector3 gate=c.start+y*.1f;
            if(c.release && c.major)
            {
                for(int sign=-1;sign<=1;sign+=2)
                {
                    Vector3 edge=gate+right*sign*open*1.25f;
                    Paint(.749f,.74f*fade);
                    Line(edge-y*1.9f,edge+y*1.42f,.43f,.32f);
                    Paint(.108f,fade);
                    Line(edge-y*1.9f,edge+y*1.42f,.088f,.081f);
                    Line(edge+y*1.42f,gate+y*2.02f,.11f,.065f);
                    Line(gate+right*.12f*sign,gate+right*.68f*sign+y*.21f,.13f,0);
                }
            }
            for(int sign=-1;sign<=1;sign+=2)
            {
                Vector3 anchor=c.major?gate+right*sign:foot+right*sign*.81f;
                Vector3 end=foot+y*(.44f+open*.67f)+Rad(t*7)*sign*.53f;
                Vector3 last=anchor;
                for(int i=1;i<=detail+4;i++)
                {
                    float u=(float)i/(detail+4);
                    Vector3 p=Vector3.Lerp(anchor,end,u)+y*Mathf.Sin(u*Mathf.PI)*(.62f-open)*sign;
                    Paint(i%2==0?.116f:.76f,fade);
                    Vector3 side=up*(i%2==0?.067f:.028f);
                    Line(last,p+side,.048f,.037f);Line(last,p-side,.043f,.03f);
                    last=p;
                }
            }
            for(int i=0;i<detail;i++)
            {
                float u=Mathf.Repeat(1.25f*t+Noise(i),1);
                Vector3 v=Rad(i*2.4f+t*5);
                Vector3 soul=foot+v*(1-u)+y*u*2.35f;
                Paint(c.major?.766f:.49f,fade*(1-u));
                Line(soul,soul-y*.58f-v*.2f,.18f,0);
            }
        }

        void Grace(Cue c,Vector3 foot,float t,float fade,int detail)
        {
            Vector3 y=Vector3.up;
            float lift=Sat(t*5+.12f)*Sat((1-t)*2.2f);
            if(!c.major)
            {
                Vector3 previous=c.start;
                for(int j=1;j<=24;j++)
                {
                    float u=j/24f;
                    Vector3 next=Vector3.Lerp(c.start,foot+y,u)+y*Mathf.Sin(u*Mathf.PI)*1.4f;
                    Paint(.43f,fade*(.3f+.68f*Sat(1-Mathf.Abs(t-u)*5)));
                    Line(previous,next,.105f,.105f);
                    previous=next;
                }
            }
            if(c.major && c.release)
            {
                for(int sign=-1;sign<=1;sign+=2)
                for(int j=0;j<detail*2;j++)
                {
                    float u=(float)j/(detail*2);
                    Vector3 basePoint=(c.source ? c.source.position : c.start)+y*.4f;
                    Vector3 bone=basePoint+right*sign*(.46f+lift*.92f)+y*(.92f*lift+u*.92f);
                    Vector3 tip=bone+right*sign*(.45f+u*1.42f)*lift+y*(u*2-1.38f+.4f*Mathf.Sin(t*9));
                    Paint(.117f,.57f*fade);
                    Line(basePoint,bone,.038f,.09f);
                    Paint(.46f,.58f*fade);
                    Vector3 elbow=Vector3.Lerp(bone,tip,.51f)+y*.17f;
                    Line(bone,elbow,.19f,.16f);
                    Line(elbow,tip,.16f,0);
                    Paint(.127f,fade);
                    Line(bone,elbow,.052f,.047f);
                    Line(elbow,tip,.047f,0);
                    float fall=Mathf.Repeat(t*1.42f+Noise(j),1);
                    Vector3 plume=tip-y*fall*1.91f+right*.23f*Mathf.Sin(fall*6+j);
                    Line(plume,plume+right*sign*.15f+y*.23f,.071f*(1-fall),0);
                }
            }
            for(int i=0;i<detail;i++)
            {
                float u=Mathf.Repeat(Noise(i)+t*1.38f,1);
                Vector3 v=Rad(i*2.4f+t*3);
                Vector3 p=foot+y*u*2.35f+v*(.78f-.38f*u);
                Paint(.43f,fade*(1-u));
                Line(p,p-y*.45f-v*.26f,.136f,0);
                Paint(.135f,fade);
                Line(p-right*.094f,p+right*.094f,.026f,.026f);
                Line(p-y*.17f,p+y*.17f,.045f,.03f);
            }
        }

        // Sweep a tapered 3D trail through the actual cast socket and each resolved target.
        void Launch(Cue c,Vector3 floor,float t,float fade,int detail)
        {
            if(t>.48f) return;
            Vector3 y=Vector3.up;
            Vector3 from=c.start;
            Vector3 end=floor+y*.82f;
            Vector3 side=Vector3.Cross(y,end-from).normalized;
            float hue=c.hero=="ra"?.093f:c.hero=="poseidon"?.55f:c.hero=="zeus"?.64f:c.hero=="anubis"?.78f:.435f;
            float power=Sat((.48f-t)*6);
            if(c.release)
            {
                Paint(hue,power*.86f);
                for(int j=0;j<detail;j++)
                {
                    Vector3 v=Rad(j*2.4f+t*13)+y*Mathf.Sin(j*5);
                    float u=Mathf.Repeat(Noise(j)+t*3,1);
                    Line(from+v*u*.69f,from+v*u*.26f,0,.065f*power);
                }
                Line(from-up*.19f,from+up*.19f,.35f*power,.35f*power);
            }
            float front=Sat(t*3.9f);
            Vector3 previous=from;
            for(int j=0;j<=detail;j++)
            {
                float u=Sat(front-.52f*(1-j/(float)detail));
                float bend=Mathf.Sin(u*Mathf.PI);
                Vector3 p=Vector3.Lerp(from,end,u);
                if(c.hero=="ra") p+=y*bend*2.15f;
                else if(c.hero=="poseidon") p+=side*(bend*.68f)+y*(bend*.32f);
                else if(c.hero=="zeus") p+=side*bend*(Noise(j+c.salt)-.5f)*.8f;
                else if(c.hero=="anubis") p+=y*bend*(-.67f)+side*bend*.51f;
                else p+=bend*(y*1.13f+side*Mathf.Sin(8*u)*.54f);
                if(j>0 && (p-previous).sqrMagnitude>.00001f)
                {
                    Paint(hue,power*.82f);
                    float w=(j/(float)detail)*.122f;
                    Line(previous,p,w*.68f,w);
                }
                previous=p;
            }
        }

        void Myth(Cue c,Vector3 floor,float t)
        {
            float fade=Sat((1-t)*2.35f);
            int detail=cues.Count>16?4:cues.Count>8?7:12;
            if(!c.major) detail=detail*2/3+1;
            float intensity=(c.major?2.35f:1.1f)*fade*(.37f+.63f*Sat(1-Mathf.Abs(t-.24f)*3));
            if(c.release && intensity>brightness)
            {
                brightness=intensity;
                castLight.transform.position=c.start+Vector3.up;
                float hue=c.hero=="ra"?.075f:c.hero=="poseidon"?.55f:c.hero=="zeus"?.65f:c.hero=="anubis"?.76f:.43f;
                castLight.color=Color.HSVToRGB(hue,.77f,1);
            }
            Launch(c,floor,t,fade,detail);
            switch(c.hero)
            {
                case "ra": Solar(c,floor,t,fade,detail); break;
                case "poseidon": Tide(c,floor,t,fade,detail); break;
                case "zeus": Thunder(c,floor,t,fade,detail); break;
                case "anubis": Judgement(c,floor,t,fade,detail); break;
                case "isis": Grace(c,floor,t,fade,detail); break;
            }
        }

        void Draw(Cue c, float t)
        {
            float s=c.size, q=1-(1-t)*(1-t), spin=c.phase+q*4;
            Vector3 Y=Vector3.up, floor=(c.follow ? c.follow.position-Vector3.up : c.point)+Y*.09f;
            if (c.hero != null) { Myth(c,floor,t); return; }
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

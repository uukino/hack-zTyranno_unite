using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ShowArena.Editor
{
    public static class ShowArenaAssetBuilder
    {
        const string Root = "Assets/ShowArena/Generated";
        static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();
        static Mesh sphere, box, cylinder;
        static Scene workScene;

        static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString("#" + h, out Color c);
            return c;
        }

        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int i = path.LastIndexOf('/');
            Folder(path.Substring(0, i));
            AssetDatabase.CreateFolder(path.Substring(0, i), path.Substring(i + 1));
        }

        static Material Material(string name, string color, bool glow = false)
        {
            if (Mats.TryGetValue(name, out var m)) return m;
            string path = Root + "/Materials/" + name + ".mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find(glow ? "ShowArena/Glow" : "ShowArena/Toon");
            if (shader == null) throw new Exception("Missing ShowArena shader");
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            else m.shader = shader;
            m.name = name;
            m.SetColor("_BaseColor", Hex(color));
            if (!glow) m.SetColor("_RimColor", Hex("9EBCFF"));
            EditorUtility.SetDirty(m);
            Mats.Add(name, m);
            return m;
        }

        static Mesh PrimitiveMesh(PrimitiveType type)
        {
            var go = GameObject.CreatePrimitive(type);
            if (workScene.IsValid()) SceneManager.MoveGameObjectToScene(go, workScene);
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(go);
            return mesh;
        }

        static GameObject Group(string name, Transform parent = null)
        {
            var go = new GameObject(name);
            if (workScene.IsValid()) SceneManager.MoveGameObjectToScene(go, workScene);
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        static GameObject Part(string name, Transform parent, Mesh mesh, Material mat,
            Vector3 pos, Vector3 scale, Quaternion? rotation = null)
        {
            var go = Group(name, parent);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = rotation ?? Quaternion.identity;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        static GameObject Ball(string name, Transform p, Material m, Vector3 pos, Vector3 scale)
            => Part(name, p, sphere, m, pos, scale);
        static GameObject Block(string name, Transform p, Material m, Vector3 pos, Vector3 scale, Quaternion? rot = null)
            => Part(name, p, box, m, pos, scale, rot);
        static void Limb(string name, Transform p, Material m, Vector3 a, Vector3 b, float width)
        {
            var d = b - a;
            Part(name, p, cylinder, m, (a + b) * 0.5f,
                new Vector3(width, d.magnitude * 0.5f, width), Quaternion.FromToRotation(Vector3.up, d.normalized));
        }

        static Mesh SaveMesh(string name, Mesh mesh)
        {
            string path = Root + "/Meshes/" + name + ".asset";
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old == null) { mesh.name = name; AssetDatabase.CreateAsset(mesh, path); return mesh; }
            EditorUtility.CopySerialized(mesh, old);
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(old);
            return old;
        }

        sealed class Geometry
        {
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<int> indices = new List<int>();
            public readonly List<Color> colors = new List<Color>();
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color? color = null)
            {
                int n = vertices.Count;
                vertices.AddRange(new[] { a, b, c, d });
                indices.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
                for (int k = 0; k < 4; k++) colors.Add(color ?? Color.white);
            }
            public void GradientQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd)
            {
                Quad(a, b, c, d);
                int n = colors.Count - 4;
                colors[n] = ca; colors[n+1] = cb; colors[n+2] = cc; colors[n+3] = cd;
            }
            public Mesh Mesh()
            {
                var m = new Mesh();
                if (vertices.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                m.SetVertices(vertices); m.SetTriangles(indices, 0); m.SetColors(colors);
                m.RecalculateNormals(); m.RecalculateBounds();
                return m;
            }
            public void Wedge(float inner, float outer, float y, float bottom, float a, float b, int steps)
            {
                for (int j = 0; j < steps; j++)
                {
                    float s = Mathf.Lerp(a, b, j / (float)steps), e = Mathf.Lerp(a, b, (j+1) / (float)steps);
                    Vector3 i0 = Polar(inner,y,s), i1 = Polar(inner,y,e), o0 = Polar(outer,y,s), o1 = Polar(outer,y,e);
                    Quad(o0, o1, i1, i0);
                    Quad(o1, o0, Polar(outer,bottom,s), Polar(outer,bottom,e));
                    Quad(i0, i1, Polar(inner,bottom,e), Polar(inner,bottom,s));
                    if (j == 0) Quad(i0,o0,Polar(outer,bottom,s),Polar(inner,bottom,s));
                    if (j == steps-1) Quad(o1,i1,Polar(inner,bottom,e),Polar(outer,bottom,e));
                }
            }
            public void Oval(Vector3 center, Vector3 radius, int sides, int rows)
            {
                Vector3 Point(float u, float v) => center + new Vector3(
                    Mathf.Cos(v)*Mathf.Cos(u)*radius.x, Mathf.Sin(v)*radius.y, Mathf.Cos(v)*Mathf.Sin(u)*radius.z);
                for (int r = 0; r < rows; r++)
                for (int s = 0; s < sides; s++)
                {
                    float v0 = -Mathf.PI/2 + Mathf.PI*r/rows, v1 = -Mathf.PI/2 + Mathf.PI*(r+1)/rows;
                    float u0 = 2*Mathf.PI*s/sides, u1 = 2*Mathf.PI*(s+1)/sides;
                    Quad(Point(u0,v0),Point(u0,v1),Point(u1,v1),Point(u1,v0));
                }
            }
        }

        static Vector3 Polar(float r, float y, float a) => new Vector3(r*Mathf.Sin(a), y, r*Mathf.Cos(a));

        static void SavePrefab(GameObject go, string name)
        {
            PrefabUtility.SaveAsPrefabAsset(go, Root + "/Prefabs/" + name + ".prefab");
            Object.DestroyImmediate(go);
        }

        static GameObject Character(bool enemy)
        {
            var dark = Material("Midnight", "25253C");
            var cloth = Material(enemy ? "EnemySuit" : "HeroJacket", enemy ? "393549" : "DA384E");
            var trim = Material(enemy ? "EnemyRed" : "Ivory", enemy ? "F24846" : "FFF0D8");
            var skin = Material("Skin", "F4AF80");
            var hair = Material("Hair", "493044");
            var metal = Material("Steel", "65738B");
            var visor = Material("Visor", "293B60");
            var light = Material("CyanGlow", "65DDFF", true);
            var root = Group(enemy ? "Arena Guard" : "Arena Runner");
            var p = root.transform;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.20f;
                var hip = new Vector3(x,0.90f,0);
                var knee = new Vector3(x*1.14f,0.53f,side*0.045f);
                var ankle = new Vector3(x*1.2f,0.17f,0);
                Limb("Trouser",p,dark,hip,knee,0.28f);
                Ball("Knee",p,metal,knee,new Vector3(0.24f,0.20f,0.24f));
                Limb("Boot shaft",p,cloth,knee,ankle,0.23f);
                Block("Shoe",p,dark,new Vector3(ankle.x,0.10f,0.075f),new Vector3(0.26f,0.19f,0.43f));
                Block("Sole",p,trim,new Vector3(ankle.x,0.035f,0.075f),new Vector3(0.27f,0.07f,0.44f));
            }
            Ball("Hips",p,dark,new Vector3(0,0.94f,0),new Vector3(0.68f,0.36f,0.40f));
            Ball("Torso",p,cloth,new Vector3(0,1.25f,0),new Vector3(0.77f,0.66f,0.44f));
            Block("Belt",p,metal,new Vector3(0,1.00f,0),new Vector3(0.67f,0.10f,0.42f));
            Block("Buckle",p,trim,new Vector3(0,1.00f,0.23f),new Vector3(0.16f,0.12f,0.06f));
            Block("Chest stripe",p,trim,new Vector3(0,1.36f,0.205f),new Vector3(0.43f,0.075f,0.055f),Quaternion.Euler(0,0,-18));
            for (int side = -1; side <= 1; side += 2)
            {
                var shoulder = new Vector3(side*0.39f,1.42f,0);
                var elbow = new Vector3(side*0.54f,1.16f,-0.015f);
                var hand = new Vector3(side*0.57f,0.96f,0.12f);
                Ball("Shoulder",p,trim,shoulder,new Vector3(0.27f,0.24f,0.30f));
                Limb("Sleeve",p,cloth,shoulder,elbow,0.22f);
                Limb("Cuff",p,metal,elbow,hand,0.18f);
                Ball("Glove",p,dark,hand,new Vector3(0.19f,0.22f,0.19f));
            }
            Ball("Neck wrap",p,cloth,new Vector3(0,1.55f,0),new Vector3(0.49f,0.22f,0.41f));
            if (enemy)
            {
                Ball("Helmet",p,cloth,new Vector3(0,1.83f,0),new Vector3(0.66f,0.64f,0.65f));
                Ball("Visor",p,visor,new Vector3(0,1.84f,0.235f),new Vector3(0.56f,0.25f,0.25f));
                Block("Visor glint",p,light,new Vector3(0,1.87f,0.36f),new Vector3(0.30f,0.028f,0.02f));
                for (int s=-1;s<=1;s+=2)
                    Ball("Helmet rim",p,trim,new Vector3(s*0.30f,1.83f,0),new Vector3(0.12f,0.21f,0.21f));
            }
            else
            {
                Ball("Face",p,skin,new Vector3(0,1.82f,0),new Vector3(0.58f,0.61f,0.54f));
                Ball("Hair cap",p,hair,new Vector3(0,2.02f,-0.06f),new Vector3(0.65f,0.39f,0.61f));
                for (int i=0;i<5;i++)
                {
                    float x = (i-2)*0.12f;
                    Part("Hair tuft",p,sphere,hair,new Vector3(x,2.10f+0.04f*Mathf.Cos(i*1.7f),-0.10f),
                        new Vector3(0.17f,0.35f,0.23f),Quaternion.Euler(-25,0,-22));
                }
                for (int s=-1;s<=1;s+=2)
                {
                    Ball("Eye",p,dark,new Vector3(s*0.12f,1.84f,0.245f),new Vector3(0.08f,0.13f,0.045f));
                    Ball("Ear",p,skin,new Vector3(s*0.29f,1.80f,0),new Vector3(0.13f,0.18f,0.13f));
                }
                var scarf = new Geometry();
                scarf.Quad(new Vector3(-.12f,1.58f,-.12f),new Vector3(.12f,1.58f,-.12f),
                    new Vector3(.21f,1.42f,-.72f),new Vector3(-.06f,1.45f,-.72f));
                scarf.Quad(new Vector3(-.06f,1.45f,-.72f),new Vector3(.21f,1.42f,-.72f),
                    new Vector3(.14f,1.54f,-1.16f),new Vector3(-.11f,1.57f,-1.04f));
                scarf.Quad(new Vector3(-.11f,1.57f,-1.04f),new Vector3(.14f,1.54f,-1.16f),
                    new Vector3(.21f,1.42f,-.72f),new Vector3(-.06f,1.45f,-.72f));
                scarf.Quad(new Vector3(-.06f,1.45f,-.72f),new Vector3(.21f,1.42f,-.72f),
                    new Vector3(.12f,1.58f,-.12f),new Vector3(-.12f,1.58f,-.12f));
                Part("Scarf tail",p,SaveMesh("ScarfTail",scarf.Mesh()),cloth,Vector3.zero,Vector3.one);
            }
            return root;
        }

        static Mesh Arc(string name, float radius, float width, float angle, bool full = false)
        {
            var g = new Geometry();
            int n = 72;
            Vector3 P(float r, float a) => new Vector3(Mathf.Sin(a)*r, 0, Mathf.Cos(a)*r);
            for (int i=0;i<n;i++)
            {
                float t0=i/(float)n, t1=(i+1)/(float)n;
                float a0=(t0-.5f)*angle*Mathf.Deg2Rad, a1=(t1-.5f)*angle*Mathf.Deg2Rad;
                float w0=width*(full ? 1 : Mathf.Pow(Mathf.Sin(Mathf.PI*t0),.65f));
                float w1=width*(full ? 1 : Mathf.Pow(Mathf.Sin(Mathf.PI*t1),.65f));
                var clear = new Color(1,1,1,0);
                var bright = new Color(1,1,1,.95f);
                g.GradientQuad(P(radius-w0,a0),P(radius,a0),P(radius,a1),P(radius-w1,a1),clear,bright,bright,clear);
                g.GradientQuad(P(radius,a0),P(radius+w0*.22f,a0),P(radius+w1*.22f,a1),P(radius,a1),bright,clear,clear,bright);
            }
            return SaveMesh(name,g.Mesh());
        }

        static Mesh Diamond()
        {
            var g = new Geometry();
            Vector3 top = Vector3.up, bottom = Vector3.down;
            Vector3[] mid = { Vector3.right, Vector3.forward, Vector3.left, Vector3.back };
            for (int i=0;i<4;i++)
            {
                var a=mid[i]; var b=mid[(i+1)%4];
                g.Quad(top,a,b,b); g.Quad(bottom,b,a,a);
            }
            return SaveMesh("SparkDiamond",g.Mesh());
        }

        static void Burst(Transform parent, string name, Material mat, Mesh mesh, int count, float speed, float size, float life)
        {
            var go = Group(name,parent);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;
            main.duration=life; main.loop=false; main.playOnAwake=true;
            main.startLifetime=new ParticleSystem.MinMaxCurve(life*.55f,life);
            main.startSpeed=new ParticleSystem.MinMaxCurve(speed*.45f,speed);
            main.startSize=new ParticleSystem.MinMaxCurve(size*.5f,size);
            main.startRotation=new ParticleSystem.MinMaxCurve(0,Mathf.PI*2);
            main.gravityModifier=.12f; main.simulationSpace=ParticleSystemSimulationSpace.Local;
            main.maxParticles=count+8;
            var emission=ps.emission;
            emission.rateOverTime=0;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0,(short)count) });
            var shape=ps.shape;
            shape.shapeType=ParticleSystemShapeType.Sphere;
            shape.radius=.035f;
            var sizeLife=ps.sizeOverLifetime;
            sizeLife.enabled=true;
            sizeLife.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,1,1,0));
            var renderer=go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode=ParticleSystemRenderMode.Mesh;
            renderer.mesh=mesh; renderer.sharedMaterial=mat;
        }

        static void Effects()
        {
            var cyan=Material("CyanGlow","65DDFF",true);
            var white=Material("WhiteGlow","D5F8FF",true);
            var gold=Material("GoldGlow","FFAD35",true);
            var arc=Arc("LightSweep",1.65f,.34f,225);
            var fine=Arc("LightSweepFine",1.92f,.07f,195);
            var ring=Arc("PulseRing",1,.10f,360,true);
            var spark=Diamond();
            var sweep=Group("Light Sweep");
            var shape=Group("Moving light",sweep.transform);
            Part("Broad ribbon",shape.transform,arc,cyan,Vector3.zero,Vector3.one);
            Part("Fine ribbon",shape.transform,fine,white,new Vector3(0,.035f,0),Vector3.one,Quaternion.Euler(0,12,0));
            var motion=sweep.AddComponent<VisualEffectMotion>();
            motion.movingShape=shape.transform; motion.duration=.38f;
            motion.startScale=.75f; motion.endScale=1.25f; motion.rotationDegrees=65;
            SavePrefab(sweep,"VFX_LightSweep");

            var hit=Group("Spark Burst");
            Burst(hit.transform,"Golden sparks",gold,spark,36,4,.09f,.45f);
            Burst(hit.transform,"White sparks",white,spark,18,3,.06f,.35f);
            hit.AddComponent<VisualEffectMotion>().duration=.6f;
            SavePrefab(hit,"VFX_SparkBurst");

            var pulse=Group("Ground Pulse");
            var pulseShape=Group("Moving ring",pulse.transform);
            Part("Ring",pulseShape.transform,ring,cyan,Vector3.zero,Vector3.one);
            var pm=pulse.AddComponent<VisualEffectMotion>();
            pm.movingShape=pulseShape.transform; pm.duration=.65f; pm.startScale=.25f; pm.endScale=3f;
            SavePrefab(pulse,"VFX_GroundPulse");

            var dust=Group("Dust Cloud");
            var dustMat=Material("Dust","C99D83");
            Burst(dust.transform,"Dust puffs",dustMat,sphere,24,1.8f,.22f,.75f);
            dust.AddComponent<VisualEffectMotion>().duration=.85f;
            SavePrefab(dust,"VFX_DustCloud");
        }

        static void Arena()
        {
            var root=Group("Show Arena");
            var p=root.transform;
            var floor=new[] { Material("TileSlate","65576D"), Material("TileWarm","746578"), Material("TileLight","827485") };
            var wall=Material("ArenaWall","393249");
            var trim=Material("ArenaTrim","A47B81");
            var purple=Material("StagePurple","634E80");
            var red=Material("BannerRed","B84057");
            var gold=Material("StageGold","F0B45F");
            var glow=Material("StageGlow","AA86FF",true);
            var groups=new Dictionary<Material,Geometry>();
            Geometry G(Material m)
            {
                if (!groups.TryGetValue(m,out var g)) groups[m]=g=new Geometry();
                return g;
            }
            var random=new System.Random(317);
            const int sectors=48;
            float step=2*Mathf.PI/sectors;
            G(wall).Wedge(.01f,24.2f,-.055f,-.5f,0,2*Mathf.PI,96);
            for (int row=0;row<8;row++)
            for (int s=0;s<sectors;s++)
            {
                float inner=.12f+row*3, outer=.12f+(row+1)*3;
                float a=(s+(row%2)*.5f)*step;
                float gap=.012f/Mathf.Max(inner,1);
                G(floor[random.Next(3)]).Wedge(inner+.018f,outer-.018f,0,-.04f,a+gap,a+step-gap,2);
            }
            G(wall).Wedge(24.15f,25.0f,1.4f,-.5f,0,2*Mathf.PI,96);
            G(trim).Wedge(24.0f,25.12f,1.5f,1.32f,0,2*Mathf.PI,96);
            for (int tier=0;tier<4;tier++)
            {
                float r=25+1.2f*tier, y=1.4f+tier*.75f;
                G(purple).Wedge(r,r+1.2f,y,y-.8f,0,2*Mathf.PI,96);
                G(trim).Wedge(r,r+.09f,y+.04f,y-.07f,0,2*Mathf.PI,96);
                for (int s=0;s<160;s++)
                {
                    float a=2*Mathf.PI*(s+(float)random.NextDouble()*.4f)/160f;
                    var pos=Polar(r+.62f,y+.27f+(float)random.NextDouble()*.09f,a);
                    Material shirt= random.Next(3)==0 ? red : (random.Next(2)==0 ? purple : trim);
                    G(shirt).Oval(pos,new Vector3(.18f,.26f,.16f),5,3);
                    G(gold).Oval(pos+Vector3.up*.27f,new Vector3(.12f,.13f,.12f),5,3);
                }
            }
            G(wall).Wedge(29.9f,30.4f,5.3f,3.7f,0,2*Mathf.PI,96);
            G(trim).Wedge(29.8f,30.5f,5.38f,5.20f,0,2*Mathf.PI,96);
            foreach (var pair in groups)
            {
                string label="Arena_"+pair.Key.name;
                Part(label,p,SaveMesh(label,pair.Value.Mesh()),pair.Key,Vector3.zero,Vector3.one);
            }
            for (int i=0;i<16;i++)
            {
                float a=2*Mathf.PI*i/16;
                var frame=Group("Perimeter decoration",p).transform;
                frame.localPosition=Polar(24.0f,0,a);
                frame.localRotation=Quaternion.Euler(0,a*Mathf.Rad2Deg+180,0);
                Block("Banner",frame,red,new Vector3(0,.75f,.03f),new Vector3(.85f,1.05f,.06f));
                Block("Banner emblem",frame,gold,new Vector3(0,.85f,.075f),new Vector3(.30f,.30f,.035f),Quaternion.Euler(0,0,45));
                Block("Lamp stand",frame,wall,new Vector3(0,1.7f,0),new Vector3(.16f,.55f,.16f));
                Block("Lamp",frame,wall,new Vector3(0,2.03f,.04f),new Vector3(.75f,.33f,.35f));
                Block("Lamp lens",frame,glow,new Vector3(0,2.03f,.23f),new Vector3(.61f,.22f,.04f));
            }
            var screen=Group("Show screen",p).transform;
            screen.localPosition=new Vector3(0,5.8f,-29.2f);
            Block("Frame",screen,wall,Vector3.zero,new Vector3(10,4.1f,.5f));
            Block("Display",screen,purple,new Vector3(0,0,.28f),new Vector3(9.5f,3.6f,.08f));
            Block("Display line",screen,glow,new Vector3(0,-1.35f,.34f),new Vector3(8.6f,.08f,.04f));
            Block("Crown base",screen,gold,new Vector3(0,-.25f,.38f),new Vector3(1.8f,.28f,.05f));
            for (int j=-1;j<=1;j++)
                Block("Crown point",screen,gold,new Vector3(j*.61f,.32f,.38f),new Vector3(.50f,.85f,.05f),Quaternion.Euler(0,0,-j*22));
            SavePrefab(root,"Model_ShowArena");
        }

        [MenuItem("Show Arena/Build visual assets")]
        public static void Build()
        {
            Folder(Root); Folder(Root+"/Materials"); Folder(Root+"/Meshes"); Folder(Root+"/Prefabs");
            Mats.Clear();
            workScene=EditorSceneManager.NewPreviewScene();
            try
            {
                sphere=PrimitiveMesh(PrimitiveType.Sphere);
                box=PrimitiveMesh(PrimitiveType.Cube);
                cylinder=PrimitiveMesh(PrimitiveType.Cylinder);
                SavePrefab(Character(false),"Model_ArenaRunner");
                SavePrefab(Character(true),"Model_ArenaGuard");
                Effects();
                Arena();
                AssetDatabase.SaveAssets();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(workScene);
                workScene=default;
            }
            ShowArenaRunAnimationBuilder.Build();
        }
    }
}

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace CyberRazor.Editor
{
    public static class CyberRazorBuilder
    {
        const string Output = "Assets/CyberRazor/Generated";
        static Scene scene;
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static Material dark, joint, armor, edge, shade, pink, white, cloth, clothLight, hair;
        static Mesh sphere, cylinder;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int i = path.LastIndexOf('/');
            Folder(path.Substring(0, i));
            AssetDatabase.CreateFolder(path.Substring(0, i), path.Substring(i + 1));
        }
        static Material Material(string name, string hex, bool glow = false)
        {
            string path = Output + "/Materials/" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var shader = (glow ? Shader.Find("CyberRazor/Glow") : Shader.Find("ShowArena/Toon"))
                ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (shader == null) throw new System.InvalidOperationException("No compatible shader found.");
            var mat = new Material(shader) { name = name };
            ColorUtility.TryParseHtmlString("#" + hex, out Color c);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", glow ? c * 1.6f : c);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
            if (mat.HasProperty("_RimColor")) mat.SetColor("_RimColor", new Color(.65f,.32f,.9f));
            if (glow && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", c * 1.6f);
            }
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }
        static GameObject Group(string name, Transform parent = null, Vector3 pos = default)
        {
            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, scene);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            return go;
        }
        static GameObject Part(string name, Transform parent, Mesh mesh, Material mat, Vector3 pos, Vector3 scale, Quaternion rotation = default)
        {
            var go = Group(name, parent, pos);
            go.transform.localScale = scale;
            go.transform.localRotation = rotation == default ? Quaternion.identity : rotation;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }
        static void Ball(string name, Transform p, Material m, Vector3 pos, Vector3 size)
            => Part(name, p, sphere, m, pos, size);
        static void Disc(string name, Transform p, Material m, Vector3 pos, float diameter, float depth)
            => Part(name, p, cylinder, m, pos, V(diameter, depth / 2, diameter), Quaternion.Euler(90,0,0));
        static Mesh SaveMesh(string name, List<Vector3> vertices, List<int> triangles)
        {
            if (meshes.TryGetValue(name, out var cached)) return cached;
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            string path = Output + "/Meshes/" + name + ".asset";
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old == null) AssetDatabase.CreateAsset(mesh, path);
            else { EditorUtility.CopySerialized(mesh, old); Object.DestroyImmediate(mesh); mesh = old; EditorUtility.SetDirty(old); }
            meshes[name] = mesh;
            return mesh;
        }
        // Convex, faceted armor with a raised center and a narrow bevel.
        static Mesh Plate(string name, params Vector2[] outline)
        {
            var points = new List<Vector2>(outline);
            float area = 0;
            for (int i = 0; i < points.Count; i++)
            { var a = points[i]; var b = points[(i+1)%points.Count]; area += a.x*b.y-b.x*a.y; }
            if (area < 0) points.Reverse();
            Vector2 center = Vector2.zero;
            foreach (var p in points) center += p;
            center /= points.Count;
            var v = new List<Vector3>(); var t = new List<int>();
            void Face(params Vector3[] f)
            {
                int start = v.Count; v.AddRange(f);
                for (int j = 1; j < f.Length-1; j++) { t.Add(start); t.Add(start+j); t.Add(start+j+1); }
            }
            Vector3 Point(int i, float s, float z)
            { var p = center + (points[i]-center)*s; return V(p.x,p.y,z); }
            for (int i = 0; i < points.Count; i++)
            {
                int j = (i+1)%points.Count;
                Face(V(center.x,center.y,.64f), Point(i,.78f,.40f), Point(j,.78f,.40f));
                Face(Point(i,.78f,.40f),Point(i,1,.18f),Point(j,1,.18f),Point(j,.78f,.40f));
                Face(Point(i,1,.18f),Point(i,1,-.4f),Point(j,1,-.4f),Point(j,1,.18f));
                Face(V(center.x,center.y,-.4f),Point(j,1,-.4f),Point(i,1,-.4f));
            }
            return SaveMesh(name,v,t);
        }
        static Mesh Strand(string name, Vector3[] centers, float[] widths, float[] depths)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i < centers.Length; i++)
            {
                var c = centers[i]; float w = widths[i], d = depths[i];
                v.Add(c + V(-w,0,0)); v.Add(c + V(0,0,d));
                v.Add(c + V(w,0,0)); v.Add(c + V(0,0,-d));
                if (i == 0) continue;
                for (int j = 0; j < 4; j++)
                {
                    int a=(i-1)*4+j, b=(i-1)*4+(j+1)%4, c1=i*4+j, e=i*4+(j+1)%4;
                    t.AddRange(new[]{a,b,c1,b,e,c1});
                }
            }
            return SaveMesh(name,v,t);
        }
        static Mesh Ribbon(string name, Vector3[] centers, float[] widths)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i=0;i<centers.Length;i++)
            {
                var c=centers[i]; float w=widths[i];
                v.Add(c+V(0,-w,0)); v.Add(c+V(0,0,.035f)); v.Add(c+V(0,w,0));
                if (i==0) continue;
                for (int j=0;j<2;j++)
                {
                    int a=(i-1)*3+j,b=a+1,c1=i*3+j,d=c1+1;
                    t.AddRange(new[]{a,b,c1,b,d,c1,c1,b,a,c1,d,b});
                }
            }
            return SaveMesh(name,v,t);
        }
        static Vector2 Q(float x,float y) => new Vector2(x,y);
        static void Armor(string name, Transform p, Mesh mesh, Material m, Vector3 pos, Vector3 size, float angle=0)
            => Part(name,p,mesh,m,pos,size,Quaternion.Euler(0,0,angle));
        static Transform Pivot(string name, Transform p, Vector3 pos)
            => Group(name,p,pos).transform;
        static Transform Bone(string name, Transform parent, Vector3 start, Vector3 end)
        {
            var p=Pivot(name,parent,start);
            p.localRotation=Quaternion.FromToRotation(Vector3.down,(end-start).normalized);
            return p;
        }

        [MenuItem("Show Arena/Build Cyber Razor model")]
        public static void Build()
        {
            Folder(Output); Folder(Output+"/Materials"); Folder(Output+"/Meshes"); Folder(Output+"/Prefabs");
            scene=EditorSceneManager.NewPreviewScene(); meshes.Clear();
            try
            {
                var temp=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                SceneManager.MoveGameObjectToScene(temp,scene); sphere=temp.GetComponent<MeshFilter>().sharedMesh; Object.DestroyImmediate(temp);
                temp=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                SceneManager.MoveGameObjectToScene(temp,scene); cylinder=temp.GetComponent<MeshFilter>().sharedMesh; Object.DestroyImmediate(temp);
                dark=Material("Obsidian","211C35"); joint=Material("JointViolet","403654");
                armor=Material("PearlLavender","AFA5D4"); edge=Material("PearlLight","D9D1EF");
                shade=Material("ArmorViolet","71649A"); pink=Material("MagentaGlow","FF248F",true);
                white=Material("EyeLight","FFB6E5",true); cloth=Material("ScarfCrimson","A81750");
                clothLight=Material("ScarfFold","E02C70"); hair=Material("HairLilac","BFB1EF");
                var chest=Plate("Chest",Q(-.55f,.25f),Q(-.32f,.49f),Q(.32f,.49f),Q(.55f,.25f),Q(.41f,-.31f),Q(0,-.5f),Q(-.41f,-.31f));
                var shell=Plate("Shell",Q(-.48f,.25f),Q(-.22f,.5f),Q(.26f,.46f),Q(.49f,.18f),Q(.31f,-.36f),Q(-.10f,-.5f),Q(-.42f,-.22f));
                var limb=Plate("Limb",Q(-.36f,.44f),Q(.19f,.5f),Q(.4f,.23f),Q(.23f,-.42f),Q(-.17f,-.5f),Q(-.36f,-.2f));
                var mask=Plate("Mask",Q(-.46f,.26f),Q(-.22f,.5f),Q(.22f,.5f),Q(.46f,.26f),Q(.29f,-.25f),Q(0,-.5f),Q(-.29f,-.25f));
                var eye=Plate("Eye",Q(-.5f,.06f),Q(.5f,.38f),Q(.27f,-.22f),Q(-.28f,-.35f));
                var fin=Plate("Fin",Q(-.38f,-.45f),Q(.25f,-.37f),Q(.35f,.05f),Q(-.1f,.55f),Q(-.36f,.05f));
                var root=Group("Cyber Razor"); var r=root.transform;
                var hips=Pivot("Pelvis",r,V(0,1.55f,0));
                Ball("Pelvis joint",hips,dark,V(0,0,0),V(.69f,.42f,.43f));
                Armor("Belt plate",hips,shell,shade,V(0,.08f,.17f),V(.70f,.26f,.22f));
                Armor("Buckle",hips,mask,pink,V(0,.08f,.29f),V(.16f,.20f,.07f));
                var torso=Pivot("Torso",hips,V(0,.16f,0));
                Ball("Abdomen",torso,dark,V(0,.23f,0),V(.54f,.65f,.36f));
                for(int i=0;i<3;i++)
                    Armor("Abdominal segment",torso,limb,joint,V(0,.10f+i*.15f,.15f),V(.49f+i*.035f,.19f,.15f),90);
                Ball("Thorax",torso,dark,V(0,.63f,0),V(.91f,.64f,.47f));
                Armor("Chest armor",torso,chest,armor,V(0,.67f,.12f),V(.92f,.60f,.38f));
                Armor("Back armor",torso,chest,shade,V(0,.65f,-.20f),V(.84f,.60f,.24f));
                for(int s=-1;s<=1;s+=2)
                {
                    Armor("Chest inset",torso,shell,shade,V(s*.23f,.65f,.30f),V(.34f,.30f,.14f),-s*20);
                    Armor("Chest light",torso,limb,pink,V(s*.27f,.58f,.38f),V(.055f,.20f,.045f),-s*32);
                }
                Disc("Core rim",torso,joint,V(0,.75f,.34f),.24f,.08f);
                Disc("Core",torso,pink,V(0,.75f,.39f),.15f,.04f);
                var head=Pivot("Head",torso,V(0,.98f,0));
                Ball("Neck",head,joint,V(0,.02f,0),V(.26f,.25f,.26f));
                Ball("Helmet base",head,dark,V(0,.30f,0),V(.49f,.53f,.46f));
                Armor("Face mask",head,mask,joint,V(0,.24f,.17f),V(.44f,.43f,.22f));
                for(int s=-1;s<=1;s+=2)
                {
                    var rot=Quaternion.Euler(0,0,s*12);
                    var e=Part("Glowing eye",head,eye,pink,V(s*.115f,.31f,.294f),V(.23f,.11f,.045f),rot);
                    if(s<0) e.transform.localScale=V(-.23f,.11f,.045f);
                    Part("Eye highlight",head,eye,white,V(s*.105f,.32f,.314f),V(s*.12f,.045f,.025f),rot);
                    Disc("Temple joint",head,shade,V(s*.23f,.27f,0),.11f,.06f);
                    Armor("Temple fin",head,fin,armor,V(s*.24f,.35f,-.04f),V(.16f,.29f,.16f),-s*26);
                }
                var strand=Strand("SweptHair",new[]{V(0,0,0),V(0,.13f,-.035f),V(0,.29f,-.15f),V(0,.43f,-.31f)},
                    new[]{.12f,.13f,.085f,.001f},new[]{.08f,.105f,.07f,.001f});
                Ball("Hair crown",head,hair,V(0,.48f,-.055f),V(.52f,.27f,.49f));
                for(int i=-2;i<=2;i++)
                {
                    float x=i*.085f;
                    Part("Crown lock",head,strand,i%2==0?hair:edge,V(x,.43f,.08f-Mathf.Abs(i)*.035f),
                        V(.85f,1-Mathf.Abs(i)*.13f,1),Quaternion.Euler(0,0,-i*9));
                    Part("Rear lock",head,strand,hair,V(x,.36f,-.17f),V(.8f,.78f,.9f),Quaternion.Euler(-32,0,-i*10));
                }
                Ball("Scarf wrap",torso,cloth,V(0,.96f,0),V(.67f,.28f,.50f));
                Ball("Scarf upper fold",torso,clothLight,V(0,1.03f,0),V(.59f,.13f,.46f));
                var ribbon=Ribbon("ScarfTail",new[]{V(0,0,0),V(-.22f,.03f,-.28f),V(-.57f,-.04f,-.57f),V(-.90f,-.02f,-.83f),V(-1.23f,-.20f,-1.02f),V(-1.43f,-.32f,-1.18f)},
                    new[]{.11f,.14f,.15f,.13f,.085f,.002f});
                Part("Scarf long tail",torso,ribbon,clothLight,V(-.12f,.98f,-.18f),Vector3.one);
                Part("Scarf short tail",torso,ribbon,cloth,V(.11f,.96f,-.18f),V(.72f,.78f,.80f),Quaternion.Euler(0,-15,14));
                for(int s=-1;s<=1;s+=2)
                {
                    var hip=Bone("Hip " + s,hips,V(s*.21f,-.04f,0),V(s*.31f,-.78f,s*.09f));
                    Ball("Hip joint",hip,joint,Vector3.zero,V(.27f,.27f,.27f));
                    Ball("Thigh suit",hip,dark,V(0,-.36f,0),V(.30f,.74f,.31f));
                    Armor("Thigh armor",hip,shell,armor,V(0,-.34f,.10f),V(.32f,.63f,.24f),s*4);
                    Armor("Thigh inset",hip,limb,shade,V(0,-.36f,.23f),V(.12f,.38f,.07f));
                    var knee=Bone("Knee " + s,hip,V(0,-.74f,0),V(s*.03f,-1.40f,.02f));
                    Ball("Knee joint",knee,joint,Vector3.zero,V(.25f,.25f,.25f));
                    Armor("Knee cap",knee,mask,shade,V(0,-.02f,.11f),V(.26f,.29f,.16f));
                    Ball("Shin suit",knee,dark,V(0,-.34f,0),V(.23f,.63f,.24f));
                    Armor("Greave",knee,limb,armor,V(0,-.34f,.10f),V(.26f,.57f,.22f));
                    Armor("Greave light",knee,limb,pink,V(0,-.34f,.22f),V(.045f,.34f,.045f));
                    var foot=Pivot("Ankle " + s,knee,V(0,-.66f,0));
                    Ball("Boot sole",foot,dark,V(0,-.075f,.08f),V(.25f,.14f,.47f));
                    Armor("Boot top",foot,shell,shade,V(0,-.015f,.13f),V(.24f,.25f,.17f));
                    Ball("Toe light",foot,pink,V(0,-.055f,.27f),V(.13f,.055f,.08f));
                    var arm=Bone("Shoulder " + s,torso,V(s*.43f,.77f,0),V(s*.70f,.38f,.01f));
                    Ball("Shoulder joint",arm,joint,Vector3.zero,V(.28f,.28f,.28f));
                    Armor("Pauldron",arm,shell,armor,V(0,-.045f,.035f),V(.36f,.33f,.32f));
                    Armor("Pauldron trim",arm,fin,edge,V(s*.10f,.02f,-.01f),V(.14f,.28f,.16f),-s*28);
                    Ball("Upper arm",arm,dark,V(0,-.26f,0),V(.20f,.42f,.21f));
                    Armor("Upper arm plate",arm,limb,shade,V(0,-.25f,.07f),V(.19f,.28f,.14f));
                    var elbow=Bone("Elbow " + s,arm,V(0,-.48f,0),V(s*.04f,-.88f,.08f));
                    Ball("Elbow joint",elbow,joint,Vector3.zero,V(.19f,.19f,.19f));
                    Ball("Forearm suit",elbow,dark,V(0,-.22f,0),V(.18f,.40f,.19f));
                    Armor("Gauntlet",elbow,limb,armor,V(0,-.22f,.07f),V(.22f,.37f,.17f));
                    Armor("Gauntlet light",elbow,limb,pink,V(0,-.21f,.16f),V(.055f,.23f,.04f));
                    var hand=Pivot("Wrist " + s,elbow,V(0,-.43f,0));
                    Ball("Palm",hand,joint,V(0,-.07f,0),V(.16f,.19f,.13f));
                    for(int j=0;j<4;j++)
                        Ball("Finger",hand,dark,V((j-1.5f)*.035f,-.17f,.02f),V(.034f,.13f,.052f));
                    Ball("Thumb",hand,joint,V(-s*.09f,-.09f,.02f),V(.055f,.12f,.06f));
                }
                PrefabUtility.SaveAsPrefabAsset(root,Output+"/Prefabs/Model_CyberRazor.prefab");
                AssetDatabase.SaveAssets();
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}

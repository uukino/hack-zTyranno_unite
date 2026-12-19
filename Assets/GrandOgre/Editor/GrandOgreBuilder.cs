using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace GrandOgre.Editor
{
    public static class GrandOgreBuilder
    {
        const string Output="Assets/GrandOgre/Generated";
        static Scene scene;
        static Mesh cubeSphere, cylinder;
        static readonly Dictionary<string,Mesh> Shapes=new Dictionary<string,Mesh>();

        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int i=path.LastIndexOf('/');
            Folder(path.Substring(0,i));
            AssetDatabase.CreateFolder(path.Substring(0,i),path.Substring(i+1));
        }

        static Material Mat(string name,string hex,bool glow=false)
        {
            string path=Output+"/Materials/"+name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat!=null) return mat;
            var shader=Shader.Find(glow ? "ShowArena/Glow" : "ShowArena/Toon");
            if (shader==null) throw new System.InvalidOperationException("Show Arena shaders missing.");
            mat=new Material(shader) {name=name};
            ColorUtility.TryParseHtmlString("#"+hex,out Color color);
            mat.SetColor("_BaseColor",color);
            if (!glow) mat.SetColor("_RimColor",new Color(.58f,.38f,.83f));
            AssetDatabase.CreateAsset(mat,path);
            return mat;
        }

        static GameObject Group(string name,Transform parent=null)
        {
            var go=new GameObject(name);
            SceneManager.MoveGameObjectToScene(go,scene);
            if (parent!=null) go.transform.SetParent(parent,false);
            return go;
        }

        static GameObject Part(string name,Transform parent,Mesh mesh,Material mat,Vector3 pos,
            Vector3 size,Quaternion? rotation=null)
        {
            var go=Group(name,parent);
            go.transform.localPosition=pos; go.transform.localScale=size;
            go.transform.localRotation=rotation ?? Quaternion.identity;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial=mat;
            return go;
        }

        static Mesh Save(string name,List<Vector3> v,List<int> t)
        {
            var mesh=new Mesh {name=name};
            mesh.SetVertices(v); mesh.SetTriangles(t,0);
            var colors=new Color[v.Count];
            for (int i=0;i<colors.Length;i++) colors[i]=Color.white;
            mesh.colors=colors; mesh.RecalculateNormals(); mesh.RecalculateBounds();
            string path=Output+"/Meshes/"+name+".asset";
            var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old==null) { AssetDatabase.CreateAsset(mesh,path); return mesh; }
            EditorUtility.CopySerialized(mesh,old); Object.DestroyImmediate(mesh); EditorUtility.SetDirty(old);
            return old;
        }

        static Mesh Plate(string name,params Vector2[] points)
        {
            if (Shapes.TryGetValue(name,out var cached)) return cached;
            // Beveled armor panels, centered on the local XY plane, facing +Z.
            var outline=new List<Vector2>(points);
            float area=0;
            for (int i=0;i<outline.Count;i++)
            {
                var a=outline[i]; var b=outline[(i+1)%outline.Count];
                area+=a.x*b.y-b.x*a.y;
            }
            if (area<0) outline.Reverse();
            Vector2 center=Vector2.zero;
            foreach (var p in outline) center+=p;
            center/=outline.Count;
            var v=new List<Vector3>(); var t=new List<int>();
            void Face(params Vector3[] f)
            {
                int start=v.Count;
                v.AddRange(f);
                for (int j=1;j<f.Length-1;j++) t.AddRange(new[] {start,start+j,start+j+1});
            }
            Vector3 Point(int i,float scale,float z)
            {
                var p=center+(outline[i]-center)*scale;
                return new Vector3(p.x,p.y,z);
            }
            int n=outline.Count;
            var front=new Vector3[n]; var back=new Vector3[n];
            for (int i=0;i<n;i++) { front[i]=Point(i,.82f,.5f); back[n-1-i]=Point(i,.82f,-.5f); }
            Face(front); Face(back);
            for (int i=0;i<n;i++)
            {
                int j=(i+1)%n;
                Face(Point(i,.82f,.5f),Point(i,1,.30f),Point(j,1,.30f),Point(j,.82f,.5f));
                Face(Point(i,1,.30f),Point(i,1,-.30f),Point(j,1,-.30f),Point(j,1,.30f));
                Face(Point(i,1,-.30f),Point(i,.82f,-.5f),Point(j,.82f,-.5f),Point(j,1,-.30f));
            }
            var result=Save(name,v,t); Shapes[name]=result; return result;
        }

        static Vector2 V(float x,float y) => new Vector2(x,y);
        static Vector3 P(float x,float y,float z) => new Vector3(x,y,z);

        static void Disc(string name,Transform p,Material mat,Vector3 pos,float radius,float thickness,bool side=false)
        {
            var rot=side ? Quaternion.Euler(0,0,90) : Quaternion.Euler(90,0,0);
            Part(name,p,cylinder,mat,pos,new Vector3(radius*2,thickness*.5f,radius*2),rot);
        }

        [MenuItem("Show Arena/Build Grand Ogre model")]
        public static void Build()
        {
            Folder(Output); Folder(Output+"/Materials"); Folder(Output+"/Meshes"); Folder(Output+"/Prefabs");
            scene=EditorSceneManager.NewPreviewScene();
            Shapes.Clear();
            try
            {
                var temp=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                SceneManager.MoveGameObjectToScene(temp,scene);
                cubeSphere=temp.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(temp);
                temp=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                SceneManager.MoveGameObjectToScene(temp,scene);
                cylinder=temp.GetComponent<MeshFilter>().sharedMesh; Object.DestroyImmediate(temp);
                var armor=Mat("ArmorLavender","827A9F"); var light=Mat("ArmorHighlight","B4A9CD");
                var dark=Mat("JointGraphite","29243E"); var mid=Mat("ArmorPlum","47405F");
                var red=Mat("CoralEnamel","D52D51"); var glow=Mat("CrimsonLight","FF245C",true);
                var hot=Mat("CoreLight","FFB7D5",true);
                var chest=Plate("ChestPlate",V(-1.00f,.37f),V(-.66f,.65f),V(.66f,.65f),
                    V(1,.37f),V(.82f,-.37f),V(.38f,-.64f),V(-.38f,-.64f),V(-.82f,-.37f));
                var shell=Plate("ArmorShield",V(-.46f,.36f),V(-.24f,.52f),V(.30f,.48f),V(.48f,.22f),
                    V(.39f,-.35f),V(.12f,-.50f),V(-.36f,-.37f));
                var limb=Plate("LimbShield",V(-.36f,.43f),V(.26f,.50f),V(.40f,.24f),
                    V(.30f,-.43f),V(-.23f,-.50f),V(-.40f,-.18f));
                var helmet=Plate("HelmetShell",V(-.32f,.13f),V(-.19f,.35f),V(.18f,.35f),
                    V(.34f,.13f),V(.23f,-.28f),V(0,-.37f),V(-.23f,-.28f));
                var visor=Plate("VisorPanel",V(-.5f,.20f),V(.5f,.20f),V(.40f,-.12f),
                    V(0,-.30f),V(-.40f,-.12f));
                var fin=Plate("CrestFin",V(-.15f,-.42f),V(.14f,-.35f),V(.15f,.19f),
                    V(.01f,.55f),V(-.10f,.16f));
                var root=Group("Grand Ogre");
                var p=root.transform;
                void Ball(string name,Transform parent,Material mat,Vector3 pos,Vector3 size)
                    => Part(name,parent,cubeSphere,mat,pos,size);
                void Armor(string name,Transform parent,Mesh mesh,Material mat,Vector3 pos,Vector3 size, float angle=0)
                    => Part(name,parent,mesh,mat,pos,size,Quaternion.Euler(0,0,angle));
                Ball("Abdomen",p,dark,P(0,2.98f,0),P(1.26f,1.03f,.85f));
                Armor("Pelvic armor",p,shell,mid,P(0,2.42f,0),P(1.52f,.85f,.90f));
                Armor("Pelvic enamel",p,shell,red,P(0,2.45f,.44f),P(.42f,.57f,.16f));
                for (int i=0;i<3;i++)
                    Armor("Abdominal plate",p,limb,mid,P(0,2.78f+i*.20f,.34f),P(.88f,.27f,.24f));
                Armor("Main chest armor",p,chest,armor,P(0,3.65f,0),P(1.08f,.92f,.99f));
                Armor("Chest lower trim",p,chest,mid,P(0,3.31f,.25f),P(.80f,.43f,.56f));
                Armor("Back armor",p,chest,mid,P(0,3.65f,-.39f),P(.95f,.88f,.30f));
                Disc("Core bezel",p,dark,P(0,3.74f,.53f),.39f,.15f);
                Disc("Core rim",p,red,P(0,3.74f,.62f),.32f,.10f);
                Disc("Core light",p,glow,P(0,3.74f,.68f),.25f,.08f);
                Disc("Core center",p,hot,P(0,3.74f,.73f),.13f,.05f);
                Ball("Neck",p,dark,P(0,4.32f,0),P(.40f,.38f,.40f));
                Armor("Helmet",p,helmet,mid,P(0,4.65f,0),P(1.05f,1.12f,.84f));
                Armor("Face guard",p,helmet,armor,P(0,4.54f,.32f),P(.66f,.55f,.24f));
                Armor("Visor",p,visor,glow,P(0,4.71f,.46f),P(.68f,.28f,.10f));
                Armor("Helmet crest",p,fin,red,P(0,5.01f,0),P(.28f,.46f,.35f));
                for (int side=-1;side<=1;side+=2)
                {
                    float s=side;
                    Armor("Helmet side fin",p,fin,red,P(s*.46f,4.83f,0),P(.32f,.77f,.31f),-s*18);
                    Armor("Chest inlay",p,limb,light,P(s*.66f,3.87f,.41f),P(.52f,.48f,.18f),-s*24);
                    Armor("Chest light",p,visor,glow,P(s*.70f,3.65f,.51f),P(.29f,.10f,.07f),-s*18);
                    Ball("Shoulder joint",p,dark,P(s*1.04f,3.92f,0),P(.78f,.78f,.78f));
                    Armor("Shoulder armor",p,shell,armor,P(s*1.37f,4.03f,0),P(1.18f,.93f,1.0f),-s*12);
                    Armor("Shoulder enamel",p,limb,mid,P(s*1.42f,4.15f,.43f),P(.69f,.40f,.22f),-s*12);
                    Armor("Shoulder inlay",p,visor,glow,P(s*1.43f,4.22f,.55f),P(.42f,.09f,.06f),-s*12);
                    Armor("Shoulder crest",p,fin,red,P(s*1.17f,4.47f,-.12f),P(.38f,.80f,.38f),-s*18);
                    Armor("Upper arm armor",p,limb,mid,P(s*1.50f,3.58f,0),P(.72f,.78f,.78f),s*20);
                    Ball("Elbow",p,dark,P(s*1.66f,3.20f,0),P(.59f,.59f,.59f));
                    Disc("Elbow cap",p,armor,P(s*1.94f,3.20f,0),.22f,.13f,true);
                    Armor("Forearm armor",p,shell,armor,P(s*1.79f,2.85f,.06f),P(.88f,.86f,.85f),s*13);
                    Armor("Forearm stripe",p,limb,red,P(s*1.82f,2.90f,.45f),P(.31f,.59f,.13f),s*13);
                    Ball("Wrist joint",p,dark,P(s*1.85f,2.46f,.06f),P(.46f,.38f,.46f));
                    Armor("Fist",p,shell,mid,P(s*1.88f,2.22f,.08f),P(.81f,.62f,.73f),s*8);
                    for (int f=0;f<4;f++)
                        Armor("Finger plate",p,limb,armor,P(s*(1.62f+f*.17f),2.12f,.37f),P(.18f,.32f,.25f),s*8);
                    Armor("Thumb plate",p,limb,light,P(s*1.52f,2.29f,.29f),P(.24f,.38f,.32f),s*25);
                    Ball("Hip joint",p,dark,P(s*.58f,2.35f,0),P(.68f,.65f,.70f));
                    Armor("Thigh armor",p,shell,armor,P(s*.76f,1.99f,0),P(.82f,.98f,.84f),s*18);
                    Armor("Thigh inset",p,limb,mid,P(s*.80f,1.96f,.39f),P(.49f,.65f,.19f),s*18);
                    Ball("Knee joint",p,dark,P(s*.92f,1.48f,.08f),P(.65f,.60f,.66f));
                    Armor("Knee guard",p,shell,light,P(s*.92f,1.48f,.36f),P(.66f,.61f,.39f),s*5);
                    Armor("Shin armor",p,shell,mid,P(s*1.00f,.95f,0),P(.91f,.99f,.90f),s*7);
                    Armor("Shin stripe",p,limb,red,P(s*1.01f,.96f,.44f),P(.29f,.67f,.14f),s*7);
                    Armor("Foot",p,shell,armor,P(s*1.03f,.28f,.20f),P(1.02f,.49f,1.22f));
                    Armor("Toe enamel",p,limb,red,P(s*1.03f,.25f,.72f),P(.64f,.35f,.26f));
                    Armor("Sole",p,limb,dark,P(s*1.03f,.08f,.19f),P(1.04f,.16f,1.23f));
                }
                PrefabUtility.SaveAsPrefabAsset(root,Output+"/Prefabs/Model_GrandOgre.prefab");
                Object.DestroyImmediate(root); AssetDatabase.SaveAssets();
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); scene=default; }
            GrandOgreAnimationBuilder.Build();
        }
    }
}

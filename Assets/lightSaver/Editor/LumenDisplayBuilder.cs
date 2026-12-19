using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace LumenDisplay.Editor
{
    public static class LumenDisplayBuilder
    {
        const string Output = "Assets/LumenDisplay/Generated";
        static Scene scene;

        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int i=path.LastIndexOf('/');
            Folder(path.Substring(0,i));
            AssetDatabase.CreateFolder(path.Substring(0,i),path.Substring(i+1));
        }

        static Material Material(string name,string hex,bool glow=false,float alpha=1)
        {
            string path=Output+"/Materials/"+name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            var shader=Shader.Find(glow ? "ShowArena/Glow" : "ShowArena/Toon");
            if (shader == null) throw new System.InvalidOperationException("Show Arena shaders are missing.");
            mat=new Material(shader) { name=name };
            ColorUtility.TryParseHtmlString("#"+hex,out Color c);
            c.a=alpha; mat.SetColor("_BaseColor",c);
            if (!glow) mat.SetColor("_RimColor",new Color(.43f,.40f,.68f));
            AssetDatabase.CreateAsset(mat,path);
            return mat;
        }

        static Mesh Profile(string name,params Vector2[] points)
        {
            const int count=32;
            var v=new List<Vector3>(); var t=new List<int>(); var colors=new List<Color>();
            foreach (var p in points)
            for (int i=0;i<count;i++)
            {
                float a=2*Mathf.PI*i/count;
                v.Add(new Vector3(p.x,p.y*Mathf.Cos(a),p.y*Mathf.Sin(a)));
                colors.Add(Color.white);
            }
            for (int j=0;j<points.Length-1;j++)
            for (int i=0;i<count;i++)
            {
                int a=j*count+i,b=j*count+(i+1)%count,c=(j+1)*count+(i+1)%count,d=(j+1)*count+i;
                t.AddRange(new[] {a,b,d,b,c,d});
            }
            var mesh=new Mesh {name=name};
            mesh.SetVertices(v); mesh.SetTriangles(t,0); mesh.SetColors(colors);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            string path=Output+"/Meshes/"+name+".asset";
            var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old == null) { AssetDatabase.CreateAsset(mesh,path); return mesh; }
            EditorUtility.CopySerialized(mesh,old);
            Object.DestroyImmediate(mesh); EditorUtility.SetDirty(old);
            return old;
        }

        static GameObject Group(string name,Transform parent=null)
        {
            var go=new GameObject(name);
            SceneManager.MoveGameObjectToScene(go,scene);
            if (parent != null) go.transform.SetParent(parent,false);
            return go;
        }

        static void Part(string name,Transform parent,Mesh mesh,Material mat)
        {
            var go=Group(name,parent);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial=mat;
        }

        static Mesh Ring(string name,float x,float radius,float width)
        {
            return Profile(name,new Vector2(x-width*.5f,radius*.92f),
                new Vector2(x-width*.3f,radius),new Vector2(x+width*.3f,radius),
                new Vector2(x+width*.5f,radius*.92f));
        }

        [MenuItem("Show Arena/Build luminous display")]
        public static void Build()
        {
            Folder(Output); Folder(Output+"/Materials"); Folder(Output+"/Meshes"); Folder(Output+"/Prefabs");
            scene=EditorSceneManager.NewPreviewScene();
            try
            {
                var dark=Material("Midnight","29263B"); var grip=Material("Graphite","41394B");
                var silver=Material("LavenderSilver","88819D"); var edge=Material("PaleSilver","B7B2CB");
                var light=Material("CyanLight","49DFFF",true);
                var core=Material("WhiteLight","D9FFFF",true);
                var halo=Material("SoftCyan","27D6FF",true,.13f);
                var root=Group("Lumen Display");
                var p=root.transform;
                Part("Grip",p,Profile("GripProfile",new Vector2(-.18f,.18f),new Vector2(-.10f,.15f),
                    new Vector2(.70f,.15f),new Vector2(.78f,.18f)),grip);
                for (int i=0;i<8;i++)
                {
                    float x=-.08f+i*.105f;
                    Part("Grip detail "+i,p,Ring("GripRing"+i,x,.159f,.018f),dark);
                }
                Part("Rear cap",p,Profile("RearCap",new Vector2(.68f,.16f),new Vector2(.73f,.21f),
                    new Vector2(.85f,.21f),new Vector2(.89f,.16f),new Vector2(.89f,0)),silver);
                Part("Rear accent",p,Ring("RearAccent",.79f,.214f,.035f),light);
                Part("Front collar",p,Profile("FrontCollar",new Vector2(-.53f,.16f),new Vector2(-.49f,.22f),
                    new Vector2(-.31f,.22f),new Vector2(-.23f,.19f),new Vector2(-.16f,.17f)),silver);
                Part("Collar rim",p,Ring("CollarRim",-.48f,.225f,.045f),edge);
                Part("Collar light",p,Ring("CollarLight",-.39f,.224f,.035f),light);
                Part("End face",p,Profile("EndFace",new Vector2(-.55f,0),new Vector2(-.55f,.14f),
                    new Vector2(-.52f,.18f),new Vector2(-.49f,.19f)),dark);
                var luminous=Group("Luminous display",p).transform;
                Part("White core",luminous,Profile("CoreProfile",new Vector2(-3.08f,0),new Vector2(-3.05f,.025f),
                    new Vector2(-2.99f,.043f),new Vector2(-.54f,.043f),new Vector2(-.53f,0)),core);
                Part("Cyan edge",luminous,Profile("EdgeProfile",new Vector2(-3.10f,0),new Vector2(-3.06f,.044f),
                    new Vector2(-2.99f,.059f),new Vector2(-.54f,.059f)),light);
                Part("Soft light",luminous,Profile("HaloProfile",new Vector2(-3.12f,0),new Vector2(-3.06f,.075f),
                    new Vector2(-2.97f,.105f),new Vector2(-.54f,.105f)),halo);
                PrefabUtility.SaveAsPrefabAsset(root,Output+"/Prefabs/LumenDisplay.prefab");
                Object.DestroyImmediate(root);
                AssetDatabase.SaveAssets();
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); scene=default; }
        }
    }
}

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Piece = ComicBurstVisuals.ComicBurstVisual.Piece;
using Kind = ComicBurstVisuals.ComicBurstVisual.Kind;

namespace ComicBurstVisuals.Editor
{
    public static class ComicBurstBuilder
    {
        const string Root = "Assets/ComicBurstVisual/Generated";
        static Scene scene;

        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash=path.LastIndexOf('/');
            Folder(path.Substring(0,slash));
            AssetDatabase.CreateFolder(path.Substring(0,slash),path.Substring(slash+1));
        }

        static Material Material(string name,string hex,bool glow)
        {
            string path=Root+"/Materials/"+name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            var shader=Shader.Find(glow ? "ShowArena/Glow" : "ShowArena/Toon");
            if (shader == null) throw new System.InvalidOperationException("Show Arena shaders are required.");
            mat=new Material(shader) { name=name };
            ColorUtility.TryParseHtmlString("#"+hex,out Color color);
            mat.SetColor("_BaseColor",color);
            if (!glow) mat.SetColor("_RimColor",new Color(.65f,.35f,.28f));
            AssetDatabase.CreateAsset(mat,path);
            return mat;
        }

        static Mesh Mesh(string name,List<Vector3> v,List<int> t)
        {
            var mesh=new Mesh { name=name };
            mesh.SetVertices(v); mesh.SetTriangles(t,0);
            var colors=new List<Color>();
            for (int i=0;i<v.Count;i++) colors.Add(Color.white);
            mesh.SetColors(colors); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            string path=Root+"/Meshes/"+name+".asset";
            var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old == null) { AssetDatabase.CreateAsset(mesh,path); return mesh; }
            EditorUtility.CopySerialized(mesh,old);
            Object.DestroyImmediate(mesh); EditorUtility.SetDirty(old);
            return old;
        }

        static Mesh Ray()
        {
            var v=new List<Vector3> {new Vector3(0,0,0)};
            var t=new List<int>();
            for (int i=0;i<4;i++)
            {
                float a=i*Mathf.PI/2;
                v.Add(new Vector3(.5f*Mathf.Cos(a),.22f,.5f*Mathf.Sin(a)));
            }
            v.Add(new Vector3(.11f,1,0));
            for (int i=0;i<4;i++)
            {
                int a=1+i,b=1+(i+1)%4;
                t.AddRange(new[] {0,b,a,a,b,5});
            }
            return Mesh("TaperedLight",v,t);
        }

        static Mesh Ring()
        {
            var v=new List<Vector3>(); var t=new List<int>();
            const int n=96;
            var rng=new System.Random(48);
            for (int i=0;i<n;i++)
            {
                float a=2*Mathf.PI*i/n;
                float outer=1+(i%4==0 ? .23f+(float)rng.NextDouble()*.3f : (float)rng.NextDouble()*.08f);
                v.Add(new Vector3(.78f*Mathf.Cos(a),0,.78f*Mathf.Sin(a)));
                v.Add(new Vector3(outer*Mathf.Cos(a),0,outer*Mathf.Sin(a)));
            }
            for (int i=0;i<n;i++)
            {
                int a=i*2,b=((i+1)%n)*2;
                t.AddRange(new[] {a,b,a+1,a+1,b,b+1});
            }
            return Mesh("JaggedHalo",v,t);
        }

        static Mesh Spark()
        {
            var v=new List<Vector3> {new Vector3(0,0,.18f),new Vector3(0,0,-.18f)};
            var t=new List<int>();
            for (int i=0;i<10;i++)
            {
                float a=Mathf.PI/2+i*Mathf.PI/5, r=i%2==0 ? 1 : .38f;
                v.Add(new Vector3(r*Mathf.Cos(a),r*Mathf.Sin(a),0));
            }
            for (int i=0;i<10;i++)
            {
                int a=i+2,b=(i+1)%10+2;
                t.AddRange(new[] {0,a,b,1,b,a});
            }
            return Mesh("FivePointSpark",v,t);
        }

        static GameObject Group(string name,Transform parent=null)
        {
            var go=new GameObject(name);
            SceneManager.MoveGameObjectToScene(go,scene);
            if (parent != null) go.transform.SetParent(parent,false);
            return go;
        }

        [MenuItem("Show Arena/Build comic burst visual")]
        public static void Build()
        {
            Folder(Root); Folder(Root+"/Materials"); Folder(Root+"/Meshes"); Folder(Root+"/Prefabs");
            scene=EditorSceneManager.NewPreviewScene();
            try
            {
                var core=Material("HotCream","FFF0A0",true);
                var yellow=Material("Sunshine","FFC538",true);
                var orange=Material("Tangerine","F97825",false);
                var ember=Material("Vermilion","D94A28",false);
                var smoke=Material("LavenderSmoke","9C82A5",false);
                var lightSmoke=Material("PeachSmoke","D9A79B",false);
                var ray=Ray(); var ring=Ring(); var spark=Spark();
                var temp=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                SceneManager.MoveGameObjectToScene(temp,scene);
                var sphere=temp.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(temp);
                var root=Group("Comic Burst Visual");
                var pieces=new List<Piece>();
                var rng=new System.Random(874);
                float F(float a,float b) => Mathf.Lerp(a,b,(float)rng.NextDouble());
                Vector3 Direction(float low,float high)
                {
                    float a=F(0,2*Mathf.PI);
                    return new Vector3(Mathf.Cos(a),F(low,high),Mathf.Sin(a)).normalized;
                }
                void Add(string name,Mesh mesh,Material mat,Kind kind,Vector3 origin,Vector3 travel,
                    Vector3 size,Quaternion rotation,float delay,float life,float spin=0)
                {
                    var go=Group(name,root.transform);
                    go.AddComponent<MeshFilter>().sharedMesh=mesh;
                    go.AddComponent<MeshRenderer>().sharedMaterial=mat;
                    go.transform.localPosition=origin;
                    go.transform.localRotation=rotation;
                    go.transform.localScale=size;
                    pieces.Add(new Piece { target=go.transform, kind=kind, origin=origin, travel=travel,
                        size=size, rotation=rotation, delay=delay, life=life, spin=spin });
                }
                Add("Bright center",sphere,core,Kind.Core,new Vector3(0,.48f,0),Vector3.up*.2f,
                    new Vector3(1.6f,1.3f,1.6f),Quaternion.identity,0,.36f);
                Add("Ground halo",ring,yellow,Kind.Ring,new Vector3(0,.035f,0),Vector3.zero,
                    new Vector3(2.3f,1,2.3f),Quaternion.identity,0,.62f);
                for (int i=0;i<24;i++)
                {
                    var dir=Direction(.15f,1.7f);
                    Add("Light ray",ray,i%3==0 ? core : yellow,Kind.Ray,
                        new Vector3(0,.25f,0)+dir*.12f,dir*F(.2f,.8f),
                        new Vector3(F(.12f,.26f),F(1.4f,3.2f),F(.12f,.26f)),
                        Quaternion.FromToRotation(Vector3.up,dir),0,F(.28f,.52f));
                }
                for (int i=0;i<28;i++)
                {
                    var dir=Direction(.1f,1.4f);
                    float radius=F(.12f,.50f);
                    var mat=i%5==0 ? ember : (i%3==0 ? yellow : orange);
                    Add("Warm cloud",sphere,mat,Kind.Puff,new Vector3(0,.22f,0)+dir*radius,
                        dir*F(.4f,1.1f)+Vector3.up*.20f,
                        Vector3.Scale(Vector3.one*F(.40f,.72f),new Vector3(1,.9f,1)),
                        Quaternion.identity,F(0,.06f),F(.48f,.80f));
                }
                for (int i=0;i<24;i++)
                {
                    var dir=Direction(.1f,1.5f);
                    Add("Drifting smoke",sphere,i%2==0 ? smoke : lightSmoke,Kind.Puff,
                        new Vector3(0,.23f,0)+dir*F(.3f,.7f),dir*F(.7f,1.5f)+Vector3.up*.45f,
                        Vector3.one*F(.28f,.53f),Quaternion.identity,F(.12f,.27f),F(.72f,1.0f));
                }
                for (int i=0;i<20;i++)
                {
                    var dir=Direction(-.05f,1.5f);
                    Add("Star sparkle",spark,yellow,Kind.Spark,new Vector3(0,.3f,0),
                        dir*F(1.2f,2.6f),Vector3.one*F(.07f,.15f),
                        Quaternion.Euler(0,F(0,360),F(0,360)),F(0,.09f),F(.4f,.75f),F(-120,120));
                }
                var visual=root.AddComponent<ComicBurstVisual>();
                visual.pieces=pieces.ToArray(); visual.duration=1.3f;
                PrefabUtility.SaveAsPrefabAsset(root,Root+"/Prefabs/ComicBurst.prefab");
                Object.DestroyImmediate(root);
                AssetDatabase.SaveAssets();
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); scene=default; }
        }
    }
}

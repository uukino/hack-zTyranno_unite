using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ShowArena.Editor
{
    public static class DecorativeRocketBuilder
    {
        const string Root = "Assets/ShowArena/DecorativeRocket";
        const string Output = Root+"/Generated";
        static Scene scene;

        static Color ColorHex(string value)
        {
            ColorUtility.TryParseHtmlString("#"+value,out Color color);
            return color;
        }

        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash=path.LastIndexOf('/');
            Folder(path.Substring(0,slash));
            AssetDatabase.CreateFolder(path.Substring(0,slash),path.Substring(slash+1));
        }

        static Material Mat(string name,string color,bool glow=false)
        {
            string path=Output+"/Materials/"+name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            var shader=Shader.Find(glow ? "ShowArena/Glow" : "ShowArena/Toon");
            if (shader == null) throw new System.InvalidOperationException("Show Arena shaders are missing.");
            mat=new Material(shader) { name=name };
            mat.SetColor("_BaseColor",ColorHex(color));
            if (!glow) mat.SetColor("_RimColor",ColorHex("B9A9EF"));
            AssetDatabase.CreateAsset(mat,path);
            return mat;
        }

        static GameObject Group(string name,Transform parent=null)
        {
            var go=new GameObject(name);
            SceneManager.MoveGameObjectToScene(go,scene);
            if (parent != null) go.transform.SetParent(parent,false);
            return go;
        }

        static GameObject Shape(string name,Transform parent,Mesh mesh,Material mat,Vector3 pos)
        {
            var go=Group(name,parent);
            go.transform.localPosition=pos;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial=mat;
            return go;
        }

        static GameObject Primitive(string name,Transform parent,PrimitiveType type,Material mat,
            Vector3 pos,Vector3 scale,Quaternion? rotation=null)
        {
            var go=GameObject.CreatePrimitive(type);
            SceneManager.MoveGameObjectToScene(go,scene);
            go.name=name;
            go.transform.SetParent(parent,false);
            go.transform.localPosition=pos;
            go.transform.localScale=scale;
            go.transform.localRotation=rotation ?? Quaternion.identity;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<MeshRenderer>().sharedMaterial=mat;
            return go;
        }

        static Mesh SaveMesh(string name,List<Vector3> vertices,List<int> triangles,List<Color> colors=null)
        {
            var mesh=new Mesh { name=name };
            mesh.SetVertices(vertices); mesh.SetTriangles(triangles,0);
            if (colors != null) mesh.SetColors(colors);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            string path=Output+"/Meshes/"+name+".asset";
            var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old == null) { AssetDatabase.CreateAsset(mesh,path); return mesh; }
            EditorUtility.CopySerialized(mesh,old);
            Object.DestroyImmediate(mesh); EditorUtility.SetDirty(old);
            return old;
        }

        static Mesh Body(string name,params Vector2[] profile)
        {
            const int n=32;
            var v=new List<Vector3>(); var t=new List<int>();
            for (int j=0;j<profile.Length;j++)
            for (int i=0;i<n;i++)
            {
                float a=2*Mathf.PI*i/n;
                v.Add(new Vector3(profile[j].y*Mathf.Sin(a),profile[j].x,profile[j].y*Mathf.Cos(a)));
            }
            for (int j=0;j<profile.Length-1;j++)
            for (int i=0;i<n;i++)
            {
                int a=j*n+i,b=j*n+(i+1)%n,c=(j+1)*n+(i+1)%n,d=(j+1)*n+i;
                t.AddRange(new[] {a,b,d,b,c,d});
            }
            return SaveMesh(name,v,t);
        }

        static Mesh Fin()
        {
            var outline=new[] { new Vector2(.30f,1.22f),new Vector2(.64f,1.02f),
                new Vector2(.96f,.39f),new Vector2(.94f,.21f),new Vector2(.48f,.47f) };
            var v=new List<Vector3>(); var t=new List<int>();
            for (int side=0;side<2;side++)
                foreach (var p in outline) v.Add(new Vector3(p.x,p.y,side==0 ? -.055f : .055f));
            int n=outline.Length;
            for (int i=1;i<n-1;i++) t.AddRange(new[] {0,i,i+1,n,n+i+1,n+i});
            for (int i=0;i<n;i++)
            {
                int j=(i+1)%n;
                t.AddRange(new[] {i,n+i,j,j,n+i,n+j});
            }
            return SaveMesh("ToyFin",v,t);
        }

        static Mesh Ring(string name,float radius,float tube,bool flat=false)
        {
            int n=64, m=flat ? 2 : 10;
            var v=new List<Vector3>(); var t=new List<int>(); var colors=new List<Color>();
            for (int i=0;i<n;i++)
            for (int j=0;j<m;j++)
            {
                float a=2*Mathf.PI*i/n, b=2*Mathf.PI*j/m;
                float r=flat ? radius+(j==0 ? -tube : tube) : radius+tube*Mathf.Cos(b);
                v.Add(new Vector3(r*Mathf.Cos(a),r*Mathf.Sin(a),flat ? 0 : tube*Mathf.Sin(b)));
                colors.Add(flat ? new Color(1,1,1,j==0 ? .15f : 1) : Color.white);
            }
            for (int i=0;i<n;i++)
            for (int j=0;j<(flat ? 1 : m);j++)
            {
                int a=i*m+j,b=((i+1)%n)*m+j,c=((i+1)%n)*m+(j+1)%m,d=i*m+(j+1)%m;
                t.AddRange(new[] {a,b,d,b,c,d});
            }
            return SaveMesh(name,v,t,colors);
        }

        static Mesh Star()
        {
            var v=new List<Vector3> { new Vector3(0,0,.08f), new Vector3(0,0,-.08f) };
            var t=new List<int>();
            for (int i=0;i<10;i++)
            {
                float a=Mathf.PI/2+i*Mathf.PI/5, r=i%2==0 ? 1 : .43f;
                v.Add(new Vector3(r*Mathf.Cos(a),r*Mathf.Sin(a),0));
            }
            for (int i=0;i<10;i++)
            {
                int a=2+i,b=2+(i+1)%10;
                t.AddRange(new[] {0,a,b,1,b,a});
            }
            return SaveMesh("BurstStar",v,t);
        }

        static void Rocket()
        {
            var cream=Mat("Cream","FFF0D8"); var red=Mat("Coral","E44355");
            var gold=Mat("Gold","F4B45E"); var purple=Mat("Purple","65508A");
            var glass=Mat("Window","41B8E8"); var glow=Mat("Glint","A4F1FF",true);
            var root=Group("Decorative Rocket");
            var p=root.transform;
            Shape("Rounded shell",p,Body("ToyShell",new Vector2(.32f,.18f),new Vector2(.45f,.32f),
                new Vector2(.8f,.43f),new Vector2(1.4f,.46f),new Vector2(1.85f,.38f),
                new Vector2(2.04f,.28f)),cream,Vector3.zero);
            Shape("Coral cap",p,Body("ToyCap",new Vector2(1.90f,.36f),new Vector2(2.05f,.29f),
                new Vector2(2.26f,.16f),new Vector2(2.39f,.025f),new Vector2(2.4f,0)),red,Vector3.zero);
            Shape("Gold seam",p,Body("CapBand",new Vector2(1.88f,.374f),new Vector2(1.94f,.345f)),gold,Vector3.zero);
            Shape("Lower stripe",p,Body("LowerBand",new Vector2(.53f,.36f),new Vector2(.63f,.39f)),red,Vector3.zero);
            Shape("Base trim",p,Body("BaseTrim",new Vector2(.26f,.18f),new Vector2(.30f,.26f),
                new Vector2(.43f,.32f),new Vector2(.48f,.33f)),purple,Vector3.zero);
            var fin=Fin(); var rim=Ring("WindowRim",.19f,.037f);
            for (int i=0;i<4;i++)
            {
                var pivot=Group("Decorative fin "+i,p).transform;
                pivot.localRotation=Quaternion.Euler(0,90*i,0);
                Shape("Fin",pivot,fin,red,Vector3.zero);
            }
            for (int i=0;i<3;i++)
            {
                var pivot=Group("Porthole "+i,p).transform;
                pivot.localRotation=Quaternion.Euler(0,120*i,0);
                Shape("Gold rim",pivot,rim,gold,new Vector3(0,1.42f,.435f));
                Primitive("Glass",pivot,PrimitiveType.Sphere,glass,new Vector3(0,1.42f,.442f),new Vector3(.35f,.35f,.10f));
                Primitive("Reflection",pivot,PrimitiveType.Sphere,glow,new Vector3(-.07f,1.49f,.489f),new Vector3(.09f,.045f,.025f));
            }
            PrefabUtility.SaveAsPrefabAsset(root,Output+"/Prefabs/DecorativeRocket.prefab");
            Object.DestroyImmediate(root);
        }

        static void Particles(Transform parent,string name,Mesh mesh,Material mat,int count,
            float speed,float size,float life,bool smoke)
        {
            var go=Group(name,parent);
            var ps=go.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;
            main.duration=life; main.loop=false; main.playOnAwake=true;
            main.startLifetime=new ParticleSystem.MinMaxCurve(life*.65f,life);
            main.startSpeed=new ParticleSystem.MinMaxCurve(speed*.55f,speed);
            main.startSize=new ParticleSystem.MinMaxCurve(size*.65f,size);
            main.startRotation=new ParticleSystem.MinMaxCurve(0,2*Mathf.PI);
            main.gravityModifier=smoke ? -.09f : .12f;
            main.maxParticles=count+4; main.simulationSpace=ParticleSystemSimulationSpace.Local;
            var emission=ps.emission; emission.rateOverTime=0;
            emission.SetBursts(new[] {new ParticleSystem.Burst(0,(short)count)});
            var shape=ps.shape; shape.shapeType=ParticleSystemShapeType.Sphere; shape.radius=.08f;
            var sizeLife=ps.sizeOverLifetime; sizeLife.enabled=true;
            sizeLife.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(
                new Keyframe(0,smoke ? .45f : .8f),new Keyframe(.28f,1),new Keyframe(1,0)));
            var renderer=go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode=ParticleSystemRenderMode.Mesh; renderer.mesh=mesh; renderer.sharedMaterial=mat;
        }

        static void Burst()
        {
            var gold=Mat("StarLight","FFD467",true); var cyan=Mat("RingLight","63DAFF",true);
            var smoke=Mat("Cloud","BBA6BE");
            var ring=Ring("BurstRing",1,.065f,true); var star=Star();
            var root=Group("Generic Burst");
            var wave=Group("Expanding ring",root.transform);
            var moving=Group("Ring shape",wave.transform);
            var ringObject=Shape("Halo",moving.transform,ring,cyan,Vector3.zero);
            ringObject.transform.localRotation=Quaternion.Euler(90,0,0);
            var motion=wave.AddComponent<VisualEffectMotion>();
            motion.movingShape=moving.transform; motion.duration=.65f; motion.startScale=.25f; motion.endScale=3f;
            Particles(root.transform,"Stars",star,gold,28,3.3f,.15f,.8f,false);
            var temp=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            SceneManager.MoveGameObjectToScene(temp,scene);
            var sphere=temp.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(temp);
            Particles(root.transform,"Cloud puffs",sphere,smoke,20,1.45f,.32f,1.25f,true);
            root.AddComponent<VisualEffectMotion>().duration=1.35f;
            PrefabUtility.SaveAsPrefabAsset(root,Output+"/Prefabs/GenericBurst.prefab");
            Object.DestroyImmediate(root);
        }

        [MenuItem("Show Arena/Build decorative rocket and burst")]
        public static void Build()
        {
            Folder(Output); Folder(Output+"/Materials"); Folder(Output+"/Meshes"); Folder(Output+"/Prefabs");
            scene=EditorSceneManager.NewPreviewScene();
            try { Rocket(); Burst(); AssetDatabase.SaveAssets(); }
            finally { EditorSceneManager.ClosePreviewScene(scene); scene=default; }
        }
    }
}

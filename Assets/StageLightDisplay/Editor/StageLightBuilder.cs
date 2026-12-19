using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Piece = StageLightDisplay.CyanLightDisplay.Piece;

namespace StageLightDisplay.Editor
{
    public static class StageLightBuilder
    {
        const string Root="Assets/StageLightDisplay/Generated";
        const string Clips="Assets/Stage&Character/Animetion";
        static Scene scene;

        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int i=path.LastIndexOf('/');
            Folder(path.Substring(0,i));
            AssetDatabase.CreateFolder(path.Substring(0,i),path.Substring(i+1));
        }

        static void Rotation(AnimationClip clip,string path,float[] times,Quaternion[] poses)
        {
            var curves=new[] {new AnimationCurve(),new AnimationCurve(),new AnimationCurve(),new AnimationCurve()};
            Quaternion prev=Quaternion.identity;
            for (int i=0;i<times.Length;i++)
            {
                var q=poses[i];
                if (i>0 && Quaternion.Dot(prev,q)<0) q=new Quaternion(-q.x,-q.y,-q.z,-q.w);
                prev=q;
                curves[0].AddKey(times[i],q.x); curves[1].AddKey(times[i],q.y);
                curves[2].AddKey(times[i],q.z); curves[3].AddKey(times[i],q.w);
            }
            string[] props={"m_LocalRotation.x","m_LocalRotation.y","m_LocalRotation.z","m_LocalRotation.w"};
            for (int c=0;c<4;c++)
            {
                for (int i=0;i<curves[c].length;i++)
                {
                    AnimationUtility.SetKeyLeftTangentMode(curves[c],i,AnimationUtility.TangentMode.ClampedAuto);
                    AnimationUtility.SetKeyRightTangentMode(curves[c],i,AnimationUtility.TangentMode.ClampedAuto);
                }
                AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(path,typeof(Transform),props[c]),curves[c]);
            }
        }

        static void Gesture()
        {
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(Clips+"/Model_ArenaRunner_Run.controller");
            if (controller==null) throw new System.InvalidOperationException("Runner controller missing.");
            var clip=new AnimationClip {name="Model_ArenaRunner_StageLift",frameRate=30};
            float[] times={0,.22f,.48f,.56f,.66f,.81f,.98f,1.15f,1.55f};
            float[] lean={0,-4,-12,-12,-12,12,22,16,0};
            var body=new Quaternion[times.Length]; var head=new Quaternion[times.Length];
            for (int i=0;i<times.Length;i++)
            {
                body[i]=Quaternion.Euler(lean[i],0,0);
                head[i]=Quaternion.Euler(-lean[i]*.5f,0,0);
            }
            string spine="Rig/Hips/Spine";
            Rotation(clip,spine,times,body); Rotation(clip,spine+"/Head",times,head);
            for (int side=0;side<2;side++)
            {
                float s=side==0 ? -1 : 1;
                string suffix=side==0 ? "Left" : "Right";
                Vector3 upperRest=new Vector3(s*.15f,-.26f,-.015f);
                Vector3 foreRest=new Vector3(s*.03f,-.20f,.135f);
                var upper=new Quaternion[times.Length]; var fore=new Quaternion[times.Length];
                var hand=new Quaternion[times.Length];
                for (int i=0;i<times.Length;i++)
                {
                    if (i==0 || i==times.Length-1)
                    {
                        upper[i]=Quaternion.identity; fore[i]=Quaternion.identity; hand[i]=Quaternion.identity;
                        continue;
                    }
                    Vector3 a,b;
                    if (i==1) { a=new Vector3(s*.22f,.02f,.8f); b=new Vector3(-s*.05f,.38f,.65f); }
                    else if (i<=4) { a=new Vector3(s*.22f,1,.15f); b=new Vector3(-s*.08f,.95f,-.22f); }
                    else if (i==5) { a=new Vector3(s*.16f,.24f,1); b=new Vector3(-s*.05f,.02f,1); }
                    else { a=new Vector3(s*.18f,-.72f,.78f); b=new Vector3(-s*.08f,-.72f,.62f); }
                    var inverse=Quaternion.Inverse(body[i]);
                    upper[i]=Quaternion.FromToRotation(upperRest,inverse*a);
                    fore[i]=Quaternion.FromToRotation(foreRest,Quaternion.Inverse(upper[i])*inverse*b);
                    hand[i]=Quaternion.identity;
                }
                string arm=spine+"/Arm"+suffix;
                Rotation(clip,arm,times,upper); Rotation(clip,arm+"/Forearm"+suffix,times,fore);
            }
            clip.EnsureQuaternionContinuity();
            var settings=AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime=false; AnimationUtility.SetAnimationClipSettings(clip,settings);
            string path=Clips+"/Model_ArenaRunner_StageLift.anim";
            var old=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (old==null) AssetDatabase.CreateAsset(clip,path);
            else { EditorUtility.CopySerialized(clip,old); Object.DestroyImmediate(clip); clip=old; EditorUtility.SetDirty(clip); }
            var machine=controller.layers[0].stateMachine;
            AnimatorState state=null;
            foreach (var child in machine.states) if (child.state.name=="StageLift") state=child.state;
            if (state==null) state=machine.AddState("StageLift");
            state.motion=clip; EditorUtility.SetDirty(state); EditorUtility.SetDirty(controller);
        }

        static Material Mat(string name,Color color)
        {
            string path=Root+"/Materials/"+name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat!=null) return mat;
            var shader=Shader.Find("ShowArena/Glow");
            if (shader==null) throw new System.InvalidOperationException("Glow shader missing.");
            mat=new Material(shader) {name=name};
            mat.SetColor("_BaseColor",color); AssetDatabase.CreateAsset(mat,path);
            return mat;
        }

        static Material SoftMat(string name,Color tint)
        {
            var shader=Shader.Find("StageLightDisplay/SoftColumn");
            if (shader==null) throw new System.InvalidOperationException("Soft column shader missing.");
            string path=Root+"/Materials/"+name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat==null) { mat=new Material(shader); AssetDatabase.CreateAsset(mat,path); }
            mat.shader=shader; mat.SetColor("_BaseColor",tint); EditorUtility.SetDirty(mat);
            return mat;
        }

        static Mesh Mesh(string name,List<Vector3> v,List<int> tri,List<Color> colors)
        {
            var mesh=new Mesh {name=name};
            mesh.SetVertices(v); mesh.SetTriangles(tri,0); mesh.SetColors(colors);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            string path=Root+"/Meshes/"+name+".asset";
            var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old==null) { AssetDatabase.CreateAsset(mesh,path); return mesh; }
            // Update the native mesh buffers on the existing asset so scene instances
            // referencing it receive the new geometry immediately.
            old.Clear();
            old.SetVertices(v); old.SetTriangles(tri,0); old.SetColors(colors);
            old.RecalculateNormals(); old.RecalculateBounds();
            Object.DestroyImmediate(mesh); EditorUtility.SetDirty(old);
            return old;
        }

        static Mesh Arc()
        {
            var v=new List<Vector3>(); var c=new List<Color>(); var tri=new List<int>();
            const int n=64;
            for (int i=0;i<=n;i++)
            {
                float t=i/(float)n, a=t*2*Mathf.PI*.78f;
                float cap=Mathf.Min(1,Mathf.Min(t/.045f,(1-t)/.07f));
                float w=.46f*Mathf.SmoothStep(0,1,cap);
                Vector3 d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                v.Add(d*(1-w*.65f)); v.Add(d*(1-w*.48f)); v.Add(d);
                v.Add(d*(1+w*.48f)); v.Add(d*(1+w*.80f));
                c.Add(new Color(1,1,1,0)); c.Add(new Color(1,1,1,.85f)); c.Add(Color.white);
                c.Add(new Color(1,1,1,.85f)); c.Add(new Color(1,1,1,0));
                if (i<n)
                {
                    int k=i*5;
                    for (int j=0;j<4;j++) tri.AddRange(new[] {k+j,k+j+5,k+j+1,k+j+1,k+j+5,k+j+6});
                }
            }
            return Mesh("CyanArc",v,tri,c);
        }

        static Mesh Column()
        {
            var v=new List<Vector3>(); var c=new List<Color>(); var tri=new List<int>();
            float[] y={0,.05f,.20f,.65f,.88f,.96f,.99f,1};
            float[] r={1.05f,1.15f,1.12f,1.06f,1.00f,.83f,.45f,0};
            float[] alpha={.30f,.95f,.88f,.76f,.64f,.42f,.20f,0};
            const int n=16;
            for (int j=0;j<y.Length;j++)
            for (int i=0;i<n;i++)
            {
                float a=2*Mathf.PI*i/n;
                v.Add(new Vector3(r[j]*Mathf.Cos(a),y[j]*3.3f,r[j]*Mathf.Sin(a)));
                c.Add(new Color(1,1,1,alpha[j]));
            }
            for (int j=0;j<y.Length-1;j++)
            for (int i=0;i<n;i++)
            {
                int a=j*n+i,b=j*n+(i+1)%n,d=(j+1)*n+i,e=(j+1)*n+(i+1)%n;
                tri.AddRange(new[] {a,b,d,b,e,d});
            }
            return Mesh("LightColumn",v,tri,c);
        }

        static Mesh Spark()
        {
            var v=new List<Vector3> {Vector3.down,new Vector3(.09f,1,0),new Vector3(.20f,0,0),
                new Vector3(0,0,.20f),new Vector3(-.20f,0,0),new Vector3(0,0,-.20f)};
            var tri=new List<int>(); var c=new List<Color>();
            for (int i=0;i<6;i++) c.Add(Color.white);
            for (int i=0;i<4;i++) {int a=2+i,b=2+(i+1)%4; tri.AddRange(new[] {0,b,a,1,a,b});}
            return Mesh("LightShard",v,tri,c);
        }

        static void Visual()
        {
            var cyan=Mat("Cyan",new Color(.08f,.68f,1,1));
            var white=Mat("Ice",new Color(.62f,.94f,1,1));
            var arc=Arc(); var column=Column(); var spark=Spark();
            scene=EditorSceneManager.NewPreviewScene();
            try
            {
                var root=new GameObject("Cyan Light Display");
                SceneManager.MoveGameObjectToScene(root,scene);
                var pieces=new List<Piece>();
                void Add(string name,Mesh mesh,Material mat,Vector3 pos,Vector3 travel,Vector3 size,
                    Quaternion rotation,float delay,float life,float spin,bool ring)
                {
                    var go=new GameObject(name); SceneManager.MoveGameObjectToScene(go,scene);
                    go.transform.SetParent(root.transform,false); go.transform.localPosition=pos;
                    go.transform.localRotation=rotation; go.transform.localScale=size;
                    go.AddComponent<MeshFilter>().sharedMesh=mesh;
                    var renderer=go.AddComponent<MeshRenderer>(); renderer.sharedMaterial=mat;
                    pieces.Add(new Piece {target=go.transform,renderer=renderer,origin=pos,travel=travel,size=size,
                        rotation=rotation,delay=delay,life=life,spin=spin,ring=ring,drifting=name=="Rising light shard"});
                }
                for (int i=0;i<4;i++)
                    Add("Spiral light",arc,i%2==0 ? cyan : white,new Vector3(0,.045f+i*.18f,0),
                        Vector3.up*.12f,Vector3.one*(1+i*.12f),Quaternion.Euler(0,i*95,0),
                        i*.045f,.82f,220-i*35,true);
                Add("Central column",column,SoftMat("SoftIceColumn",new Color(.62f,.94f,1,.58f)),Vector3.zero,Vector3.zero,Vector3.one,
                    Quaternion.identity,.08f,.86f,0,false);
                Add("Column halo",column,SoftMat("SoftCyanColumn",new Color(.08f,.68f,1,.18f)),Vector3.zero,Vector3.zero,new Vector3(2.2f,1.16f,2.2f),
                    Quaternion.identity,.05f,.95f,0,false);
                var rng=new System.Random(219);
                float F(float a,float b) => Mathf.Lerp(a,b,(float)rng.NextDouble());
                for (int i=0;i<36;i++)
                {
                    float angle=F(0,Mathf.PI*2), r=F(.15f,1.05f);
                    var dir=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                    Add("Rising light shard",spark,i%3==0 ? white : cyan,dir*r+Vector3.up*F(.02f,.25f),
                        dir*F(.05f,.50f)+Vector3.up*F(.8f,2.8f),new Vector3(F(.15f,.35f),F(.18f,.65f),F(.15f,.35f)),
                        Quaternion.Euler(F(-15,15),0,F(-15,15)),F(0,.20f),F(.45f,.85f),0,false);
                }
                var effect=root.AddComponent<CyanLightDisplay>(); effect.pieces=pieces.ToArray(); effect.duration=1.2f;
                effect.peakTime=.32f; effect.holdDuration=2f;
                PrefabUtility.SaveAsPrefabAsset(root,Root+"/Prefabs/CyanLightDisplay.prefab");
                Object.DestroyImmediate(root);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); scene=default; }
        }

        [MenuItem("Show Arena/Build cyan stage display")]
        public static void Build()
        {
            Folder(Root); Folder(Root+"/Meshes"); Folder(Root+"/Materials"); Folder(Root+"/Prefabs");
            Gesture(); Visual(); AssetDatabase.SaveAssets();
        }

        [MenuItem("Show Arena/Update cyan light column")]
        public static void UpdateColumn()
        {
            Arc(); Column();
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Show Arena/Update soft light display")]
        public static void UpdateSoftDisplay()
        {
            Arc(); Column();
            var core=SoftMat("SoftIceColumn",new Color(.62f,.94f,1,.58f));
            var halo=SoftMat("SoftCyanColumn",new Color(.08f,.68f,1,.18f));
            string path=Root+"/Prefabs/CyanLightDisplay.prefab";
            var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                root.transform.Find("Central column").GetComponent<Renderer>().sharedMaterial=core;
                root.transform.Find("Column halo").GetComponent<Renderer>().sharedMaterial=halo;
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
        }
    }
}

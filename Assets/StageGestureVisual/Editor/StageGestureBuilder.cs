using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace StageGestureVisuals.Editor
{
    public static class StageGestureBuilder
    {
        const string Root="Assets/StageGestureVisual/Generated";
        const string Clips="Assets/ShowArena/Animetion";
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
            Quaternion previous=Quaternion.identity;
            for (int i=0;i<times.Length;i++)
            {
                Quaternion q=poses[i];
                if (i>0 && Quaternion.Dot(previous,q)<0) q=new Quaternion(-q.x,-q.y,-q.z,-q.w);
                previous=q;
                curves[0].AddKey(times[i],q.x); curves[1].AddKey(times[i],q.y);
                curves[2].AddKey(times[i],q.z); curves[3].AddKey(times[i],q.w);
            }
            string[] names={"m_LocalRotation.x","m_LocalRotation.y","m_LocalRotation.z","m_LocalRotation.w"};
            for (int c=0;c<4;c++)
            {
                for (int i=0;i<curves[c].length;i++)
                {
                    AnimationUtility.SetKeyLeftTangentMode(curves[c],i,AnimationUtility.TangentMode.ClampedAuto);
                    AnimationUtility.SetKeyRightTangentMode(curves[c],i,AnimationUtility.TangentMode.ClampedAuto);
                }
                AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(path,typeof(Transform),names[c]),curves[c]);
            }
        }

        static void Gesture()
        {
            float[] times={0,.25f,.48f,.70f,.92f,1.12f,1.60f};
            var clip=new AnimationClip {name="Model_ArenaRunner_StageGesture",frameRate=30};
            string hips="Rig/Hips", spine=hips+"/Spine";
            float[] turns={0,5,12,-4,-16,-16,0};
            float[] lean={0,1,3,5,7,6,0};
            var hip=new Quaternion[times.Length]; var body=new Quaternion[times.Length]; var head=new Quaternion[times.Length];
            var right=new Quaternion[times.Length]; var elbow=new Quaternion[times.Length];
            var left=new Quaternion[times.Length]; var leftElbow=new Quaternion[times.Length];
            Vector3 rest=new Vector3(.15f,-.26f,-.015f);
            Vector3[] rightDirections={
                rest,new Vector3(.40f,.08f,.23f),new Vector3(.65f,.60f,.35f),
                new Vector3(.02f,.16f,1),new Vector3(-.78f,-.56f,.48f),
                new Vector3(-.78f,-.56f,.48f),rest
            };
            Vector3[] leftDirections={
                new Vector3(-.15f,-.26f,-.015f),new Vector3(-.25f,-.26f,0),
                new Vector3(-.40f,-.20f,-.15f),new Vector3(-.47f,-.16f,-.20f),
                new Vector3(-.52f,-.12f,-.25f),new Vector3(-.42f,-.18f,-.18f),
                new Vector3(-.15f,-.26f,-.015f)
            };
            float[] bend={0,-12,-8,-6,-4,-4,0};
            for (int i=0;i<times.Length;i++)
            {
                hip[i]=Quaternion.Euler(0,turns[i]*.28f,0);
                body[i]=Quaternion.Euler(lean[i],turns[i],-turns[i]*.18f);
                head[i]=Quaternion.Euler(-lean[i]*.55f,turns[i]*.35f,0);
                right[i]=Quaternion.FromToRotation(rest,rightDirections[i]);
                elbow[i]=Quaternion.Euler(bend[i],0,0);
                left[i]=Quaternion.FromToRotation(new Vector3(-.15f,-.26f,-.015f),leftDirections[i]);
                leftElbow[i]=Quaternion.Euler(bend[i]*.5f,0,0);
            }
            Rotation(clip,hips,times,hip); Rotation(clip,spine,times,body);
            Rotation(clip,spine+"/Head",times,head);
            Rotation(clip,spine+"/ArmRight",times,right);
            Rotation(clip,spine+"/ArmRight/ForearmRight",times,elbow);
            Rotation(clip,spine+"/ArmLeft",times,left);
            Rotation(clip,spine+"/ArmLeft/ForearmLeft",times,leftElbow);
            clip.EnsureQuaternionContinuity();
            string path=Clips+"/Model_ArenaRunner_StageGesture.anim";
            var existing=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (existing == null) AssetDatabase.CreateAsset(clip,path);
            else { EditorUtility.CopySerialized(clip,existing); Object.DestroyImmediate(clip); clip=existing; EditorUtility.SetDirty(clip); }
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(Clips+"/Model_ArenaRunner_Run.controller");
            if (controller == null) throw new System.InvalidOperationException("Runner controller missing.");
            var machine=controller.layers[0].stateMachine;
            AnimatorState state=null;
            foreach (var child in machine.states) if (child.state.name=="StageGesture") state=child.state;
            if (state==null) state=machine.AddState("StageGesture");
            state.motion=clip;
            EditorUtility.SetDirty(state); EditorUtility.SetDirty(controller);
        }

        static Mesh Ribbon(string name,float width,float offset)
        {
            var v=new List<Vector3>(); var c=new List<Color>(); var tri=new List<int>();
            Vector3 a=new Vector3(1.25f,.90f,0), b=new Vector3(-.2f,1.25f,0), d=new Vector3(-1.15f,-.82f,0);
            const int n=64;
            for (int i=0;i<=n;i++)
            {
                float t=i/(float)n, u=1-t;
                Vector3 p=u*u*a+2*u*t*b+t*t*d;
                Vector3 tangent=(2*u*(b-a)+2*t*(d-b)).normalized;
                Vector3 normal=new Vector3(-tangent.y,tangent.x,0);
                float w=width*Mathf.Pow(Mathf.Max(0,Mathf.Sin(Mathf.PI*t)),.7f);
                p+=normal*offset;
                v.Add(p-normal*w); v.Add(p); v.Add(p+normal*w);
                c.Add(new Color(1,1,1,0)); c.Add(new Color(1,1,1,.95f)); c.Add(new Color(1,1,1,0));
                if (i<n)
                {
                    int k=i*3;
                    tri.AddRange(new[] {k,k+3,k+1,k+1,k+3,k+4,k+1,k+4,k+2,k+2,k+4,k+5});
                }
            }
            var mesh=new Mesh {name=name};
            mesh.SetVertices(v); mesh.SetColors(c); mesh.SetTriangles(tri,0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            string path=Root+"/Meshes/"+name+".asset";
            var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old==null) { AssetDatabase.CreateAsset(mesh,path); return mesh; }
            EditorUtility.CopySerialized(mesh,old); Object.DestroyImmediate(mesh); EditorUtility.SetDirty(old);
            return old;
        }

        static void LightVisual()
        {
            var shader=Shader.Find("ShowArena/Glow");
            if (shader==null) throw new System.InvalidOperationException("Glow shader missing.");
            string matPath=Root+"/Materials/Cyan.mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat==null)
            {
                mat=new Material(shader) {name="Cyan"};
                mat.SetColor("_BaseColor",new Color(.16f,.82f,1,1));
                AssetDatabase.CreateAsset(mat,matPath);
            }
            var broad=Ribbon("StageRibbon",.17f,0);
            var fine=Ribbon("StageRibbonFine",.038f,.19f);
            scene=EditorSceneManager.NewPreviewScene();
            try
            {
                var root=new GameObject("Cyan Stage Ribbon");
                SceneManager.MoveGameObjectToScene(root,scene);
                var moving=new GameObject("Ribbon");
                SceneManager.MoveGameObjectToScene(moving,scene);
                moving.transform.SetParent(root.transform,false);
                void Add(string name,Mesh mesh)
                {
                    var go=new GameObject(name);
                    SceneManager.MoveGameObjectToScene(go,scene);
                    go.transform.SetParent(moving.transform,false);
                    go.AddComponent<MeshFilter>().sharedMesh=mesh;
                    go.AddComponent<MeshRenderer>().sharedMaterial=mat;
                }
                Add("Broad light",broad); Add("Fine light",fine);
                var motion=root.AddComponent<ShowArena.VisualEffectMotion>();
                motion.movingShape=moving.transform; motion.duration=.65f;
                motion.startScale=.85f; motion.endScale=1.08f;
                PrefabUtility.SaveAsPrefabAsset(root,Root+"/Prefabs/CyanStageRibbon.prefab");
                Object.DestroyImmediate(root);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); scene=default; }
        }

        [MenuItem("Show Arena/Build stage gesture visuals")]
        public static void Build()
        {
            Folder(Root); Folder(Root+"/Meshes"); Folder(Root+"/Materials"); Folder(Root+"/Prefabs");
            Gesture(); LightVisual(); AssetDatabase.SaveAssets();
        }
    }
}

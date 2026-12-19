using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GrandOgre.Editor
{
    public static class GrandOgreAnimationBuilder
    {
        const string FolderPath="Assets/GrandOgre/Animetion";
        const string PrefabPath="Assets/GrandOgre/Generated/Prefabs/Model_GrandOgre.prefab";

        static Transform Joint(string name,Transform parent,Vector3 pos)
        {
            var t=new GameObject(name).transform;
            t.SetParent(parent,false); t.localPosition=pos;
            return t;
        }

        static void Rig(GameObject root)
        {
            if (root.transform.Find("Rig")!=null) return;
            var parts=new List<Transform>();
            foreach (Transform child in root.transform) parts.Add(child);
            var rig=Joint("Rig",root.transform,Vector3.zero);
            var hips=Joint("Hips",rig,new Vector3(0,2.35f,0));
            var spine=Joint("Spine",hips,new Vector3(0,.45f,0));
            var head=Joint("Head",spine,new Vector3(0,1.52f,0));
            var upperArm=new Transform[2]; var forearm=new Transform[2]; var hand=new Transform[2];
            var thigh=new Transform[2]; var shin=new Transform[2]; var foot=new Transform[2];
            for (int i=0;i<2;i++)
            {
                float s=i==0 ? -1 : 1;
                string side=i==0 ? "Left" : "Right";
                upperArm[i]=Joint("Arm"+side,spine,new Vector3(s*1.15f,1.12f,0));
                forearm[i]=Joint("Forearm"+side,upperArm[i],new Vector3(s*.51f,-.72f,0));
                hand[i]=Joint("Hand"+side,forearm[i],new Vector3(s*.19f,-.74f,.06f));
                thigh[i]=Joint("Thigh"+side,hips,new Vector3(s*.58f,0,0));
                shin[i]=Joint("Shin"+side,thigh[i],new Vector3(s*.34f,-.87f,.08f));
                foot[i]=Joint("Foot"+side,shin[i],new Vector3(s*.08f,-1.03f,-.08f));
            }
            foreach (var part in parts)
            {
                int i=part.localPosition.x<0 ? 0 : 1;
                Transform target;
                switch (part.name)
                {
                    case "Pelvic armor": case "Pelvic enamel": case "Hip joint": target=hips; break;
                    case "Helmet": case "Face guard": case "Visor": case "Helmet crest":
                    case "Helmet side fin": target=head; break;
                    case "Shoulder joint": case "Shoulder armor": case "Shoulder enamel":
                    case "Shoulder inlay": case "Shoulder crest": case "Upper arm armor": target=upperArm[i]; break;
                    case "Elbow": case "Elbow cap": case "Forearm armor": case "Forearm stripe": target=forearm[i]; break;
                    case "Wrist joint": case "Fist": case "Finger plate": case "Thumb plate": target=hand[i]; break;
                    case "Thigh armor": case "Thigh inset": target=thigh[i]; break;
                    case "Knee joint": case "Knee guard": case "Shin armor": case "Shin stripe": target=shin[i]; break;
                    case "Foot": case "Toe enamel": case "Sole": target=foot[i]; break;
                    default: target=spine; break;
                }
                part.SetParent(target,true);
            }
        }

        static void Curve(AnimationClip clip,string path,string property,float[] times,float[] values)
        {
            var curve=new AnimationCurve();
            for (int i=0;i<times.Length;i++) curve.AddKey(times[i],values[i]);
            for (int i=0;i<curve.length;i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve,i,AnimationUtility.TangentMode.ClampedAuto);
                AnimationUtility.SetKeyRightTangentMode(curve,i,AnimationUtility.TangentMode.ClampedAuto);
            }
            AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(path,typeof(Transform),property),curve);
        }

        static void Rotation(AnimationClip clip,string path,float[] times,Quaternion[] poses)
        {
            var x=new float[times.Length]; var y=new float[times.Length];
            var z=new float[times.Length]; var w=new float[times.Length];
            Quaternion previous=Quaternion.identity;
            for (int i=0;i<times.Length;i++)
            {
                var q=poses[i];
                if (i>0 && Quaternion.Dot(previous,q)<0) q=new Quaternion(-q.x,-q.y,-q.z,-q.w);
                previous=q; x[i]=q.x; y[i]=q.y; z[i]=q.z; w[i]=q.w;
            }
            Curve(clip,path,"m_LocalRotation.x",times,x); Curve(clip,path,"m_LocalRotation.y",times,y);
            Curve(clip,path,"m_LocalRotation.z",times,z); Curve(clip,path,"m_LocalRotation.w",times,w);
        }

        static AnimationClip Save(AnimationClip clip,bool loop)
        {
            clip.EnsureQuaternionContinuity();
            var settings=AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime=loop; settings.loopBlend=loop;
            AnimationUtility.SetAnimationClipSettings(clip,settings);
            string path=FolderPath+"/"+clip.name+".anim";
            var old=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (old==null) { AssetDatabase.CreateAsset(clip,path); return clip; }
            EditorUtility.CopySerialized(clip,old); Object.DestroyImmediate(clip);
            EditorUtility.SetDirty(old); return old;
        }

        static AnimationClip Walk()
        {
            const int samples=32;
            const float duration=1.12f;
            var clip=new AnimationClip {name="GrandOgre_Walk",frameRate=30};
            var times=new float[samples+1]; var bob=new float[samples+1];
            var hip=new Quaternion[samples+1]; var spine=new Quaternion[samples+1]; var head=new Quaternion[samples+1];
            for (int i=0;i<=samples;i++)
            {
                float t=2*Mathf.PI*i/samples;
                times[i]=duration*i/samples;
                bob[i]=2.35f-.045f*Mathf.Cos(2*t);
                hip[i]=Quaternion.Euler(0,7*Mathf.Cos(t),3*Mathf.Sin(t));
                spine[i]=Quaternion.Euler(5,-8*Mathf.Cos(t),-2*Mathf.Sin(t));
                head[i]=Quaternion.Euler(-3,2*Mathf.Cos(t),0);
            }
            string hips="Rig/Hips", body=hips+"/Spine";
            Curve(clip,hips,"m_LocalPosition.y",times,bob);
            Rotation(clip,hips,times,hip); Rotation(clip,body,times,spine); Rotation(clip,body+"/Head",times,head);
            for (int side=0;side<2;side++)
            {
                string s=side==0 ? "Left" : "Right";
                var thigh=new Quaternion[samples+1]; var shin=new Quaternion[samples+1]; var foot=new Quaternion[samples+1];
                var arm=new Quaternion[samples+1]; var forearm=new Quaternion[samples+1];
                for (int i=0;i<=samples;i++)
                {
                    float t=2*Mathf.PI*i/samples+side*Mathf.PI;
                    float a=-22*Mathf.Cos(t), k=5+26*Mathf.Max(0,-Mathf.Sin(t));
                    thigh[i]=Quaternion.Euler(a,0,0); shin[i]=Quaternion.Euler(k,0,0);
                    foot[i]=Quaternion.Euler(8-10*Mathf.Cos(t)-a-k,0,0);
                    arm[i]=Quaternion.Euler(18*Mathf.Cos(t),0,0);
                    forearm[i]=Quaternion.Euler(-7,0,0);
                }
                string leg=hips+"/Thigh"+s;
                Rotation(clip,leg,times,thigh); Rotation(clip,leg+"/Shin"+s,times,shin);
                Rotation(clip,leg+"/Shin"+s+"/Foot"+s,times,foot);
                Rotation(clip,body+"/Arm"+s,times,arm); Rotation(clip,body+"/Arm"+s+"/Forearm"+s,times,forearm);
            }
            return Save(clip,true);
        }

        static AnimationClip Charge()
        {
            var clip=new AnimationClip {name="GrandOgre_Charge",frameRate=30};
            float[] times={0,.20f,.36f,.51f,.66f,.81f,.96f,1.11f,1.28f,1.48f,1.75f};
            float[] lean={3,13,32,34,36,34,36,34,25,12,3};
            float[] height={2.35f,2.21f,2.27f,2.32f,2.23f,2.32f,2.23f,2.31f,2.20f,2.27f,2.35f};
            float[] forward={0,-.04f,.10f,.10f,.10f,.10f,.10f,.10f,.13f,.05f,0};
            float[] left={0,12,-35,20,-32,22,-32,18,-12,-5,0};
            float[] right={0,-10,20,-34,20,-34,20,-32,8,4,0};
            float[] lk={4,28,12,52,12,52,12,50,16,10,4};
            float[] rk={4,20,48,12,48,12,48,12,26,10,4};
            float[] leftArm={0,-25,26,-23,26,-23,26,-23,-30,-10,0};
            float[] rightArm={0,-25,-23,26,-23,26,-23,26,-30,-10,0};
            var hip=new Quaternion[times.Length]; var body=new Quaternion[times.Length]; var head=new Quaternion[times.Length];
            for (int i=0;i<times.Length;i++)
            {
                float twist=i>1 && i<8 ? (i%2==0 ? 6 : -6) : 0;
                hip[i]=Quaternion.Euler(0,twist*.55f,0);
                body[i]=Quaternion.Euler(lean[i],-twist,0);
                head[i]=Quaternion.Euler(-lean[i]*.55f,0,0);
            }
            string hips="Rig/Hips", spine=hips+"/Spine";
            Curve(clip,hips,"m_LocalPosition.y",times,height);
            Curve(clip,hips,"m_LocalPosition.z",times,forward);
            Rotation(clip,hips,times,hip); Rotation(clip,spine,times,body); Rotation(clip,spine+"/Head",times,head);
            for (int side=0;side<2;side++)
            {
                string s=side==0 ? "Left" : "Right";
                float[] a=side==0 ? left : right, k=side==0 ? lk : rk, swing=side==0 ? leftArm : rightArm;
                var thigh=new Quaternion[times.Length]; var shin=new Quaternion[times.Length]; var foot=new Quaternion[times.Length];
                var arm=new Quaternion[times.Length]; var forearm=new Quaternion[times.Length]; var hand=new Quaternion[times.Length];
                for (int i=0;i<times.Length;i++)
                {
                    thigh[i]=Quaternion.Euler(a[i],0,0); shin[i]=Quaternion.Euler(k[i],0,0);
                    foot[i]=Quaternion.Euler(-a[i]-k[i]+(i==8 ? 12 : 3),0,0);
                    arm[i]=Quaternion.Euler(swing[i],0,0);
                    forearm[i]=Quaternion.Euler(-12,0,0); hand[i]=Quaternion.identity;
                }
                string leg=hips+"/Thigh"+s, upper=spine+"/Arm"+s;
                Rotation(clip,leg,times,thigh); Rotation(clip,leg+"/Shin"+s,times,shin);
                Rotation(clip,leg+"/Shin"+s+"/Foot"+s,times,foot);
                Rotation(clip,upper,times,arm); Rotation(clip,upper+"/Forearm"+s,times,forearm);
                Rotation(clip,upper+"/Forearm"+s+"/Hand"+s,times,hand);
            }
            return Save(clip,false);
        }

        [MenuItem("Show Arena/Build Grand Ogre animations")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(FolderPath)) AssetDatabase.CreateFolder("Assets/GrandOgre","Animetion");
            var root=PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                Rig(root);
                var walk=Walk(); var charge=Charge();
                string path=FolderPath+"/GrandOgre.controller";
                var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
                if (controller==null) controller=AnimatorController.CreateAnimatorControllerAtPath(path);
                var machine=controller.layers[0].stateMachine;
                AnimatorState State(string name,AnimationClip clip)
                {
                    AnimatorState state=null;
                    foreach (var child in machine.states) if (child.state.name==name) state=child.state;
                    if (state==null) state=machine.AddState(name);
                    state.motion=clip; EditorUtility.SetDirty(state); return state;
                }
                machine.defaultState=State("Walk",walk);
                State("Charge",charge); EditorUtility.SetDirty(controller);
                var animator=root.GetComponent<Animator>();
                if (animator==null) animator=root.AddComponent<Animator>();
                animator.runtimeAnimatorController=controller; animator.applyRootMotion=false;
                PrefabUtility.SaveAsPrefabAsset(root,PrefabPath);
                AssetDatabase.SaveAssets();
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}

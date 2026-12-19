using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ShowArena.Editor
{
    public static class RunnerHitReactionBuilder
    {
        const string Folder="Assets/Stage&Character/Animetion";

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

        [MenuItem("Show Arena/Build Runner hit reaction")]
        public static void Build()
        {
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(Folder+"/Model_ArenaRunner_Run.controller");
            if (controller==null) throw new System.InvalidOperationException("Runner controller missing.");
            var clip=new AnimationClip {name="Model_ArenaRunner_HitReact",frameRate=30};
            float[] times={0,.05f,.12f,.20f,.32f,.48f,.62f,.78f};
            float[] height={.90f,.89f,.86f,.84f,.86f,.88f,.90f,.90f};
            float[] back={0,-.02f,-.05f,-.07f,-.05f,-.03f,-.01f,0};
            float[] lean={0,-18,-28,-23,-15,-5,2,0};
            float[] turn={0,7,12,10,6,2,0,0};
            float[] roll={0,-5,-8,-6,-3,1,0,0};
            string hips="Rig/Hips",spine=hips+"/Spine";
            Curve(clip,hips,"m_LocalPosition.y",times,height);
            Curve(clip,hips,"m_LocalPosition.z",times,back);
            var hip=new Quaternion[times.Length]; var body=new Quaternion[times.Length]; var head=new Quaternion[times.Length];
            for (int i=0;i<times.Length;i++)
            {
                hip[i]=Quaternion.Euler(0,turn[i]*.25f,roll[i]*.25f);
                body[i]=Quaternion.Euler(lean[i],turn[i],roll[i]);
                head[i]=Quaternion.Euler(lean[i]*.30f,-turn[i]*.5f,-roll[i]*.4f);
            }
            Rotation(clip,hips,times,hip); Rotation(clip,spine,times,body); Rotation(clip,spine+"/Head",times,head);
            for (int side=0;side<2;side++)
            {
                float s=side==0 ? -1 : 1;
                string suffix=side==0 ? "Left" : "Right";
                var arm=new Quaternion[times.Length]; var fore=new Quaternion[times.Length];
                var thigh=new Quaternion[times.Length]; var shin=new Quaternion[times.Length]; var foot=new Quaternion[times.Length];
                float[] spread={0,12,26,22,13,5,0,0};
                float[] bend={0,-10,-18,-16,-10,-4,0,0};
                float[] step=side==1 ? new float[]{0,3,12,19,14,5,0,0} : new float[]{0,-3,-8,-12,-9,-3,0,0};
                float[] knee={0,6,14,22,16,7,2,0};
                for (int i=0;i<times.Length;i++)
                {
                    arm[i]=Quaternion.Euler(-spread[i]*.55f,0,s*spread[i]);
                    fore[i]=Quaternion.Euler(bend[i],0,0);
                    thigh[i]=Quaternion.Euler(step[i],0,0);
                    shin[i]=Quaternion.Euler(knee[i],0,0);
                    foot[i]=Quaternion.Euler(-step[i]-knee[i],0,0);
                }
                string upper=spine+"/Arm"+suffix,leg=hips+"/Thigh"+suffix;
                Rotation(clip,upper,times,arm); Rotation(clip,upper+"/Forearm"+suffix,times,fore);
                Rotation(clip,leg,times,thigh); Rotation(clip,leg+"/Shin"+suffix,times,shin);
                Rotation(clip,leg+"/Shin"+suffix+"/Foot"+suffix,times,foot);
            }
            clip.EnsureQuaternionContinuity();
            var settings=AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime=false; settings.loopBlend=false;
            AnimationUtility.SetAnimationClipSettings(clip,settings);
            string path=Folder+"/Model_ArenaRunner_HitReact.anim";
            var saved=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (saved==null) { AssetDatabase.CreateAsset(clip,path); saved=clip; }
            else { EditorUtility.CopySerialized(clip,saved); Object.DestroyImmediate(clip); EditorUtility.SetDirty(saved); }
            var machine=controller.layers[0].stateMachine;
            AnimatorState state=null;
            foreach (var child in machine.states) if (child.state.name=="HitReact") state=child.state;
            if (state==null) state=machine.AddState("HitReact");
            state.motion=saved; EditorUtility.SetDirty(state); EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
        }
    }
}

using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GrandOgre.Editor
{
    public static class GrandOgreSlamBuilder
    {
        const string Folder="Assets/GrandOgre/Animetion";
        const string Hips="Rig/Hips";
        const string Spine=Hips+"/Spine";

        static void Curve(AnimationClip clip,string path,string property,float[] times,float[] values)
        {
            var curve=new AnimationCurve();
            for (int i=0;i<times.Length;i++)
            {
                curve.AddKey(times[i],values[i]);
                // Keep the raised pose stable in Unity's quaternion interpolation.
                if (i+1<times.Length && Mathf.Abs(times[i]-.68f)<.001f && Mathf.Abs(times[i+1]-1.18f)<.001f)
                    for (int j=1;j<12;j++)
                        curve.AddKey(Mathf.Lerp(times[i],times[i+1],j/12f),values[i]);
            }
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

        [MenuItem("Show Arena/Build Grand Ogre ground slam")]
        public static void Build()
        {
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(Folder+"/GrandOgre.controller");
            if (controller==null) throw new System.InvalidOperationException("Grand Ogre controller missing.");
            var clip=new AnimationClip {name="GrandOgre_GroundSlam",frameRate=30};
            float[] times={0,.24f,.60f,.68f,1.18f,1.29f,1.47f,1.60f,1.88f,2.40f};
            float[] lean={3,0,-12,-12,-12,36,82,82,30,3};
            float[] height={2.35f,2.30f,2.35f,2.35f,2.35f,1.90f,1.15f,1.15f,1.75f,2.35f};
            float[] forward={0,-.06f,0,0,0,.02f,-.15f,-.15f,-.10f,0};
            float[] thigh={0,-8,0,0,0,-28,-64,-64,-35,0};
            float[] knee={0,18,0,0,0,60,128,128,70,0};
            Curve(clip,Hips,"m_LocalPosition.y",times,height);
            Curve(clip,Hips,"m_LocalPosition.z",times,forward);
            var hipPose=new Quaternion[times.Length]; var body=new Quaternion[times.Length]; var head=new Quaternion[times.Length];
            for (int i=0;i<times.Length;i++)
            {
                hipPose[i]=Quaternion.identity;
                body[i]=Quaternion.Euler(lean[i],0,0);
                head[i]=Quaternion.Euler(-lean[i]*.60f,0,0);
            }
            Rotation(clip,Hips,times,hipPose); Rotation(clip,Spine,times,body); Rotation(clip,Spine+"/Head",times,head);
            for (int side=0;side<2;side++)
            {
                float s=side==0 ? -1 : 1;
                string suffix=side==0 ? "Left" : "Right";
                var leg=new Quaternion[times.Length]; var shin=new Quaternion[times.Length]; var foot=new Quaternion[times.Length];
                var arm=new Quaternion[times.Length]; var fore=new Quaternion[times.Length]; var hand=new Quaternion[times.Length];
                Vector3 upperRest=new Vector3(s*.51f,-.72f,0), foreRest=new Vector3(s*.19f,-.74f,.06f);
                for (int i=0;i<times.Length;i++)
                {
                    leg[i]=Quaternion.Euler(thigh[i],0,0); shin[i]=Quaternion.Euler(knee[i],0,0);
                    foot[i]=Quaternion.Euler(-thigh[i]-knee[i],0,0);
                    if (i==0 || i==times.Length-1)
                    {
                        arm[i]=Quaternion.identity; fore[i]=Quaternion.Euler(-12,0,0); hand[i]=Quaternion.identity;
                        continue;
                    }
                    Vector3 upperDir, foreDir;
                    if (i==1 || i==8)
                    {
                        upperDir=new Vector3(s*.25f,.02f,.94f);
                        foreDir=new Vector3(s*.05f,.44f,.72f);
                    }
                    else if (i>=2 && i<=4)
                    {
                        // Identical poses across the anticipation hold.
                        upperDir=new Vector3(s*.22f,1,.20f);
                        foreDir=new Vector3(s*.12f,.94f,-.32f);
                    }
                    else if (i==5)
                    {
                        upperDir=new Vector3(s*.17f,-.12f,1);
                        foreDir=new Vector3(s*.06f,-.48f,.85f);
                    }
                    else
                    {
                        upperDir=new Vector3(s*.16f,-1,1.4f);
                        foreDir=new Vector3(s*.06f,-1,1.2f);
                    }
                    var inverseBody=Quaternion.Inverse(body[i]);
                    arm[i]=Quaternion.FromToRotation(upperRest,inverseBody*upperDir);
                    fore[i]=Quaternion.FromToRotation(foreRest,Quaternion.Inverse(arm[i])*inverseBody*foreDir);
                    hand[i]=Quaternion.Euler(i>=2 && i<=4 ? -8 : 0,0,0);
                }
                string thighPath=Hips+"/Thigh"+suffix, armPath=Spine+"/Arm"+suffix;
                Rotation(clip,thighPath,times,leg); Rotation(clip,thighPath+"/Shin"+suffix,times,shin);
                Rotation(clip,thighPath+"/Shin"+suffix+"/Foot"+suffix,times,foot);
                Rotation(clip,armPath,times,arm); Rotation(clip,armPath+"/Forearm"+suffix,times,fore);
                Rotation(clip,armPath+"/Forearm"+suffix+"/Hand"+suffix,times,hand);
            }
            clip.EnsureQuaternionContinuity();
            var settings=AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime=false; settings.loopBlend=false;
            AnimationUtility.SetAnimationClipSettings(clip,settings);
            string path=Folder+"/GrandOgre_GroundSlam.anim";
            var saved=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (saved==null) { AssetDatabase.CreateAsset(clip,path); saved=clip; }
            else { EditorUtility.CopySerialized(clip,saved); Object.DestroyImmediate(clip); EditorUtility.SetDirty(saved); }
            var machine=controller.layers[0].stateMachine;
            AnimatorState state=null;
            foreach (var child in machine.states) if (child.state.name=="GroundSlam") state=child.state;
            if (state==null) state=machine.AddState("GroundSlam");
            state.motion=saved; EditorUtility.SetDirty(state); EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
        }
    }
}

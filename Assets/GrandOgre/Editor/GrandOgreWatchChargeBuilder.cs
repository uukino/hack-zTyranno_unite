using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Object = UnityEngine.Object;

namespace GrandOgre.Editor
{
    public static class GrandOgreWatchChargeBuilder
    {
        const string Folder="Assets/GrandOgre/Animetion";
        const string Source=Folder+"/GrandOgre_Charge.anim";
        const string Destination=Folder+"/GrandOgre_Charge_Watch.anim";
        const string Arm="Rig/Hips/Spine/ArmRight";

        static void Rotation(AnimationClip clip,string path,float[] times,Quaternion[] poses)
        {
            var curves=new[] {new AnimationCurve(),new AnimationCurve(),new AnimationCurve(),new AnimationCurve()};
            Quaternion previous=Quaternion.identity;
            for (int i=0;i<times.Length;i++)
            {
                var q=poses[i];
                if (i>0 && Quaternion.Dot(previous,q)<0) q=new Quaternion(-q.x,-q.y,-q.z,-q.w);
                previous=q;
                curves[0].AddKey(times[i],q.x); curves[1].AddKey(times[i],q.y);
                curves[2].AddKey(times[i],q.z); curves[3].AddKey(times[i],q.w);
            }
            string[] properties={"m_LocalRotation.x","m_LocalRotation.y","m_LocalRotation.z","m_LocalRotation.w"};
            for (int c=0;c<4;c++)
            {
                for (int i=0;i<curves[c].length;i++)
                {
                    AnimationUtility.SetKeyLeftTangentMode(curves[c],i,AnimationUtility.TangentMode.ClampedAuto);
                    AnimationUtility.SetKeyRightTangentMode(curves[c],i,AnimationUtility.TangentMode.ClampedAuto);
                }
                AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(path,typeof(Transform),properties[c]),curves[c]);
            }
        }

        [MenuItem("Show Arena/Build Grand Ogre watch charge")]
        public static void Build()
        {
            var source=AssetDatabase.LoadAssetAtPath<AnimationClip>(Source);
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(Folder+"/GrandOgre.controller");
            if (source==null || controller==null) throw new System.InvalidOperationException("Grand Ogre charge assets are missing.");
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(Destination);
            var temp=Object.Instantiate(source);
            temp.name="GrandOgre_Charge_Watch";
            // Retain every curve outside the right arm hierarchy.
            foreach (var binding in AnimationUtility.GetCurveBindings(temp))
                if (binding.path==Arm || binding.path.StartsWith(Arm+"/"))
                    AnimationUtility.SetEditorCurve(temp,binding,null);

            float[] times={0,.20f,.36f,.51f,.66f,.81f,.96f,1.11f,1.28f,1.48f,1.75f};
            var upper=new Quaternion[times.Length]; var fore=new Quaternion[times.Length]; var hand=new Quaternion[times.Length];
            Vector3 upperRest=new Vector3(.51f,-.72f,0);
            Vector3 foreRest=new Vector3(.19f,-.74f,.06f);
            for (int i=0;i<times.Length;i++)
            {
                if (i==0 || i==times.Length-1)
                {
                    upper[i]=Quaternion.identity; fore[i]=Quaternion.Euler(-12,0,0); hand[i]=Quaternion.identity;
                }
                else if (i==1 || i==8 || i==9)
                {
                    float blend=i==9 ? .30f : .60f;
                    var a=Quaternion.FromToRotation(upperRest,new Vector3(.40f,-.30f,.76f));
                    var b=Quaternion.FromToRotation(foreRest,Quaternion.Inverse(a)*new Vector3(-.40f,.57f,.18f));
                    upper[i]=Quaternion.Slerp(Quaternion.identity,a,blend);
                    fore[i]=Quaternion.Slerp(Quaternion.Euler(-12,0,0),b,blend);
                    hand[i]=Quaternion.Euler(-8*blend,0,0);
                }
                else
                {
                    float bob=(i%2==0 ? 1 : -1)*.025f;
                    upper[i]=Quaternion.FromToRotation(upperRest,new Vector3(.40f,-.30f+bob,.76f));
                    fore[i]=Quaternion.FromToRotation(foreRest,Quaternion.Inverse(upper[i])*new Vector3(-.40f,.57f+bob,.18f));
                    hand[i]=Quaternion.Euler(-12,0,0);
                }
            }
            Rotation(temp,Arm,times,upper);
            Rotation(temp,Arm+"/ForearmRight",times,fore);
            Rotation(temp,Arm+"/ForearmRight/HandRight",times,hand);
            temp.EnsureQuaternionContinuity();
            if (clip==null) { AssetDatabase.CreateAsset(temp,Destination); clip=temp; }
            else { EditorUtility.CopySerialized(temp,clip); Object.DestroyImmediate(temp); EditorUtility.SetDirty(clip); }
            var machine=controller.layers[0].stateMachine;
            AnimatorState state=null;
            foreach (var child in machine.states) if (child.state.name=="ChargeWatch") state=child.state;
            if (state==null) state=machine.AddState("ChargeWatch");
            state.motion=clip;
            EditorUtility.SetDirty(state); EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
        }
    }
}

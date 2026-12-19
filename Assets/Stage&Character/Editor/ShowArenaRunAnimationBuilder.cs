using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ShowArena.Editor
{
    public static class ShowArenaRunAnimationBuilder
    {
        const string BasePath = "Assets/ShowArena";
        const string AnimationPath = BasePath + "/Animetion";
        const string PrefabPath = BasePath + "/Generated/Prefabs/";

        static Transform Joint(string name, Transform parent, Vector3 position)
        {
            var joint = new GameObject(name).transform;
            joint.SetParent(parent, false);
            joint.localPosition = position;
            return joint;
        }

        static void Attach(Transform part, Transform joint)
        {
            // Keep the original model's shape and pose when introducing pivots.
            part.SetParent(joint, true);
        }

        static void Rig(GameObject root, bool hero)
        {
            if (root.transform.Find("Rig") != null) return;
            var parts = new List<Transform>();
            foreach (Transform child in root.transform) parts.Add(child);

            var rig = Joint("Rig", root.transform, Vector3.zero);
            var hips = Joint("Hips", rig, new Vector3(0,.90f,0));
            var spine = Joint("Spine", hips, new Vector3(0,.09f,0));
            var head = Joint("Head", spine, new Vector3(0,.60f,0));
            Transform[] thighs = new Transform[2], shins = new Transform[2], feet = new Transform[2];
            Transform[] arms = new Transform[2], forearms = new Transform[2];
            for (int i=0;i<2;i++)
            {
                float side = i == 0 ? -1 : 1;
                string suffix = i == 0 ? "Left" : "Right";
                thighs[i] = Joint("Thigh"+suffix, hips, new Vector3(side*.20f,0,0));
                shins[i] = Joint("Shin"+suffix, thighs[i], new Vector3(side*.028f,-.37f,side*.045f));
                feet[i] = Joint("Foot"+suffix, shins[i], new Vector3(side*.012f,-.36f,-side*.045f));
                arms[i] = Joint("Arm"+suffix, spine, new Vector3(side*.39f,.43f,0));
                forearms[i] = Joint("Forearm"+suffix, arms[i], new Vector3(side*.15f,-.26f,-.015f));
            }
            Transform scarf = hero ? Joint("Scarf",spine,new Vector3(0,.59f,-.12f)) : null;
            foreach (var part in parts)
            {
                int side = part.localPosition.x < 0 ? 0 : 1;
                string name = part.name;
                switch (name)
                {
                    case "Trouser": Attach(part,thighs[side]); break;
                    case "Knee":
                    case "Boot shaft": Attach(part,shins[side]); break;
                    case "Shoe":
                    case "Sole": Attach(part,feet[side]); break;
                    case "Shoulder":
                    case "Sleeve": Attach(part,arms[side]); break;
                    case "Cuff":
                    case "Glove": Attach(part,forearms[side]); break;
                    case "Hips":
                    case "Belt":
                    case "Buckle": Attach(part,hips); break;
                    case "Face":
                    case "Hair cap":
                    case "Hair tuft":
                    case "Eye":
                    case "Ear":
                    case "Helmet":
                    case "Visor":
                    case "Visor glint":
                    case "Helmet rim": Attach(part,head); break;
                    case "Scarf tail":
                        Attach(part,scarf); break;
                    default: Attach(part,spine); break;
                }
            }
        }

        const int Samples = 24;
        static void Rotation(AnimationClip clip, string path, float duration,
            System.Func<float,Quaternion> pose)
        {
            var curves = new[] { new AnimationCurve(), new AnimationCurve(), new AnimationCurve(), new AnimationCurve() };
            Quaternion previous = Quaternion.identity;
            for (int i=0;i<=Samples;i++)
            {
                float phase = i == Samples ? 0 : 2*Mathf.PI*i/Samples;
                Quaternion q = pose(phase);
                if (i > 0 && Quaternion.Dot(previous,q) < 0)
                    q = new Quaternion(-q.x,-q.y,-q.z,-q.w);
                previous = q;
                float time = duration*i/Samples;
                curves[0].AddKey(time,q.x); curves[1].AddKey(time,q.y);
                curves[2].AddKey(time,q.z); curves[3].AddKey(time,q.w);
            }
            string[] properties = { "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w" };
            for (int i=0;i<4;i++)
            {
                for (int k=0;k<curves[i].length;k++)
                    AnimationUtility.SetKeyLeftTangentMode(curves[i],k,AnimationUtility.TangentMode.ClampedAuto);
                for (int k=0;k<curves[i].length;k++)
                    AnimationUtility.SetKeyRightTangentMode(curves[i],k,AnimationUtility.TangentMode.ClampedAuto);
                AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(path,typeof(Transform),properties[i]),curves[i]);
            }
        }

        static AnimationClip Clip(string name, bool hero)
        {
            float duration = hero ? .72f : .80f;
            var clip = new AnimationClip { name = name, frameRate = 30 };
            string hips = "Rig/Hips", spine = hips+"/Spine";
            var bob = new AnimationCurve();
            for (int i=0;i<=Samples;i++)
            {
                float t = 2*Mathf.PI*i/Samples;
                bob.AddKey(duration*i/Samples,.90f - .035f*Mathf.Cos(2*t));
            }
            for (int i=0;i<bob.length;i++)
                AnimationUtility.SetKeyLeftTangentMode(bob,i,AnimationUtility.TangentMode.ClampedAuto);
            for (int i=0;i<bob.length;i++)
                AnimationUtility.SetKeyRightTangentMode(bob,i,AnimationUtility.TangentMode.ClampedAuto);
            AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(hips,typeof(Transform),"m_LocalPosition.y"),bob);
            Rotation(clip,hips,duration,t => Quaternion.Euler(0,7*Mathf.Cos(t),3*Mathf.Sin(t)));
            Rotation(clip,spine,duration,t => Quaternion.Euler(hero ? 11 : 8,-10*Mathf.Cos(t),-3*Mathf.Sin(t)));
            Rotation(clip,spine+"/Head",duration,t => Quaternion.Euler(-6,3*Mathf.Cos(t),0));
            for (int i=0;i<2;i++)
            {
                string side = i == 0 ? "Left" : "Right";
                float offset = i*Mathf.PI;
                float sign = i == 0 ? -1 : 1;
                float Thigh(float t) => -40*Mathf.Cos(t+offset);
                float Knee(float t) => 12 + 54*Mathf.Max(0,-Mathf.Sin(t+offset));
                Rotation(clip,hips+"/Thigh"+side,duration,t => Quaternion.Euler(Thigh(t),0,0));
                Rotation(clip,hips+"/Thigh"+side+"/Shin"+side,duration,t => Quaternion.Euler(Knee(t),0,0));
                Rotation(clip,hips+"/Thigh"+side+"/Shin"+side+"/Foot"+side,duration,
                    t => Quaternion.Euler(10-16*Mathf.Cos(t+offset)-Thigh(t)-Knee(t),0,0));
                Rotation(clip,spine+"/Arm"+side,duration,
                    t => Quaternion.Euler(34*Mathf.Cos(t+offset)-5,0,sign*7));
                Rotation(clip,spine+"/Arm"+side+"/Forearm"+side,duration,
                    t => Quaternion.Euler(-65-8*Mathf.Sin(t+offset),0,0));
            }
            if (hero)
                Rotation(clip,spine+"/Scarf",duration,t => Quaternion.Euler(8*Mathf.Sin(2*t),5*Mathf.Sin(t),0));
            clip.EnsureQuaternionContinuity();
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            settings.loopBlend = true;
            AnimationUtility.SetAnimationClipSettings(clip,settings);
            string path = AnimationPath+"/"+name+".anim";
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (existing == null) AssetDatabase.CreateAsset(clip,path);
            else
            {
                EditorUtility.CopySerialized(clip,existing);
                Object.DestroyImmediate(clip);
                clip = existing;
                EditorUtility.SetDirty(clip);
            }
            return clip;
        }

        static void BuildModel(string model, bool hero)
        {
            string path = PrefabPath+model+".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Rig(root,hero);
                var clip = Clip(model+"_Run",hero);
                string controllerPath = AnimationPath+"/"+model+"_Run.controller";
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (controller == null)
                    controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
                var machine = controller.layers[0].stateMachine;
                AnimatorState state = null;
                foreach (var child in machine.states)
                    if (child.state.name == "Run") state = child.state;
                if (state == null) state = machine.AddState("Run");
                state.motion = clip;
                machine.defaultState = state;
                EditorUtility.SetDirty(controller);
                var animator = root.GetComponent<Animator>();
                if (animator == null) animator = root.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static AnimationClip SprintClip(string name, bool hero)
        {
            float duration = hero ? .52f : .58f;
            var clip = new AnimationClip { name = name, frameRate = 30 };
            string hips = "Rig/Hips", spine = hips+"/Spine";
            var bob = new AnimationCurve();
            for (int i=0;i<=Samples;i++)
            {
                float t = 2*Mathf.PI*i/Samples;
                bob.AddKey(duration*i/Samples,.90f - .055f*Mathf.Cos(2*t));
            }
            for (int i=0;i<bob.length;i++)
                AnimationUtility.SetKeyLeftTangentMode(bob,i,AnimationUtility.TangentMode.ClampedAuto);
            for (int i=0;i<bob.length;i++)
                AnimationUtility.SetKeyRightTangentMode(bob,i,AnimationUtility.TangentMode.ClampedAuto);
            AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(hips,typeof(Transform),"m_LocalPosition.y"),bob);
            Rotation(clip,hips,duration,t => Quaternion.Euler(0,10*Mathf.Cos(t),5*Mathf.Sin(t)));
            Rotation(clip,spine,duration,t => Quaternion.Euler(hero ? 26 : 23,-16*Mathf.Cos(t),-5*Mathf.Sin(t)));
            Rotation(clip,spine+"/Head",duration,t => Quaternion.Euler(-15,5*Mathf.Cos(t),0));
            for (int i=0;i<2;i++)
            {
                string side = i == 0 ? "Left" : "Right";
                float offset = i*Mathf.PI;
                float sign = i == 0 ? -1 : 1;
                float Thigh(float t) => -5 - 58*Mathf.Cos(t+offset);
                float Knee(float t) => 13 + 83*Mathf.Max(0,-Mathf.Sin(t+offset));
                Rotation(clip,hips+"/Thigh"+side,duration,t => Quaternion.Euler(Thigh(t),0,0));
                Rotation(clip,hips+"/Thigh"+side+"/Shin"+side,duration,t => Quaternion.Euler(Knee(t),0,0));
                Rotation(clip,hips+"/Thigh"+side+"/Shin"+side+"/Foot"+side,duration,
                    t => Quaternion.Euler(13-24*Mathf.Cos(t+offset)-Thigh(t)-Knee(t),0,0));
                Rotation(clip,spine+"/Arm"+side,duration,
                    t => Quaternion.Euler(55*Mathf.Cos(t+offset)-10,0,sign*9));
                Rotation(clip,spine+"/Arm"+side+"/Forearm"+side,duration,
                    t => Quaternion.Euler(-88-10*Mathf.Sin(t+offset),0,0));
            }
            if (hero)
                Rotation(clip,spine+"/Scarf",duration,
                    t => Quaternion.Euler(14*Mathf.Sin(2*t),8*Mathf.Sin(t),0));
            clip.EnsureQuaternionContinuity();
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            settings.loopBlend = true;
            AnimationUtility.SetAnimationClipSettings(clip,settings);
            string path = AnimationPath+"/"+name+".anim";
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (existing == null) AssetDatabase.CreateAsset(clip,path);
            else
            {
                EditorUtility.CopySerialized(clip,existing);
                Object.DestroyImmediate(clip);
                clip = existing;
                EditorUtility.SetDirty(clip);
            }
            return clip;
        }

        static void AddSprint(string model, bool hero)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(
                AnimationPath+"/"+model+"_Run.controller");
            if (controller == null)
                throw new System.InvalidOperationException("Run controller not found for "+model);
            var clip = SprintClip(model+"_Sprint",hero);
            var machine = controller.layers[0].stateMachine;
            AnimatorState state = null;
            foreach (var child in machine.states)
                if (child.state.name == "Sprint") state = child.state;
            if (state == null) state = machine.AddState("Sprint");
            state.motion = clip;
            EditorUtility.SetDirty(state);
            EditorUtility.SetDirty(controller);
        }

        [MenuItem("Show Arena/Build sprint animations")]
        public static void BuildSprint()
        {
            AddSprint("Model_ArenaGuard",false);
            AddSprint("Model_ArenaRunner",true);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Show Arena/Build run animations")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(AnimationPath))
                AssetDatabase.CreateFolder(BasePath,"Animetion");
            BuildModel("Model_ArenaGuard",false);
            BuildModel("Model_ArenaRunner",true);
            BuildSprint();
            AssetDatabase.SaveAssets();
        }
    }
}

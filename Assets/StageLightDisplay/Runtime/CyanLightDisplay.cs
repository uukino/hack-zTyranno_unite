using System;
using UnityEngine;

namespace StageLightDisplay
{
    public sealed class CyanLightDisplay : MonoBehaviour
    {
        [Serializable]
        public sealed class Piece
        {
            public Transform target;
            public Vector3 origin;
            public Vector3 travel;
            public Vector3 size;
            public Quaternion rotation=Quaternion.identity;
            public float delay;
            public float life=1;
            public float spin;
            public bool ring;
            public bool drifting;
            public Renderer renderer;
        }

        public Piece[] pieces;
        // Duration of the original rise and fade, excluding the hold.
        public float duration=1.25f;
        [Min(0)] public float peakTime=.32f;
        [Min(0)] public float holdDuration=2f;
        float elapsed;
        MaterialPropertyBlock block;

        void OnEnable()
        {
            elapsed=0;
            if (block==null) block=new MaterialPropertyBlock();
            Apply(0);
        }

        void Update()
        {
            elapsed+=Time.deltaTime;
            float peak=Mathf.Clamp(peakTime,0,duration);
            float hold=Mathf.Max(0,holdDuration);
            float held=Mathf.Clamp(elapsed-peak,0,hold);
            Apply(elapsed-held);
            if (elapsed>=duration+hold) gameObject.SetActive(false);
        }

        void Apply(float time)
        {
            if (pieces==null) return;
            float held=Mathf.Clamp(elapsed-Mathf.Clamp(peakTime,0,duration),0,Mathf.Max(0,holdDuration));
            for (int i=0;i<pieces.Length;i++)
            {
                var p=pieces[i];
                if (p==null || p.target==null) continue;
                float t=(time-p.delay)/Mathf.Max(.01f,p.life);
                bool visible=t>=0 && t<1;
                p.target.gameObject.SetActive(visible);
                if (!visible) continue;
                float ease=1-Mathf.Pow(1-t,3);
                float scale=p.ring ? Mathf.Lerp(.30f,1.55f,ease) :
                    Mathf.Sin(Mathf.PI*Mathf.Pow(t,.48f));
                Vector3 position=p.origin+p.travel*ease;
                Quaternion rotation=p.rotation*Quaternion.Euler(0,p.spin*t+(p.ring ? held*24f : 0),0);
                if (p.drifting && held>0)
                {
                    float phase=i*2.39996f;
                    float angle=held*(35+12*Mathf.Sin(phase));
                    var orbit=Quaternion.Euler(0,angle,0);
                    position=orbit*position;
                    position.y+=.22f*(Mathf.Sin(held*3.5f+phase)-Mathf.Sin(phase));
                    rotation=orbit*rotation;
                    scale*=1+.07f*(Mathf.Sin(held*4+phase)-Mathf.Sin(phase));
                }
                p.target.localPosition=position;
                p.target.localRotation=rotation;
                p.target.localScale=p.size*Mathf.Max(.001f,scale);
                if (p.renderer!=null && p.renderer.sharedMaterial!=null)
                {
                    Color tint=p.renderer.sharedMaterial.GetColor("_BaseColor");
                    tint.a*=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.35f,1,t));
                    p.renderer.GetPropertyBlock(block);
                    block.SetColor("_BaseColor",tint);
                    p.renderer.SetPropertyBlock(block);
                }
            }
        }
    }
}

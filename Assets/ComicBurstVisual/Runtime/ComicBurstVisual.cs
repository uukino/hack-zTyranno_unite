using System;
using UnityEngine;

namespace ComicBurstVisuals
{
    public sealed class ComicBurstVisual : MonoBehaviour
    {
        public enum Kind { Core, Puff, Ray, Ring, Spark }

        [Serializable]
        public sealed class Piece
        {
            public Transform target;
            public Kind kind;
            public Vector3 origin;
            public Vector3 travel;
            public Vector3 size;
            public Quaternion rotation = Quaternion.identity;
            public float delay;
            public float life = 1;
            public float spin;
        }

        public Piece[] pieces;
        public float duration = 1.3f;
        public bool deactivateWhenFinished = true;
        float elapsed;

        void OnEnable()
        {
            elapsed = 0;
            Apply(0);
        }

        void Update()
        {
            elapsed += Time.deltaTime;
            Apply(elapsed);
            if (elapsed >= duration && deactivateWhenFinished) gameObject.SetActive(false);
        }

        void Apply(float time)
        {
            if (pieces == null) return;
            foreach (var p in pieces)
            {
                if (p == null || p.target == null) continue;
                float raw = (time-p.delay)/Mathf.Max(.01f,p.life);
                bool visible = raw >= 0 && raw < 1;
                p.target.gameObject.SetActive(visible);
                if (!visible) continue;
                float t = Mathf.Clamp01(raw);
                float outwards = 1-(1-t)*(1-t)*(1-t);
                float envelope;
                switch (p.kind)
                {
                    case Kind.Puff:
                        envelope = Mathf.SmoothStep(.18f,1f,Mathf.Clamp01(t*5)) * (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.38f,1,t)));
                        break;
                    case Kind.Ring:
                        envelope = Mathf.Lerp(.11f,0.9f,outwards);
                        break;
                    case Kind.Ray:
                        envelope = Mathf.Sin(Mathf.PI*Mathf.Pow(t,.55f));
                        break;
                    default:
                        envelope = Mathf.Sin(Mathf.PI*Mathf.Pow(t,.45f));
                        break;
                }
                p.target.localPosition = p.origin + p.travel*outwards;
                p.target.localRotation = p.rotation * Quaternion.Euler(0,0,p.spin*t);
                p.target.localScale = p.size * Mathf.Max(.001f,envelope);
            }
        }
    }
}

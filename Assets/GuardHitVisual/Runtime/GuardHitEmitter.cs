using UnityEngine;

namespace ShowArena
{
    // Call when the Guard's contact is confirmed by the game.
    public sealed class GuardHitEmitter : MonoBehaviour
    {
        [SerializeField] private GuardHitVisual hitVisual;

        public void OnHitConfirmed(Vector3 worldPoint, Vector3 surfaceNormal)
        {
            GuardHitVisual.Spawn(hitVisual, worldPoint, surfaceNormal);
        }
    }
}

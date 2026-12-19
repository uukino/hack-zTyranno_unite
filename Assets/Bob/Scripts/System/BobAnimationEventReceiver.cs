using UnityEngine;

public class BobAnimationEventReceiver : MonoBehaviour
{
    [SerializeField] private BobSpecialAttack specialAttack;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public void ShowEffect()
    {
        specialAttack.ShowEffect();
    }

    public void SetActiveCollision()
    {
        specialAttack.SetActiveCollision(true);
    }

    public void SetInactiveCollision()
    {
        specialAttack.SetActiveCollision(false);
    }
}

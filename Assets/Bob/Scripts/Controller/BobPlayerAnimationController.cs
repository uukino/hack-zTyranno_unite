using UnityEngine;

public class BobPlayerAnimationController : MonoBehaviour
{
    [SerializeField] private Animator animator;
    private bool isRunning = false;

    public void SetRunning(bool running)
    {
        isRunning = running;
        animator.SetBool("IsRunning", isRunning);
    }

    public void SetAttacking(bool attacking)
    {
        if (attacking) animator.SetTrigger("Attack");
    }
}

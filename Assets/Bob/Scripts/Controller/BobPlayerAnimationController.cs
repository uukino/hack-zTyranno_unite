using UnityEngine;

public class BobPlayerAnimationController : MonoBehaviour
{
    [SerializeField] private Animator animator;
    private bool isRunning = false;
    private float originalAnimatorSpeed = 1f;

    void Awake()
    {
        if (animator != null) originalAnimatorSpeed = animator.speed;
    }

    public void SetHitStop(bool stopped)
    {
        if (animator != null) animator.speed = stopped ? 0f : originalAnimatorSpeed;
    }

    public void SetRunning(bool running)
    {
        isRunning = running;
        animator.SetBool("IsRunning", isRunning);
    }

    public void SetAttacking(bool attacking)
    {
        if (attacking) animator.SetTrigger("Attack");
    }

    public void SetLauncherShot()
    {
        if (animator != null) animator.SetTrigger("ShotLauncher");
    }

    public void SetSpecialAttack()
    {
        if (animator != null) animator.SetTrigger("Special");
    }
}

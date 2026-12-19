using UnityEngine;

public class BobPlayerAnimationController : MonoBehaviour
{
    [SerializeField] private Animator animator;
    private bool isRunning = false;
    private float originalAnimatorSpeed = 1f;
    private AudioSource footsteps;
    private AudioSource actionAudio;
    private AudioClip actionSwoosh;

    void Awake()
    {
        if (animator != null) originalAnimatorSpeed = animator.speed;
        footsteps = gameObject.AddComponent<AudioSource>();
        footsteps.playOnAwake = false;
        footsteps.loop = true;
        footsteps.spatialBlend = 0.5f;
        footsteps.volume = 0.35f;
        footsteps.clip = Resources.Load<AudioClip>("GameAudio/RunnerFootsteps");

        actionAudio = gameObject.AddComponent<AudioSource>();
        actionAudio.playOnAwake = false;
        actionAudio.spatialBlend = 0.5f;
        actionAudio.volume = 0.55f;
        actionSwoosh = Resources.Load<AudioClip>("GameAudio/ActionSwoosh");
    }

    public void SetHitStop(bool stopped)
    {
        if (animator != null) animator.speed = stopped ? 0f : originalAnimatorSpeed;
        if (footsteps == null) return;
        if (stopped) footsteps.Pause();
        else if (isRunning && footsteps.clip != null) footsteps.UnPause();
    }

    public void SetRunning(bool running)
    {
        if (running != isRunning && footsteps != null)
        {
            if (running && footsteps.clip != null) footsteps.Play();
            else footsteps.Stop();
        }
        isRunning = running;
        animator.SetBool("IsRunning", isRunning);
    }

    public void SetAttacking(bool attacking)
    {
        if (!attacking) return;
        animator.SetTrigger("Attack");
        if (actionAudio != null && actionSwoosh != null)
            actionAudio.PlayOneShot(actionSwoosh);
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

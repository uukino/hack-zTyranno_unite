using System;
using UnityEngine;
using R3;
using Cysharp.Threading.Tasks;

public class BobEnemyController : MonoBehaviour
{
    [NonSerialized] public Transform target;
    [SerializeField] private float moveSpeed;
    [SerializeField] private float invincibleTime = 0.2f;
    [SerializeField] private int score = 10;
    [SerializeField] private float explosionForce = 500f;
    [SerializeField] private float explotionForceUp = 100f;
    [SerializeField] private Animator animator;
    [SerializeField, Min(0f)] private float hitStopShakeAmplitude = 0.025f;
    [SerializeField, Min(0f)] private float hitStopShakeFrequency = 35f;
    private bool isInvincible = false;
    private bool isDead = false;
    private readonly ReactiveProperty<int> _health = new(100);
    private Rigidbody rb;
    private BobSkyfallSpawn skyfallSpawn;
    private float hitStopRemaining;
    private float originalAnimatorSpeed = 1f;
    private RigidbodyConstraints constraintsBeforeHitStop;
    private Vector3 hitStopPosition;
    private bool pendingDeathKnockback;
    private Vector3 pendingDeathKnockbackOrigin;
    public Subject<int> sendScore = new Subject<int>();
    public Subject<int> sendSpecialMeter = new Subject<int>();
    [ColorUsage(false, true)] public Color hitColor = Color.red;
    [SerializeField, Min(0f)] private float hitFlashDuration = 0.5f;
    private HitColorFlash hitFlash;
    public AudioSource hitAudio;
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        skyfallSpawn = GetComponent<BobSkyfallSpawn>();
        if (animator != null) originalAnimatorSpeed = animator.speed;

    }

    void Update()
    {
        if (hitStopRemaining <= 0f) return;
        hitStopRemaining -= Time.unscaledDeltaTime;
        float shakeTime = Time.unscaledTime * hitStopShakeFrequency;
        transform.position = hitStopPosition + new Vector3(
            Mathf.Sin(shakeTime) * hitStopShakeAmplitude,
            Mathf.Sin(shakeTime * 1.37f) * hitStopShakeAmplitude,
            Mathf.Sin(shakeTime * 0.83f) * hitStopShakeAmplitude);
        if (hitStopRemaining <= 0f)
        {
            transform.position = hitStopPosition;
            if (animator != null) animator.speed = originalAnimatorSpeed;
            if (rb != null) rb.constraints = isDead ? RigidbodyConstraints.None : constraintsBeforeHitStop;
            if (pendingDeathKnockback && rb != null)
            {
                pendingDeathKnockback = false;
                rb.AddExplosionForce(explosionForce, pendingDeathKnockbackOrigin, 100f, explotionForceUp);
            }
        }
    }

    public void ApplyHitStop(float duration)
    {
        if (duration <= 0f) return;
        if (hitStopRemaining <= 0f)
        {
            hitStopPosition = transform.position;
            if (rb != null) constraintsBeforeHitStop = rb.constraints;
        }
        hitStopRemaining = Mathf.Max(hitStopRemaining, duration);
        if (rb != null) rb.constraints = RigidbodyConstraints.FreezeAll;
        if (animator != null) animator.speed = 0f;
    }

    void FixedUpdate()
    {
        if (hitStopRemaining > 0f || (skyfallSpawn != null && skyfallSpawn.IsFalling) || target == null || isDead) return;
        Vector3 direction = (target.position - transform.position).normalized;
        rb.AddForce(direction * moveSpeed);
        transform.rotation = Quaternion.LookRotation(direction);
    }

    void OnTriggerStay(Collider other)
    {
        if (isInvincible || isDead) return;
        if (other.CompareTag("Sword"))
        {
            BobSword sword = other.GetComponentInParent<BobSword>();
            if (sword != null) sword.RegisterHit(this);
            Hit(50, target.GetComponent<Collider>());
            sendSpecialMeter.OnNext(7);
        }
        if (other.CompareTag("Explosion"))
        {
            Hit(100, other);
            sendSpecialMeter.OnNext(10);
        }
    }

    async void Hit(int damage, Collider other)
    {
        _health.Value -= damage;
        EnemyHitSparks.SpawnAt(transform);
        HitEffect();
        hitAudio.Play();

        if (_health.Value <= 0)
        {
            isDead = true;
            animator.SetBool("IsDeath", true);
            gameObject.tag = "Untagged";
            sendScore.OnNext(score);
            sendSpecialMeter.OnNext(5);
            rb.constraints = RigidbodyConstraints.None;
            if (hitStopRemaining > 0f)
            {
                pendingDeathKnockback = true;
                pendingDeathKnockbackOrigin = other.transform.position;
            }
            else
            {
                rb.AddExplosionForce(explosionForce, other.transform.position, 100f, explotionForceUp);
            }
            await UniTask.Delay(TimeSpan.FromSeconds(1.5f));
            Destroy(gameObject);
        }
        else
        {
            rb.AddExplosionForce(explosionForce/10f, other.transform.position, 100f, explotionForceUp/10f);
            isInvincible = true;
            await UniTask.Delay(TimeSpan.FromSeconds(invincibleTime));
            isInvincible = false;
        }
    }

    public void HitEffect()
    {
        if (hitFlash == null)
            hitFlash = GetComponent<HitColorFlash>() ?? gameObject.AddComponent<HitColorFlash>();
        hitFlash.Flash(hitColor, hitFlashDuration);
    }
}

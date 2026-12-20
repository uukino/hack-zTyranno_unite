using System;
using System.Collections;
using UnityEngine;
using R3;

public class BobMiniBossController : MonoBehaviour
{
    [Header("Movement and attacks")]
    [SerializeField, Min(0f)] private float walkSpeed = 1.6f;
    [SerializeField, Min(0f)] private float attackIntervalMin = 2.5f;
    [SerializeField, Min(0f)] private float attackIntervalMax = 4f;
    [SerializeField, Min(1)] private int maxHealth = 800;
    [SerializeField, Min(0f)] private float tackleWindup = 0.7f;
    [SerializeField, Min(0f)] private float tackleSpeed = 13f;
    [SerializeField, Min(0f)] private float tackleDuration = 0.8f;
    [SerializeField, Min(0f)] private float tackleRecovery = 1.2f;
    [SerializeField, Min(0f)] private float groundSlamRange = 6f;
    [SerializeField, Min(0f)] private float groundSlamImpactDelay = 1.47f;
    [SerializeField, Min(0f)] private float groundSlamDamageRadius = 5f;
    [SerializeField, Min(0f)] private float groundSlamKnockbackRadius = 8f;
    [SerializeField, Min(0f)] private float groundSlamWeakKnockback = 5f;
    [SerializeField, Min(0f)] private float groundSlamStrongKnockback = 12f;
    [SerializeField, Min(0f)] private float groundSlamRecovery = 1.5f;
    [SerializeField, Min(0f)] private float missileWindup = 0.45f;
    [SerializeField, Min(1)] private int missileCount = 8;
    [SerializeField, Min(0f)] private float missileSpreadRadius = 5f;
    [SerializeField, Min(0f)] private float missileWarningTime = 1.1f;
    [SerializeField, Min(0f)] private float missileRecovery = 1.4f;
    [SerializeField, Min(0f)] private float missileDamageRadius = 2.5f;
    [SerializeField, Min(0f)] private float playerTackleDamage = 30f;
    [SerializeField, Min(0f)] private float playerSlamDamage = 35f;
    [SerializeField, Min(0f)] private float playerMissileDamage = 25f;

    
    public Subject<int> sendScore = new Subject<int>();
    public Subject<int> sendSpecialMeter = new Subject<int>();

    private Transform player;
    private BobPlayerManager playerManager;
    private BobPlayerController playerController;
    private BobCameraController cameraController;
    private Animator animator;
    private GameObject missilePrefab;
    private GameObject explosionPrefab;
    private Action defeatedCallback;
    private int health;
    private bool isDead;
    private bool isActing;
    private float nextContactDamageTime;
    private Rigidbody body;
    private BobSkyfallSpawn skyfallSpawn;
    [ColorUsage(false, true)] public Color hitColor = Color.red;
    [SerializeField, Min(0f)] private float hitFlashDuration = 0.5f;
    private HitColorFlash hitFlash;
    public AudioSource hitAudio;

    public void Initialize(Transform playerTarget, GameObject missile, GameObject explosion,
        BobPlayerController controller, BobCameraController camera, Action onDefeated)
    {
        player = playerTarget;
        playerManager = player != null ? player.GetComponent<BobPlayerManager>() : null;
        playerController = controller;
        cameraController = camera;
        missilePrefab = missile;
        explosionPrefab = explosion;
        defeatedCallback = onDefeated;
    }

    private void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        body = GetComponent<Rigidbody>();
        if (body == null) body = gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;

        CapsuleCollider capsule = GetComponent<CapsuleCollider>();
        if (capsule == null) capsule = gameObject.AddComponent<CapsuleCollider>();
        capsule.isTrigger = true;
        capsule.center = new Vector3(0f, 2.4f, 0f);
        capsule.height = 4.8f;
        capsule.radius = 1.4f;

        gameObject.tag = "EnemyBody";
        health = maxHealth;
    }

    private void Start()
    {
        skyfallSpawn = GetComponent<BobSkyfallSpawn>();
        StartCoroutine(CombatLoop());
    }

    private void Update()
    {
        if (isDead || (skyfallSpawn != null && skyfallSpawn.IsFalling) || player == null || isActing) return;

        Vector3 direction = player.position - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude <= 0.001f) return;

        transform.rotation = Quaternion.LookRotation(direction.normalized);
        transform.position = Vector3.MoveTowards(
            transform.position,
            new Vector3(player.position.x, transform.position.y, player.position.z),
            walkSpeed * Time.deltaTime);
    }

    private IEnumerator CombatLoop()
    {
        while (!isDead && skyfallSpawn != null && skyfallSpawn.IsFalling) yield return null;
        if (!isDead) BeginCombatAfterLanding();
        while (!isDead && player != null)
        {
            yield return new WaitForSeconds(UnityEngine.Random.Range(attackIntervalMin, attackIntervalMax));
            if (isDead || player == null) yield break;

            float distance = HorizontalDistance(transform.position, player.position);
            int action = UnityEngine.Random.Range(0, 3);
            if (distance <= groundSlamRange && action == 1)
                yield return StartCoroutine(GroundSlam());
            else if (action == 2)
                yield return StartCoroutine(MissileBarrage());
            else
                yield return StartCoroutine(Tackle());
        }
    }

    private void BeginCombatAfterLanding()
    {
        if (animator != null) animator.Play("Walk", 0, 0f);
    }

    private IEnumerator Tackle()
    {
        isActing = true;
        FacePlayer();
        Play("ChargeWatch");
        yield return new WaitForSeconds(tackleWindup);

        Vector3 direction = transform.forward;
        float elapsed = 0f;
        bool hasHitPlayer = false;
        while (!isDead && elapsed < tackleDuration)
        {
            float delta = Time.deltaTime;
            if (player != null)
            {
                Vector3 towardPlayer = player.position - transform.position;
                towardPlayer.y = 0f;
                if (towardPlayer.sqrMagnitude > 0.001f)
                {
                    direction = Vector3.RotateTowards(direction, towardPlayer.normalized, 0.65f * delta, 0f);
                    transform.rotation = Quaternion.LookRotation(direction);
                    if (!hasHitPlayer && towardPlayer.magnitude <= 2.6f)
                    {
                        DamagePlayer(playerTackleDamage);
                        hasHitPlayer = true;
                    }
                }
            }

            transform.position += direction * tackleSpeed * delta;
            elapsed += delta;
            yield return null;
        }

        yield return Recover(tackleRecovery);
    }

    private IEnumerator GroundSlam()
    {
        isActing = true;
        FacePlayer();
        Play("GroundSlam");
        yield return new WaitForSeconds(groundSlamImpactDelay);

        if (!isDead && player != null)
        {
            Vector3 slamHandPosition = GetSlamHandPosition();
            float distance = HorizontalDistance(slamHandPosition, player.position);
            if (distance <= groundSlamKnockbackRadius)
            {
                bool inDamageRange = distance <= groundSlamDamageRadius;
                float knockbackStrength = inDamageRange ? groundSlamStrongKnockback : groundSlamWeakKnockback;
                playerController?.ApplyKnockback(player.position - slamHandPosition, knockbackStrength);
                if (inDamageRange) DamagePlayer(playerSlamDamage);
            }
        }

        yield return Recover(groundSlamRecovery);
    }

    private IEnumerator MissileBarrage()
    {
        isActing = true;
        FacePlayer();
        Play("FireMissile");
        yield return new WaitForSeconds(missileWindup);

        for (int i = 0; i < missileCount && !isDead; i++)
        {
            if (player == null) break;
            Vector2 spread = UnityEngine.Random.insideUnitCircle * missileSpreadRadius;
            Vector3 predicted = new Vector3(
                player.position.x + spread.x,
                0.05f,
                player.position.z + spread.y);
            StartCoroutine(LaunchMissile(predicted));
            yield return new WaitForSeconds(0.16f);
        }

        yield return Recover(missileRecovery);
    }

    private IEnumerator LaunchMissile(Vector3 targetPoint)
    {
        LineRenderer warning = CreateWarning(targetPoint);
        Vector3 start = transform.position + Vector3.up * 3.5f;
        Vector3 apex = targetPoint + Vector3.up * 15f;
        GameObject missile = missilePrefab != null ? Instantiate(missilePrefab, start, Quaternion.identity) : null;

        const float launchDuration = 0.45f;
        float launchElapsed = 0f;
        while (launchElapsed < launchDuration)
        {
            launchElapsed += Time.deltaTime;
            float launchT = Mathf.Clamp01(launchElapsed / launchDuration);
            Vector3 launchPosition = Vector3.Lerp(start, apex, launchT);
            if (missile != null)
            {
                missile.transform.position = launchPosition;
                missile.transform.rotation = Quaternion.LookRotation((apex - start).normalized);
            }
            yield return null;
        }

        yield return new WaitForSeconds(missileWarningTime);
        if (warning != null) Destroy(warning.gameObject);
        if (isDead)
        {
            if (missile != null) Destroy(missile);
            yield break;
        }

        const float fallDuration = 0.45f;
        float elapsed = 0f;
        while (elapsed < fallDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fallDuration);
            Vector3 position = Vector3.Lerp(apex, targetPoint, t);
            if (missile != null)
            {
                missile.transform.position = position;
                missile.transform.rotation = Quaternion.LookRotation(Vector3.down);
            }
            yield return null;
        }

        if (missile != null) Destroy(missile);
        if (explosionPrefab != null) Destroy(Instantiate(explosionPrefab, targetPoint, Quaternion.identity), 2f);
        DamagePlayersInRadius(targetPoint, missileDamageRadius, playerMissileDamage);
    }

    private LineRenderer CreateWarning(Vector3 center)
    {
        GameObject ring = new GameObject("Missile impact warning");
        LineRenderer line = ring.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.loop = true;
        line.positionCount = 48;
        line.startWidth = 0.12f;
        line.endWidth = 0.12f;
        line.material = new Material(Shader.Find("Sprites/Default"));
        line.startColor = new Color(1f, 0.12f, 0.08f, 1f);
        line.endColor = line.startColor;
        for (int i = 0; i < line.positionCount; i++)
        {
            float angle = i * Mathf.PI * 2f / line.positionCount;
            line.SetPosition(i, center + new Vector3(Mathf.Cos(angle) * missileDamageRadius, 0.08f,
                Mathf.Sin(angle) * missileDamageRadius));
        }
        return line;
    }

    private IEnumerator Recover(float duration)
    {
        yield return new WaitForSeconds(duration);
        if (isDead) yield break;
        Play("Walk");
        isActing = false;
    }

    private void OnTriggerStay(Collider other)
    {
        if (isDead) return;
        if (other.CompareTag("Sword"))
        {
            BobSword sword = other.GetComponentInParent<BobSword>();
            if (sword != null && sword.TryRegisterBossHit(this)) TakeDamage(50);
        }
        else if (other.CompareTag("Explosion") && Time.time >= nextContactDamageTime)
        {
            nextContactDamageTime = Time.time + 0.35f;
            TakeDamage(50);
        }
    }

    public void TakeDamage(int amount)
    {
        sendSpecialMeter.OnNext(50);
        if (isDead || amount <= 0) return;
        health -= amount;
        EnemyHitSparks.SpawnAt(transform, 2.2f);
        HitEffect();
        hitAudio.Play();
        if (health > 0) return;

        isDead = true;
        StopAllCoroutines();
        if (animator != null) animator.speed = 0f;
        if (playerController != null) playerController.SetBossActive(false);
        if (cameraController != null) cameraController.SetBossTarget(null);
        defeatedCallback?.Invoke();
        sendScore.OnNext(1500);
        sendSpecialMeter.OnNext(50);
        Destroy(gameObject, 1f);
    }

    public void HitEffect()
    {
        if (hitFlash == null)
            hitFlash = GetComponent<HitColorFlash>() ?? gameObject.AddComponent<HitColorFlash>();
        hitFlash.Flash(hitColor, hitFlashDuration);
    }

    private void DamagePlayer(float damage)
    {
        if (playerManager != null) playerManager.TakeDamage(Mathf.RoundToInt(damage));
    }

    private void DamagePlayersInRadius(Vector3 center, float radius, float damage)
    {
        Collider[] hits = Physics.OverlapSphere(center, radius);
        foreach (Collider hit in hits)
        {
            BobPlayerManager manager = hit.GetComponentInParent<BobPlayerManager>();
            if (manager != null) manager.TakeDamage(Mathf.RoundToInt(damage));
        }
    }

    private void FacePlayer()
    {
        if (player == null) return;
        Vector3 direction = player.position - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(direction.normalized);
    }

    private Vector3 GetSlamHandPosition()
    {
        if (animator == null) return transform.position + transform.forward;

        Transform leftHand = animator.transform.Find("Rig/Hips/Spine/ArmLeft/ForearmLeft/HandLeft");
        Transform rightHand = animator.transform.Find("Rig/Hips/Spine/ArmRight/ForearmRight/HandRight");
        if (leftHand == null && rightHand == null) return transform.position + transform.forward;
        if (leftHand == null) return rightHand.position;
        if (rightHand == null) return leftHand.position;

        float leftDistance = HorizontalDistance(leftHand.position, player.position);
        float rightDistance = HorizontalDistance(rightHand.position, player.position);
        return leftDistance <= rightDistance ? leftHand.position : rightHand.position;
    }

    private void Play(string state)
    {
        if (animator != null) animator.Play(state, 0, 0f);
    }

    private static float HorizontalDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }
}

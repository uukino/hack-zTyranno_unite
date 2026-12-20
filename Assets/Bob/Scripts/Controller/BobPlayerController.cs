using UnityEngine;
using UnityEngine.InputSystem;
using Cysharp.Threading.Tasks;
using System;
using R3;

public class BobPlayerController : MonoBehaviour
{
    [SerializeField] private BobPlayerAnimationController animationController;
    [SerializeField] private BobScoreManager scoreManager;
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private bool isSword;
    [SerializeField] private BobSword sword;
    [SerializeField] private float swordAttackCooldown = 0.5f;
    [SerializeField] private bool isRocketLauncher;
    [SerializeField] private BobRocketLauncher rocketLauncher;
    [SerializeField] private float rocketLauncherCooldown = 1f;
    [SerializeField] private float rocketLauncherMoveCooldown = 0.5f;
    [SerializeField, Min(0f)] private float maxAttackRotation = 45f;
    [SerializeField] private float maxAttackRangeAuto = 10f;
    [SerializeField] private BobSpecialAttack specialAttack;
    [SerializeField, Min(0f)] private float specialAttackDuration = 2f;
    [SerializeField] private Transform movementCamera;
    [SerializeField, Min(0f)] private float knockbackDeceleration = 18f;
    private bool isMoveCooldown = false;
    private bool isRocketLauncherCooldown = false;
    private bool bossIsActive;
    private float hitStopRemaining;
    private Vector3 knockbackVelocity;
    private float specialAttackRemaining;
    private Rigidbody playerRigidbody;
    private BobPlayerManager playerManager;
    private bool wasKinematicBeforeSpecial;
    [SerializeField] private bool isDebugMode = false;
    public ReactiveProperty<string> currentWeapon = new ReactiveProperty<string>();
    public Subject<float> useNormalWeapon = new Subject<float>();
    public Subject<float> useSkillWeapon = new Subject<float>();
    public Subject<Unit> useSpecial = new Subject<Unit>();
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (movementCamera == null && Camera.main != null) movementCamera = Camera.main.transform;
        playerRigidbody = GetComponent<Rigidbody>();
        playerManager = GetComponent<BobPlayerManager>();
    }

    // Update is called once per frame
    void Update()
    {
        if (hitStopRemaining > 0f)
        {
            hitStopRemaining -= Time.unscaledDeltaTime;
            if (hitStopRemaining <= 0f && animationController != null) animationController.SetHitStop(false);
            return;
        }

        float deltaTime = Time.deltaTime;
        if (specialAttackRemaining > 0f)
        {
            specialAttackRemaining -= deltaTime;
            knockbackVelocity = Vector3.zero;
            if (specialAttackRemaining <= 0f)
            {
                EndSpecialAttack();
            }
            else
            {
                if (animationController != null) animationController.SetRunning(false);
                return;
            }
        }

        if (knockbackVelocity.sqrMagnitude > 0.001f)
        {
            transform.position += knockbackVelocity * deltaTime;
            knockbackVelocity = Vector3.MoveTowards(knockbackVelocity, Vector3.zero, knockbackDeceleration * deltaTime);
        }

        Keyboard keyboard = Keyboard.current;
        bool isRunning = false;
        bool isAttacking = false;
        if (keyboard != null && !isMoveCooldown && specialAttackRemaining <= 0f)
        {
            Vector2 moveInput = Vector2.zero;
            if (keyboard.wKey.isPressed) moveInput.y += 1f;
            if (keyboard.sKey.isPressed) moveInput.y -= 1f;
            if (keyboard.dKey.isPressed) moveInput.x += 1f;
            if (keyboard.aKey.isPressed) moveInput.x -= 1f;

            if (moveInput.sqrMagnitude > 0f)
            {
                Vector3 cameraForward = movementCamera != null ? movementCamera.forward : Vector3.forward;
                cameraForward.y = 0f;
                if (cameraForward.sqrMagnitude < 0.001f) cameraForward = Vector3.forward;
                cameraForward.Normalize();
                Vector3 cameraRight = Vector3.Cross(Vector3.up, cameraForward);
                Vector3 moveDirection = cameraForward * moveInput.y + cameraRight * moveInput.x;
                moveDirection = Vector3.ClampMagnitude(moveDirection, 1f);

                transform.position += moveDirection * moveSpeed * Time.deltaTime;
                transform.rotation = Quaternion.LookRotation(moveDirection);
                isRunning = true;
            }
            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                TrySpecialAttack(false);
            }
        }

        if (keyboard != null && keyboard.zKey.wasPressedThisFrame && isDebugMode)
        {
            TrySpecialAttack(true);
        }

        Mouse mouse = Mouse.current;
        if (mouse != null && !isMoveCooldown && specialAttackRemaining <= 0f)
        {
            if (mouse.leftButton.wasPressedThisFrame) {AttackWithSword(); isAttacking = true;}
            if (mouse.rightButton.wasPressedThisFrame) FireRocket();
        }
        animationController.SetRunning(isRunning && specialAttackRemaining <= 0f);
        animationController.SetAttacking(isAttacking);
    }

    public void ApplyHitStop(float duration)
    {
        if (duration <= 0f) return;
        hitStopRemaining = Mathf.Max(hitStopRemaining, duration);
        if (animationController != null) animationController.SetHitStop(true);
    }

    public void ApplyKnockback(Vector3 direction, float strength)
    {
        if (specialAttackRemaining > 0f) return;
        direction.y = 0f;
        if (strength <= 0f || direction.sqrMagnitude <= 0.001f) return;
        knockbackVelocity += direction.normalized * strength;
    }

    private void TrySpecialAttack(bool ignoreMeterRequirement)
    {
        if (specialAttackRemaining > 0f) return;

        if (!ignoreMeterRequirement)
        {
            if (scoreManager == null || scoreManager.SpecialMeter.Value < scoreManager.SpecialMeterMax.Value) return;
            scoreManager.SpecialMeter.Value = 0;
        }

        if (specialAttack != null) specialAttack.ActivateSpecialAttack();
        useSpecial.OnNext(Unit.Default);
        currentWeapon.Value = "エクスカリバー";
        float duration = Mathf.Max(0.01f, specialAttackDuration);
        specialAttackRemaining = duration;
        knockbackVelocity = Vector3.zero;
        if (playerRigidbody != null)
        {
            wasKinematicBeforeSpecial = playerRigidbody.isKinematic;
            if (!wasKinematicBeforeSpecial)
            {
                playerRigidbody.linearVelocity = Vector3.zero;
                playerRigidbody.angularVelocity = Vector3.zero;
            }
            playerRigidbody.isKinematic = true;
        }
        if (playerManager != null) playerManager.GrantInvincibility(duration);
        if (animationController != null) animationController.SetRunning(false);
        if (animationController != null) animationController.SetSpecialAttack();
    }

    private void EndSpecialAttack()
    {
        specialAttackRemaining = 0f;
        if (playerRigidbody != null)
        {
            playerRigidbody.isKinematic = wasKinematicBeforeSpecial;
            if (!wasKinematicBeforeSpecial)
            {
                playerRigidbody.linearVelocity = Vector3.zero;
                playerRigidbody.angularVelocity = Vector3.zero;
            }
        }
    }

    private void OnDisable()
    {
        if (specialAttackRemaining > 0f) EndSpecialAttack();
    }

    async private void AttackWithSword()
    {
        FaceNearestEnemy();
        sword.Attack();
        currentWeapon.Value = "ソード";
        useNormalWeapon.OnNext(swordAttackCooldown);
        isMoveCooldown = true;
        await UniTask.Delay(TimeSpan.FromSeconds(swordAttackCooldown));
        isMoveCooldown = false;
    }

    async private void FireRocket()
    {
        if (isRocketLauncherCooldown) return;
        FaceNearestEnemy();
        animationController.SetLauncherShot();
        rocketLauncher.Fire(transform.eulerAngles, bossIsActive);
        currentWeapon.Value = "エナジーランチャー";
        useSkillWeapon.OnNext(rocketLauncherCooldown);
        isMoveCooldown = true;
        isRocketLauncherCooldown = true;
        await UniTask.Delay(TimeSpan.FromSeconds(rocketLauncherMoveCooldown));
        isMoveCooldown = false;
        await UniTask.Delay(TimeSpan.FromSeconds(rocketLauncherCooldown - rocketLauncherMoveCooldown));
        isRocketLauncherCooldown = false;
        
    }

    public void SetBossActive(bool active)
    {
        bossIsActive = active;
    }

    private void FaceNearestEnemy()
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("EnemyBody");
        Transform nearestEnemy = null;
        float nearestDistanceSquared = float.PositiveInfinity;

        foreach (GameObject enemy in enemies)
        {
            Vector3 offset = enemy.transform.position - transform.position;
            offset.y = 0f;
            float distanceSquared = offset.sqrMagnitude;
            if (distanceSquared < nearestDistanceSquared && distanceSquared <= maxAttackRangeAuto * maxAttackRangeAuto)
            {
                nearestDistanceSquared = distanceSquared;
                nearestEnemy = enemy.transform;
            }
        }

        if (nearestEnemy == null) return;

        Vector3 direction = nearestEnemy.position - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude <= Mathf.Epsilon) return;

        Vector3 rotatedDirection = Vector3.RotateTowards(
            transform.forward,
            direction.normalized,
            maxAttackRotation * Mathf.Deg2Rad,
            0f);
        transform.rotation = Quaternion.LookRotation(rotatedDirection);
    }
}

using UnityEngine;
using UnityEngine.InputSystem;
using Cysharp.Threading.Tasks;
using System;

public class BobPlayerController : MonoBehaviour
{
    [SerializeField] private BobPlayerAnimationController animationController;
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
    private bool isMoveCooldown = false;
    private bool isRocketLauncherCooldown = false;
    private float hitStopRemaining;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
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

        Keyboard keyboard = Keyboard.current;
        bool isRunning = false;
        bool isAttacking = false;
        if (keyboard != null && !isMoveCooldown)
        {
            if (keyboard.wKey.isPressed)
            {
                transform.position += Vector3.forward * moveSpeed * Time.deltaTime;
                transform.rotation = Quaternion.LookRotation(Vector3.forward);
                isRunning = true;
            }
            if (keyboard.sKey.isPressed)
            {
                transform.position += Vector3.back * moveSpeed * Time.deltaTime;
                transform.rotation = Quaternion.LookRotation(Vector3.back);
                isRunning = true;
            }
            if (keyboard.aKey.isPressed)
            {
                transform.position += Vector3.left * moveSpeed * Time.deltaTime;
                transform.rotation = Quaternion.LookRotation(Vector3.left);
                isRunning = true;
            }
            if (keyboard.dKey.isPressed)
            {
                transform.position += Vector3.right * moveSpeed * Time.deltaTime;
                transform.rotation = Quaternion.LookRotation(Vector3.right);
                isRunning = true;
            }
            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                if (isSword) {AttackWithSword(); isAttacking = true;}
                if (isRocketLauncher) FireRocket();
            }
        }

        Mouse mouse = Mouse.current;
        if (mouse != null && !isMoveCooldown)
        {
            if (mouse.leftButton.wasPressedThisFrame) {AttackWithSword(); isAttacking = true;}
            if (mouse.rightButton.wasPressedThisFrame) FireRocket();
        }
        animationController.SetRunning(isRunning);
        animationController.SetAttacking(isAttacking);
    }

    public void ApplyHitStop(float duration)
    {
        if (duration <= 0f) return;
        hitStopRemaining = Mathf.Max(hitStopRemaining, duration);
        if (animationController != null) animationController.SetHitStop(true);
    }

    async private void AttackWithSword()
    {
        FaceNearestEnemy();
        sword.Attack();
        isMoveCooldown = true;
        await UniTask.Delay(TimeSpan.FromSeconds(swordAttackCooldown));
        isMoveCooldown = false;
    }

    async private void FireRocket()
    {
        if (isRocketLauncherCooldown) return;
        FaceNearestEnemy();
        animationController.SetLauncherShot();
        rocketLauncher.Fire(transform.eulerAngles);
        isMoveCooldown = true;
        isRocketLauncherCooldown = true;
        await UniTask.Delay(TimeSpan.FromSeconds(rocketLauncherMoveCooldown));
        isMoveCooldown = false;
        await UniTask.Delay(TimeSpan.FromSeconds(rocketLauncherCooldown - rocketLauncherMoveCooldown));
        isRocketLauncherCooldown = false;
        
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

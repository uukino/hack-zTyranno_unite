using UnityEngine;
using UnityEngine.InputSystem;

public class BobPlayerController : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private bool isSword;
    [SerializeField] private BobSword sword;
    [SerializeField] private bool isRocketLauncher;
    [SerializeField] private BobRocketLauncher rocketLauncher;
    [SerializeField, Min(0f)] private float maxAttackRotation = 45f;
    [SerializeField] private float maxAttackRangeAuto = 10f;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.wKey.isPressed)
            {
                transform.position += Vector3.forward * moveSpeed * Time.deltaTime;
                transform.rotation = Quaternion.LookRotation(Vector3.forward);
            }
            if (keyboard.sKey.isPressed)
            {
                transform.position += Vector3.back * moveSpeed * Time.deltaTime;
                transform.rotation = Quaternion.LookRotation(Vector3.back);
            }
            if (keyboard.aKey.isPressed)
            {
                transform.position += Vector3.left * moveSpeed * Time.deltaTime;
                transform.rotation = Quaternion.LookRotation(Vector3.left);
            }
            if (keyboard.dKey.isPressed)
            {
                transform.position += Vector3.right * moveSpeed * Time.deltaTime;
                transform.rotation = Quaternion.LookRotation(Vector3.right);
            }
            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                if (isSword) AttackWithSword();
                if (isRocketLauncher) FireRocket();
            }
        }

        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            if (mouse.leftButton.wasPressedThisFrame) AttackWithSword();
            if (mouse.rightButton.wasPressedThisFrame) FireRocket();
        }
    }

    private void AttackWithSword()
    {
        FaceNearestEnemy();
        sword.Attack();
    }

    private void FireRocket()
    {
        FaceNearestEnemy();
        rocketLauncher.Fire(transform.eulerAngles);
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

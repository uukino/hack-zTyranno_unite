using System;
using UnityEngine;
using R3;
using Cysharp.Threading.Tasks;

public class BobEnemyController : MonoBehaviour
{
    [NonSerialized] public Transform target;
    [SerializeField] private float moveSpeed;
    [SerializeField] private float invincibleTime = 0.2f;
    private bool isInvincible = false;
    private readonly ReactiveProperty<int> _health = new(100);
    private Rigidbody rb;
    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    void FixedUpdate()
    {
        if (target == null) return;
        Vector3 direction = (target.position - transform.position).normalized;
        rb.AddForce(direction * moveSpeed);
    }

    void OnTriggerStay(Collider other)
    {
        if (isInvincible) return;
        if (other.CompareTag("Sword"))
        {
            Hit(50);
        }
        if (other.CompareTag("Explosion"))
        {
            Hit(100);
        }
    }

    async void Hit(int damage)
    {
        _health.Value -= damage;
        if (_health.Value <= 0) Destroy(gameObject);
        else
        {
            isInvincible = true;
            await UniTask.Delay(TimeSpan.FromSeconds(invincibleTime));
            isInvincible = false;
        }
    }
}

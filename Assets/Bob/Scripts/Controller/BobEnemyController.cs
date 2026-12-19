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
    private bool isInvincible = false;
    private bool isDead = false;
    private readonly ReactiveProperty<int> _health = new(100);
    private Rigidbody rb;
    public Subject<int> sendScore = new Subject<int>();
    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    void FixedUpdate()
    {
        if (target == null || isDead) return;
        Vector3 direction = (target.position - transform.position).normalized;
        rb.AddForce(direction * moveSpeed);
        transform.rotation = Quaternion.LookRotation(direction);
    }

    void OnTriggerStay(Collider other)
    {
        if (isInvincible || isDead) return;
        if (other.CompareTag("Sword"))
        {
            Hit(50, target.GetComponent<Collider>());
        }
        if (other.CompareTag("Explosion"))
        {
            Hit(100, other);
        }
    }

    async void Hit(int damage, Collider other)
    {
        _health.Value -= damage;
        if (_health.Value <= 0)
        {
            isDead = true;
            gameObject.tag = "Untagged";
            sendScore.OnNext(score);
            rb.constraints = RigidbodyConstraints.None;
            rb.AddExplosionForce(explosionForce, other.transform.position, 100f, explotionForceUp);
            await UniTask.Delay(TimeSpan.FromSeconds(3f));
            Destroy(gameObject);
        }
        else
        {
            isInvincible = true;
            await UniTask.Delay(TimeSpan.FromSeconds(invincibleTime));
            isInvincible = false;
        }
    }
}

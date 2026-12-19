using System;
using UnityEngine;
using R3;

public class BobEnemyController : MonoBehaviour
{
    [NonSerialized] public Transform target;
    [SerializeField] private float invincibleTime = 0.2f;
    private readonly ReactiveProperty<int> _health = new(100);

    void OnTriggerStay(Collider other)
    {
        if (other.CompareTag("Sword"))
        {
            Hit(50);
        }
        if (other.CompareTag("Explosion"))
        {
            Hit(100);
        }
    }

    void Hit(int damage)
    {
        _health.Value -= damage;
        if (_health.Value <= 0) Destroy(gameObject);
        else
        {
            
        }
    }
}

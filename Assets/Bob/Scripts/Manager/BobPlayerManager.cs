using UnityEngine;
using R3;
using Cysharp.Threading.Tasks;
using System;
public class BobPlayerManager : MonoBehaviour
{
    [SerializeField] private SerializableReactiveProperty<int> _health = new SerializableReactiveProperty<int>(100);
    public ReactiveProperty<int> Health => _health;
    [SerializeField] private float invincibleTime = 1.0f;
    private bool isInvincible = false;

    public Subject<Unit> playerDead = new Subject<Unit>();
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void OnCollisionStay(Collision collision)
    {
        if (collision.gameObject.CompareTag("EnemyBody"))
        {
            if (isInvincible) return;
            Hit(20);
        }
    }

    public void TakeDamage(int damage)
    {
        if (isInvincible || damage <= 0) return;
        Hit(damage);
    }

    async void Hit(int damage)
    {
        _health.Value -= damage;
        if (_health.Value <= 0)
        {
            playerDead.OnNext(Unit.Default);
            UnityEngine.SceneManagement.SceneManager.LoadScene("BobGameoverScene");
        }
        else
        {
            isInvincible = true;
            await UniTask.Delay(TimeSpan.FromSeconds(invincibleTime));
            isInvincible = false;
        }
    }
}

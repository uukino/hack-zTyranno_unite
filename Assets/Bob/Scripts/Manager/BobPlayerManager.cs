using UnityEngine;
using R3;
public class BobPlayerManager : MonoBehaviour
{
    [SerializeField] private SerializableReactiveProperty<int> _health = new SerializableReactiveProperty<int>(100);
    [SerializeField] private BobScoreManager scoreManager;
    public ReactiveProperty<int> Health => _health;
    [SerializeField] private float invincibleTime = 1.0f;
    [Header("Hit flash")]
    [SerializeField, ColorUsage(false, true)] private Color hitColor = Color.red;
    [SerializeField, Min(0f)] private float hitFlashDuration = 0.5f;
    public AudioSource hitAudio;
    private HitColorFlash hitFlash;
    private bool isInvincible = false;
    private float invincibleUntilTime;

    public Subject<Unit> playerDead = new Subject<Unit>();
    private void Update()
    {
        if (isInvincible && Time.time >= invincibleUntilTime) isInvincible = false;
    }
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

    public void GrantInvincibility(float duration)
    {
        if (duration <= 0f) return;
        invincibleUntilTime = Mathf.Max(invincibleUntilTime, Time.time + duration);
        isInvincible = true;
    }

    void Hit(int damage)
    {
        _health.Value -= damage;
        hitAudio.Play();
        if (hitFlash == null)
            hitFlash = GetComponent<HitColorFlash>() ?? gameObject.AddComponent<HitColorFlash>();
        hitFlash.Flash(hitColor, hitFlashDuration);
        if (_health.Value <= 0)
        {
            playerDead.OnNext(Unit.Default);
            int finalScore = scoreManager != null ? scoreManager.Score.Value : 0;
            int finalKO = scoreManager != null ? scoreManager.KO : 0;
            Uukino.GameOver.GameOverResult.Set(finalKO, 0, Time.timeSinceLevelLoad, 0, finalScore);
            UnityEngine.SceneManagement.SceneManager.LoadScene("GameOverScreen");
        }
        else
        {
            GrantInvincibility(invincibleTime);
        }
    }
}

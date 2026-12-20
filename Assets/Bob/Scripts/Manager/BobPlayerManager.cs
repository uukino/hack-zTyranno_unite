using System.Collections;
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
    [SerializeField] private int enemyContactDamage = 5;
    public AudioSource hitAudio;
    private HitColorFlash hitFlash;
    private bool isInvincible = false;
    private bool deathStarted;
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
            Hit(enemyContactDamage);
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
            if (deathStarted) return;
            deathStarted = true;
            int finalScore = scoreManager != null ? scoreManager.Score.Value : 0;
            int finalKO = scoreManager != null ? scoreManager.KO : 0;
            Uukino.GameOver.GameOverResult.Set(finalKO, 0, Time.timeSinceLevelLoad, 0, finalScore);
            playerDead.OnNext(Unit.Default);
            StartCoroutine(LoadGameOverScreen());
        }
        else
        {
            GrantInvincibility(invincibleTime);
        }
    }

    private IEnumerator LoadGameOverScreen()
    {
        // Leave collision callbacks before unloading the gameplay scene. This also avoids
        // destroying physics objects while WebGL is still dispatching the contact event.
        yield return null;

        const string sceneName = "GameOverScreen";
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"Game over scene '{sceneName}' is not included in the build settings.");
            yield break;
        }

        // Load synchronously after the collision callback has returned. This avoids
        // dispatching scene destruction from physics and avoids the WebGL async load path.
        UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
    }
}

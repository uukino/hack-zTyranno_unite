using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BobSword : MonoBehaviour
{
    [SerializeField] private GameObject collision;
    [SerializeField] private GameObject effect;
    [SerializeField] private float attackRate = 0.1f;
    [SerializeField, Min(0f)] private float hitStopDuration = 0.08f;
    [SerializeField] private BobPlayerController player;
    private Coroutine coroutine;
    private bool hitStopAppliedThisSwing;
    private readonly HashSet<BobMiniBossController> bossesHitThisSwing = new HashSet<BobMiniBossController>();

    public void Attack()
    {
        if (coroutine != null)
        {
            StopCoroutine(coroutine);
        }
        hitStopAppliedThisSwing = false;
        bossesHitThisSwing.Clear();
        coroutine = StartCoroutine(AttackCoroutine());
    }

    public bool TryRegisterBossHit(BobMiniBossController boss)
    {
        return boss != null && bossesHitThisSwing.Add(boss);
    }

    public void RegisterHit(BobEnemyController enemy)
    {
        if (enemy == null) return;

        // Every enemy struck pauses, while the player pauses only once per swing.
        enemy.ApplyHitStop(hitStopDuration);
        if (hitStopAppliedThisSwing) return;

        hitStopAppliedThisSwing = true;
        if (player == null) player = GetComponentInParent<BobPlayerController>();
        if (player != null) player.ApplyHitStop(hitStopDuration);
    }

    private IEnumerator AttackCoroutine()
    {
        yield return new WaitForSeconds(attackRate);
        collision.SetActive(true);
        effect.SetActive(true);
        yield return new WaitForSeconds(0.1f);
        collision.SetActive(false);
        yield return new WaitForSeconds(0.4f);
        effect.SetActive(false);
    }
}

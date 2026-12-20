using Cysharp.Threading.Tasks;
using UnityEngine;
using R3;
using System.Threading;
using System;
using System.Collections.Generic;

public class BobEnemySpawner : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private BobScoreManager scoreManager;
    [SerializeField] private GameObject boss1Prefab;
    [SerializeField] private GameObject bossMissilePrefab;
    [SerializeField] private GameObject bossExplosionPrefab;
    [Header("Arena spawn positions")]
    [SerializeField, Min(0.1f)] private float arenaRadius = 14.13f;
    [Header("Enemy skyfall spawn")]
    [SerializeField, Min(0f)] private float skyfallHeight = 12f;
    [SerializeField, Min(0.01f)] private float skyfallDuration = 1.2f;
    [SerializeField, Min(0.1f)] private float landingWarningRadius = 1.2f;
    private readonly List<BobMiniBossController> activeBosses = new();
    [SerializeField] private Transform parentTransform;
    [SerializeField] private int waveSkip = 0;
    [Header("Endless waves (after the scripted waves)")]
    [Tooltip("1周ごとに敵の数を何割増やすか")]
    [SerializeField, Min(0f)] private float endlessCountGrowth = 0.25f;
    [Tooltip("敵の数の倍率の上限")]
    [SerializeField, Min(1f)] private float endlessMaxCountScale = 4f;
    private CancellationTokenSource lifecycleCancellation;

    private void OnEnable()
    {
        lifecycleCancellation = new CancellationTokenSource();
    }

    private void OnDisable()
    {
        lifecycleCancellation?.Cancel();
        lifecycleCancellation?.Dispose();
        lifecycleCancellation = null;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    async void Start()
    {
        CancellationToken cancellationToken = lifecycleCancellation?.Token ?? this.GetCancellationTokenOnDestroy();

        try
        {
            if (waveSkip < 1)
            {
                SpawnEnemy(1, -10f, 0.5f, 0f);
                SpawnEnemy(1, -5f, 0.5f, 0f);
                SpawnEnemy(1, 0f, 0.5f, 0f);
                SpawnEnemy(1, 5f, 0.5f, 0f);
                SpawnEnemy(1, 10f, 0.5f, 0f);
            }
            await UniTask.WaitUntil(() => parentTransform.childCount == 0, cancellationToken: cancellationToken);
            if (waveSkip < 2)
            {
                SpawnEnemy(5, -20f, 0.5f, 0.1f);
                SpawnEnemy(5, 20f, 0.5f, 0.1f);
            }
            await UniTask.WaitUntil(() => parentTransform.childCount == 0, cancellationToken: cancellationToken);
            if (waveSkip < 3)
            {
                SpawnEnemy(6, -90f, 0.6f, 0.15f);
                SpawnEnemy(6, 90f, 0.6f, 0.15f);
            }
            await UniTask.WaitUntil(() => parentTransform.childCount == 0, cancellationToken: cancellationToken);
            if (waveSkip < 4)
            {
                SpawnEnemy(4, 0f, 0.7f, 0.1f);
                SpawnEnemy(4, 90f, 0.7f, 0.1f);
                SpawnEnemy(4, 180f, 0.7f, 0.1f);
                SpawnEnemy(4, 270f, 0.7f, 0.1f);
            }
            await UniTask.WaitUntil(() => parentTransform.childCount == 0, cancellationToken: cancellationToken);
            if (waveSkip < 5)
            {
                SummonBoss(1, 0f, 0.5f);
            }
            await UniTask.WaitUntil(() => parentTransform.childCount == 0, cancellationToken: cancellationToken);
            if (waveSkip < 6)
            {
                SpawnEnemy(8, 0f, 0.6f, 0.15f);
                await UniTask.WaitForSeconds(1.5f, cancellationToken: cancellationToken);
                SpawnEnemy(5, -30f, 0.5f, 0.1f);
                await UniTask.WaitForSeconds(1.5f, cancellationToken: cancellationToken);
                SpawnEnemy(5, 30f, 0.5f, 0.1f);
            }
            await UniTask.WaitUntil(() => parentTransform.childCount <= 5, cancellationToken: cancellationToken);
            if (waveSkip < 7)
            {
                SpawnEnemy(15, 0f, 0.6f, 0.1f);
            }
            await UniTask.WaitUntil(() => parentTransform.childCount <= 5, cancellationToken: cancellationToken);
            if (waveSkip < 8)
            {
                SpawnEnemy(15, 90f, 0.6f, 0.1f);
            }
            await UniTask.WaitUntil(() => parentTransform.childCount <= 0, cancellationToken: cancellationToken);
            if (waveSkip < 9)
            {
                for(int i=0; i<360; i += 20)
                {
                    SpawnEnemy(1, i, 0.7f);
                }
            }
            await UniTask.WaitUntil(() => parentTransform.childCount <= 0, cancellationToken: cancellationToken);
            if (waveSkip < 10)
            {
                SummonBoss(1, 0f, 0.5f);
                await UniTask.WaitForSeconds(10f, cancellationToken: cancellationToken);
                SpawnEnemy(5, 0f, 0f, 0.6f);
            }
            await UniTask.WaitUntil(() => parentTransform.childCount <= 0, cancellationToken: cancellationToken);

            // 用意したウェーブを出し切ったら、周回ごとに敵を増やしながらエンドレスで出し続ける
            await RunEndlessWaves(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // Play mode stop or component disable cancels all pending wave waits.
        }
    }

    private async UniTask RunEndlessWaves(CancellationToken cancellationToken)
    {
        for (int round = 1; ; round++)
        {
            float scale = Mathf.Min(endlessMaxCountScale, 1f + endlessCountGrowth * round);
            int Count(int baseCount) => Mathf.Max(1, Mathf.RoundToInt(baseCount * scale));
            float offset = UnityEngine.Random.Range(0f, 360f);

            // 4方向から
            for (int a = 0; a < 360; a += 90)
                SpawnEnemy(Count(4), offset + a, 0.7f, 0.1f);
            await UniTask.WaitUntil(() => parentTransform.childCount == 0, cancellationToken: cancellationToken);

            // 左右から時間差で
            SpawnEnemy(Count(8), offset - 90f, 0.6f, 0.15f);
            await UniTask.WaitForSeconds(1.5f, cancellationToken: cancellationToken);
            SpawnEnemy(Count(8), offset + 90f, 0.6f, 0.15f);
            await UniTask.WaitUntil(() => parentTransform.childCount <= 5, cancellationToken: cancellationToken);
            SpawnEnemy(Count(10), offset + 180f, 0.6f, 0.1f);
            await UniTask.WaitUntil(() => parentTransform.childCount == 0, cancellationToken: cancellationToken);

            // 周囲を囲む
            int perPoint = Mathf.Max(1, Mathf.RoundToInt(scale));
            for (int a = 0; a < 360; a += 20)
                SpawnEnemy(perPoint, offset + a, 0.7f, 0.03f);
            await UniTask.WaitUntil(() => parentTransform.childCount == 0, cancellationToken: cancellationToken);

            // ボス ＋ 取り巻き
            int bossCount = round + 1;
            for (int i = 0; i < bossCount; i++)
            {
                float angle = offset + 360f * i / bossCount;
                SummonBoss(1, angle, 0.5f, 0.06f);
            }
            await UniTask.WaitForSeconds(10f, cancellationToken: cancellationToken);
            SpawnEnemy(Count(5), 0f, 0f, 0.6f);
            await UniTask.WaitUntil(() => parentTransform.childCount == 0, cancellationToken: cancellationToken);
        }
    }

    public void SpawnEnemy(int count = 5, float angle = 0f, float distance = 1f, float spread = 0f)
    {
        if (!isActiveAndEnabled || lifecycleCancellation == null || lifecycleCancellation.IsCancellationRequested) return;

        for (int i = 0; i < count; i++)
        {
            Vector3 spawnPosition = GetSpawnPosition(angle, distance, spread, spawnPoint != null ? spawnPoint.position.y : 0f);
            Quaternion spawnRotation = GetCenterFacingRotation(spawnPosition);
            BobEnemyController enemy = Instantiate(enemyPrefab, spawnPosition, spawnRotation).GetComponent<BobEnemyController>();
            if (enemy != null)
            {
                enemy.gameObject.AddComponent<BobSkyfallSpawn>().BeginFall(
                    spawnPosition, skyfallHeight, skyfallDuration, landingWarningRadius);
            }
            if (enemy == null) continue;
            enemy.target = target;
            enemy.sendScore.Subscribe(score => scoreManager.AddScore(score)).AddTo(this);
            enemy.sendSpecialMeter.Subscribe(specialMeter => scoreManager.AddSpecialMeter(specialMeter)).AddTo(this);
            enemy.transform.SetParent(parentTransform, true);
        }
    }


    public void SummonBoss(int count = 1, float angle = 0f, float distance = 1f, float spread = 0f)
    {
        if (lifecycleCancellation == null || lifecycleCancellation.IsCancellationRequested) return;
        if (boss1Prefab == null || target == null) return;
        if (count <= 0) return;

        activeBosses.RemoveAll(boss => boss == null);

        BobCameraController cameraController = FindObjectOfType<BobCameraController>();
        BobPlayerController playerController = target.GetComponent<BobPlayerController>();
        for (int i = 0; i < count; i++)
        {
            float spawnHeight = Mathf.Max(0f, target.position.y - 1f);
            Vector3 position = GetSpawnPosition(angle, distance, spread, spawnHeight);
            GameObject bossObject = Instantiate(boss1Prefab, position, GetCenterFacingRotation(position));
            bossObject.AddComponent<BobSkyfallSpawn>().BeginFall(
                position, skyfallHeight, skyfallDuration, landingWarningRadius);
            BobMiniBossController boss = bossObject.GetComponent<BobMiniBossController>();
            if (boss == null) boss = bossObject.AddComponent<BobMiniBossController>();
            activeBosses.Add(boss);
            boss.sendScore.Subscribe(score => scoreManager.AddScore(score)).AddTo(this);
            boss.sendSpecialMeter.Subscribe(specialMeter => scoreManager.AddSpecialMeter(specialMeter)).AddTo(this);
            boss.Initialize(target, bossMissilePrefab, bossExplosionPrefab, playerController, cameraController,
                () => OnBossDefeated(boss));
            if (playerController != null) playerController.SetBossActive(true);
            if (cameraController != null && activeBosses.Count == 1)
                cameraController.SetBossTarget(bossObject.transform);
            bossObject.transform.SetParent(parentTransform, true);
        }
    }


    private void OnBossDefeated(BobMiniBossController defeatedBoss)
    {
        activeBosses.Remove(defeatedBoss);
        activeBosses.RemoveAll(boss => boss == null);

        if (activeBosses.Count == 0)
        {
            target.GetComponent<BobPlayerController>()?.SetBossActive(false);
            FindObjectOfType<BobCameraController>()?.SetBossTarget(null);
        }
        else
        {
            FindObjectOfType<BobCameraController>()?.SetBossTarget(activeBosses[0].transform);
        }
    }

    private static Quaternion GetCenterFacingRotation(Vector3 position)
    {
        Vector3 directionToCenter = new Vector3(-position.x, 0f, -position.z);
        return directionToCenter.sqrMagnitude > 0.001f
            ? Quaternion.LookRotation(directionToCenter)
            : Quaternion.identity;
    }

    private Vector3 GetSpawnPosition(float angle, float distance, float spread, float height)
    {
        // Angle is measured clockwise from the arena's 12 o'clock direction.
        float radians = angle * Mathf.Deg2Rad;
        Vector2 direction = new Vector2(Mathf.Sin(radians), Mathf.Cos(radians));
        float radius = arenaRadius * Mathf.Clamp01(distance);
        Vector2 position = direction * radius;

        // Spread is a 0..1 fraction of arenaRadius, applied as a random scatter.
        float scatterRadius = arenaRadius * Mathf.Clamp01(spread);
        if (scatterRadius > 0f)
            position += UnityEngine.Random.insideUnitCircle * scatterRadius;

        if (position.sqrMagnitude > arenaRadius * arenaRadius)
            position = position.normalized * arenaRadius;

        return new Vector3(position.x, height, position.y);
    }
}

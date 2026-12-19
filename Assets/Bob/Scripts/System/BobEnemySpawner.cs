using Cysharp.Threading.Tasks;
using UnityEngine;
using R3;

public class BobEnemySpawner : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private int numberOfEnemies = 5;
    [SerializeField] private int numberOfBosses = 1;
    [SerializeField] private BobScoreManager scoreManager;
    [SerializeField] private GameObject boss1Prefab;
    [SerializeField] private GameObject bossMissilePrefab;
    [SerializeField] private GameObject bossExplosionPrefab;
    private BobMiniBossController activeBoss;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        SpawnEnemy(numberOfEnemies);
        SummonBoss(numberOfBosses);
    }

    public void SpawnEnemy(int count = 5)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 spawnPosition = spawnPoint.position + new Vector3(Random.Range(-10f, 10f), 0f, Random.Range(-10f, 10f));
            BobEnemyController enemy = Instantiate(enemyPrefab, spawnPosition, Quaternion.identity).GetComponent<BobEnemyController>();
            enemy.target = target;
            enemy.sendScore.Subscribe(score => scoreManager.AddScore(score)).AddTo(this);
            enemy.sendSpecialMeter.Subscribe(specialMeter => scoreManager.AddSpecialMeter(specialMeter)).AddTo(this);
        }
    }

    public void SummonBoss(int count = 1)
    {
        if (boss1Prefab == null || target == null) return;
        if (activeBoss != null) return;

        BobCameraController cameraController = FindObjectOfType<BobCameraController>();
        BobPlayerController playerController = target.GetComponent<BobPlayerController>();
        for (int i = 0; i < count; i++)
        {
            Vector3 position = spawnPoint != null ? spawnPoint.position : target.position + Vector3.forward * 12f;
            position.y = Mathf.Max(0f, target.position.y - 1f);
            GameObject bossObject = Instantiate(boss1Prefab, position, Quaternion.identity);
            activeBoss = bossObject.GetComponent<BobMiniBossController>();
            if (activeBoss == null) activeBoss = bossObject.AddComponent<BobMiniBossController>();
            activeBoss.Initialize(target, bossMissilePrefab, bossExplosionPrefab, playerController, cameraController, OnBossDefeated);
            if (playerController != null) playerController.SetBossActive(true);
            if (cameraController != null) cameraController.SetBossTarget(bossObject.transform);
        }
    }

    private void OnBossDefeated()
    {
        activeBoss = null;
    }
}

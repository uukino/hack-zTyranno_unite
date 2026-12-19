using Cysharp.Threading.Tasks;
using UnityEngine;
using R3;

public class BobEnemySpawner : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private int numberOfEnemies = 5;
    [SerializeField] private BobScoreManager scoreManager;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        SpawnEnemy(numberOfEnemies);
    }

    public void SpawnEnemy(int count = 5)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 spawnPosition = spawnPoint.position + new Vector3(Random.Range(-10f, 10f), 0f, Random.Range(-10f, 10f));
            BobEnemyController enemy = Instantiate(enemyPrefab, spawnPosition, Quaternion.identity).GetComponent<BobEnemyController>();
            enemy.target = target;
            enemy.sendScore.Subscribe(score => scoreManager.AddScore(score)).AddTo(this);
        }
    }
}

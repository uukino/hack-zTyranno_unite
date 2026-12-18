using UnityEngine;

public class BobEnemySpawner : MonoBehaviour
{
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private int numberOfEnemies = 5;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        for (int i = 0; i < numberOfEnemies; i++)
        {
            Vector3 spawnPosition = spawnPoint.position + new Vector3(Random.Range(-10f, 10f), 0f, Random.Range(-10f, 10f));
            Instantiate(enemyPrefab, spawnPosition, Quaternion.identity);
        }
    }

    public void SpawnEnemy(int count = 5)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 spawnPosition = spawnPoint.position + new Vector3(Random.Range(-10f, 10f), 0f, Random.Range(-10f, 10f));
            Instantiate(enemyPrefab, spawnPosition, Quaternion.identity);
        }
    }
}

using UnityEngine;

namespace Level_1
{
    public class ObstaclesSpawner : MonoBehaviour
    {
    [SerializeField] Transform player;
    [SerializeField] GameObject obstaclePrefab;
    [SerializeField] GameObject[] spawnPoints;

    [SerializeField] float spawnDistance = 30f;
    [SerializeField] float distanceBetweenObstacles = 10f;
    [SerializeField] float maxLength = 200f;

    float nextSpawnZ;

    void Start()
    {
        nextSpawnZ = player.position.z + spawnDistance;
    }

    void Update()
    {
        if (player.position.z >= nextSpawnZ - spawnDistance &&
            nextSpawnZ <= maxLength)
        {
            SpawnObstacle();
            nextSpawnZ += distanceBetweenObstacles;
        }
    }

    void SpawnObstacle()
    {
        int spawnSide = Random.Range(0, 3);
        Vector3 spawnPos = new Vector3(spawnPoints[spawnSide].transform.position.x, 1.49959f, nextSpawnZ);

        Instantiate(obstaclePrefab, spawnPos, Quaternion.identity);
    }
    }
}

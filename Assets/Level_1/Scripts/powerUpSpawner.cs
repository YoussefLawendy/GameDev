using UnityEngine;

namespace Level_1
{
    public class powerUpSpawner : MonoBehaviour
    {
    [SerializeField] GameObject[] powerUpPrefabs;
    [SerializeField] Transform[] powerUpSpawnPoints;

    private void OnEnable()
    {
        SpawnRandomPowerUp();
    }

    void SpawnRandomPowerUp()
    {
        if (powerUpPrefabs.Length == 0 || powerUpSpawnPoints.Length == 0)
            return;

        int powerUpIndex = Random.Range(0, powerUpPrefabs.Length);
        int spawnIndex = Random.Range(0, powerUpSpawnPoints.Length);

        Instantiate(
            powerUpPrefabs[powerUpIndex],
            powerUpSpawnPoints[spawnIndex].position,
            powerUpSpawnPoints[spawnIndex].rotation,
            transform
        );
    }
    }
}

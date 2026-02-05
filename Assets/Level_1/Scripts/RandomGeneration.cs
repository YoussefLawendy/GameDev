using UnityEngine;
using System.Collections;
using System.Collections.Generic;

namespace Level_1
{
    public class RandomGeneration : MonoBehaviour
    {
    [SerializeField] List<GameObject> gameList;
    [SerializeField] Transform player;
    [SerializeField] float prefabLength = 130f;

    [Header("Initial Spawn Points")]
    [SerializeField] Transform startPos;
    [SerializeField] Transform secondPos;

    float nextSpawnZ;

    Queue<GameObject> spawnedTiles = new Queue<GameObject>();

    private void Awake()
    {
        GameObject firstTile = Instantiate(gameList[0], startPos.position, Quaternion.identity);
        GameObject secondTile = Instantiate(gameList[1], secondPos.position, Quaternion.identity);

        spawnedTiles.Enqueue(firstTile);
        spawnedTiles.Enqueue(secondTile);

        nextSpawnZ = secondPos.position.z + prefabLength;
    }

    void Update()
    {
        if (player.position.z >= nextSpawnZ - prefabLength)
        {
            SpawnPrefab();
            nextSpawnZ += prefabLength;

            if (spawnedTiles.Count > 2)
            {
                GameObject oldTile = spawnedTiles.Dequeue();
                StartCoroutine(DisableAfterDelay(oldTile));
            }
        }
    }

    void SpawnPrefab()
    {
        int index = Random.Range(0, gameList.Count);

        Vector3 spawnPos = new Vector3(
            startPos.position.x,
            startPos.position.y,
            nextSpawnZ
        );

        GameObject newTile = Instantiate(gameList[index], spawnPos, Quaternion.identity);
        spawnedTiles.Enqueue(newTile);
    }

    IEnumerator DisableAfterDelay(GameObject tile)
    {
        yield return new WaitForSeconds(1f);

        if (tile != null)
            tile.SetActive(false);
    }
    }
}

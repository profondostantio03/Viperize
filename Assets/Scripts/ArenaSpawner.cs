using UnityEngine;

public class ArenaSpawner : MonoBehaviour
{
    public GameObject[] itemPrefabs;
    public Vector2 arenaHalfExtents = new Vector2(8.5f, 8.5f);
    public float spawnInterval = 2.5f;
    public int maxItemsInArena = 12;

    void Start()
    {
        InvokeRepeating(nameof(SpawnRandomItem), 1f, spawnInterval);
    }

    void SpawnRandomItem()
    {
        if (GameObject.FindGameObjectsWithTag("Item").Length >= maxItemsInArena)
            return;

        Vector2 randomPos = new Vector2(
            Random.Range(-arenaHalfExtents.x, arenaHalfExtents.x),
            Random.Range(-arenaHalfExtents.y, arenaHalfExtents.y)
        );

        GameObject chosenPrefab = itemPrefabs[Random.Range(0, itemPrefabs.Length)];
        Instantiate(chosenPrefab, randomPos, Quaternion.identity);
    }
}
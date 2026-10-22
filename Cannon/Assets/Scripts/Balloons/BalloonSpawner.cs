
using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

public class BalloonSpawner : MonoBehaviour
{
    [Serializable]
    public class BalloonSpawnEntry
    {
        public GameObject prefab;

        [Header("Spawn Settings")]
        public bool canSpawn = true;

        [Min(0f)]
        public float spawnWeight = 1f;

        [Header("Scale")]
        public float minScale = 0.8f;
        public float maxScale = 1.2f;
    }

    [Header("Balloon Prefabs")]
    [SerializeField]
    private List<BalloonSpawnEntry> balloons =
        new List<BalloonSpawnEntry>();

    [Header("Global Spawn Settings")]
    [SerializeField] private float spawnInterval = 2f;
    [SerializeField] private int maxBalloons = 20;
    [SerializeField] private bool spawnOnStart = true;

    private MeshFilter meshFilter;
    private int activeBalloons = 0;
    private Coroutine spawnCoroutine;

    private void Start()
    {
        meshFilter = GetComponent<MeshFilter>();

        if (meshFilter == null)
        {
            Debug.LogError("Spawner requires a MeshFilter!");
            enabled = false;
            return;
        }

        if (spawnOnStart)
            StartSpawning();
    }

    private IEnumerator SpawnRoutine()
    {
        while (true)
        {
            if (activeBalloons < maxBalloons)
                SpawnBalloon();

            yield return new WaitForSeconds(
                Mathf.Max(0.01f, spawnInterval)
            );
        }
    }

    private BalloonSpawnEntry GetRandomBalloon()
    {
        float totalWeight = 0f;

        foreach (var entry in balloons)
        {
            if (entry.canSpawn &&
                entry.prefab != null &&
                entry.spawnWeight > 0f)
            {
                totalWeight += entry.spawnWeight;
            }
        }

        if (totalWeight <= 0f)
            return null;

        float randomValue = UnityEngine.Random.Range(
            0f, totalWeight
        );

        foreach (var entry in balloons)
        {
            if (!entry.canSpawn ||
                entry.prefab == null ||
                entry.spawnWeight <= 0f)
                continue;

            randomValue -= entry.spawnWeight;

            if (randomValue <= 0f)
                return entry;
        }

        return null;
    }

    private void SpawnBalloon()
    {
        BalloonSpawnEntry entry = GetRandomBalloon();

        if (entry == null)
            return;

        Bounds bounds = meshFilter.sharedMesh.bounds;

        Vector3 localPosition = new Vector3(
            UnityEngine.Random.Range(
                bounds.min.x, bounds.max.x
            ),
            bounds.center.y,
            UnityEngine.Random.Range(
                bounds.min.z, bounds.max.z
            )
        );

        Vector3 spawnPosition =
            transform.TransformPoint(localPosition);

        GameObject balloon = Instantiate(
            entry.prefab,
            spawnPosition,
            Quaternion.identity
        );

        float scale = UnityEngine.Random.Range(
            entry.minScale,
            entry.maxScale
        );

        balloon.transform.localScale *= scale;

        activeBalloons++;

        BalloonMovement movement =
            balloon.GetComponent<BalloonMovement>();

        if (movement != null)
        {
            movement.OnBalloonDestroyed += () =>
            {
                activeBalloons--;
            };
        }
        else
        {
            Debug.LogWarning(
                $"Balloon {balloon.name} has no BalloonMovement!"
            );

            // Keep the count correct for prefabs without
            // a BalloonMovement component.
            activeBalloons--;
        }
    }

    public void StartSpawning()
    {
        if (spawnCoroutine != null)
            StopCoroutine(spawnCoroutine);

        spawnCoroutine = StartCoroutine(SpawnRoutine());
    }

    public void StopSpawning()
    {
        if (spawnCoroutine != null)
        {
            StopCoroutine(spawnCoroutine);
            spawnCoroutine = null;
        }
    }

    public void SetBalloonSpawnEnabled(
        int index, bool enabled
    )
    {
        if (index < 0 || index >= balloons.Count)
            return;

        balloons[index].canSpawn = enabled;
    }
}

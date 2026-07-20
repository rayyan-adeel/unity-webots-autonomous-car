using UnityEngine;
using System.Collections.Generic;

public class OncomingCarSpawner : MonoBehaviour
{
    [Header("Spawning")]
    public GameObject carPrefab;
    public Transform spawnPoint;
    public float spawnInterval = 8f;

    [Header("Car Config")]
    public float carSpeed = 5f;
    public float despawnX = -150f;
    public LayerMask carDetectionMask;

    [Header("Traffic Light Sync")]
    public TrafficLightController trafficLight;
    public TrafficStopZone stopZone;
    public CrosswalkZone crosswalkZone;
    public float stopLineX = 5f;

    [Header("Colors")]
    public Color[] possibleColors = new Color[]
    {
        new Color(0.2f, 0.4f, 0.9f),  // blue
        new Color(0.1f, 0.7f, 0.3f),  // green
        new Color(0.95f, 0.85f, 0.2f),// yellow
        new Color(0.6f, 0.6f, 0.6f),  // grey
        new Color(0.1f, 0.1f, 0.1f),  // black
        new Color(0.9f, 0.5f, 0.1f),  // orange
        new Color(0.7f, 0.2f, 0.6f),  // purple
    };

    private float timer = 0f;

    void Start()
    {
        // Spawn one immediately so the road isn't empty at start
        SpawnCar();
        timer = 0f;
    }

    void Update()
    {
        timer += Time.deltaTime;
        if (timer >= spawnInterval)
        {
            timer = 0f;
            SpawnCar();
        }
    }

    void SpawnCar()
    {
        if (carPrefab == null || spawnPoint == null)
        {
            Debug.LogWarning("[Spawner] Car prefab or spawn point not assigned.");
            return;
        }

        GameObject car = Instantiate(carPrefab, spawnPoint.position, Quaternion.Euler(0f, -90f, 0f));

        // Ensure it has an OncomingCar component
        var oncoming = car.GetComponent<OncomingCar>();
        if (oncoming == null)
            oncoming = car.AddComponent<OncomingCar>();

        // Ensure Rigidbody exists
        var carRb = car.GetComponent<Rigidbody>();
        if (carRb == null)
            carRb = car.AddComponent<Rigidbody>();
        carRb.useGravity = true;

        // Ensure BoxCollider exists for car-to-car detection
        var col = car.GetComponent<BoxCollider>();
        if (col == null)
        {
            col = car.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.5f, 0f);
            col.size = new Vector3(2f, 1f, 4f);
        }

        // Configure
        oncoming.speed = carSpeed;
        oncoming.despawnX = despawnX;
        oncoming.carDetectionMask = carDetectionMask;
        oncoming.trafficLight = trafficLight;
        oncoming.stopZone = stopZone;
        oncoming.stopLineX = stopLineX;
        oncoming.crosswalkZone = crosswalkZone;

        // Pick a random color
        if (possibleColors != null && possibleColors.Length > 0)
        {
            Color c = possibleColors[Random.Range(0, possibleColors.Length)];
            oncoming.SetColor(c);
        }

        Debug.Log($"[Spawner] Spawned oncoming car at {spawnPoint.position}");
    }
}
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Initializes the objects authored in the scene and spawns runtime hostages.
/// </summary>
public sealed class RescueGameBootstrap : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] private GameConfig config;
    [SerializeField] private int randomSeed;

    [Header("Scene references")]
    [SerializeField] private Transform environmentRoot;
    [SerializeField] private Transform groundTransform;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private RescueGameManager gameManager;
    [SerializeField] private ProjectilePool projectilePool;
    [SerializeField] private Camera topDownCamera;
    [SerializeField] private DeliveryZone deliveryZone;
    [SerializeField] private List<EnemyPatrolReference> enemyPatrols = new();
    [SerializeField] private Hostage[] sceneHostages = new Hostage[0];
    [SerializeField] private GameHud gameHud;

    [Header("Runtime hostage appearance")]
    [SerializeField] private Material hostageMaterial;

    private void Start()
    {
        if (!ValidateSceneReferences())
        {
            enabled = false;
            return;
        }

        if (randomSeed != 0) Random.InitState(randomSeed);
        Time.timeScale = 0f;
        GameState.Reset();

        gameManager.Initialize(config);
        ConfigurePlayer();
        ConfigureCamera();
        ConfigureDeliveryZone();
        projectilePool.Initialize(config);
        ConfigureEnemyPatrols();
        SpawnHostages();

        if (!gameHud.InitializeCurrentState(playerTransform.GetComponent<PlayerHealth>()))
            enabled = false;
    }

    private bool ValidateSceneReferences()
    {
        if (config == null || environmentRoot == null || groundTransform == null ||
            playerTransform == null || gameManager == null || projectilePool == null ||
            topDownCamera == null || deliveryZone == null || gameHud == null)
        {
            Debug.LogError("Assign the GameConfig and all scene references on RescueGameBootstrap.", this);
            return false;
        }

        if (groundTransform.GetComponent<Renderer>() == null ||
            playerTransform.GetComponent<PlayerHealth>() == null ||
            playerTransform.GetComponent<PlayerController>() == null ||
            playerTransform.GetComponent<HostageCarrier>() == null ||
            playerTransform.GetComponent<CharacterController>() == null)
        {
            Debug.LogError("Arena Ground needs a Renderer; Player needs PlayerHealth, PlayerController, HostageCarrier, and CharacterController.", this);
            return false;
        }

        BoxCollider homeCollider = deliveryZone.GetComponent<BoxCollider>();
        Rigidbody homeBody = deliveryZone.GetComponent<Rigidbody>();
        if (homeCollider == null || homeBody == null)
        {
            Debug.LogError("Home Delivery Zone needs its scene BoxCollider and Rigidbody references/components.", deliveryZone);
            return false;
        }

        if (enemyPatrols == null || enemyPatrols.Count != 4)
        {
            Debug.LogError($"Assign exactly four enemy patrol references. Found {enemyPatrols?.Count ?? 0}.", this);
            return false;
        }

        for (int i = 0; i < enemyPatrols.Count; i++)
        {
            EnemyPatrolReference patrol = enemyPatrols[i];
            if (patrol == null || patrol.EnemyAgent == null || patrol.PatrolRange == null)
            {
                Debug.LogError($"Enemy patrol reference {i} needs an EnemyAgent and LineRenderer.", this);
                return false;
            }
        }

        return true;
    }

    private void ConfigurePlayer()
    {
        PlayerHealth health = playerTransform.GetComponent<PlayerHealth>();
        PlayerController movement = playerTransform.GetComponent<PlayerController>();
        HostageCarrier carrier = playerTransform.GetComponent<HostageCarrier>();
        health.Initialize(config);
        movement.Initialize(config);
        carrier.Initialize(config, gameManager);
    }

    private void ConfigureCamera()
    {
        topDownCamera.orthographic = true;
        topDownCamera.orthographicSize = 21f;
        Bounds arenaBounds = groundTransform.GetComponent<Renderer>().bounds;
        Vector3 center = arenaBounds.center;
        topDownCamera.transform.SetPositionAndRotation(
            new Vector3(center.x, center.y + 34f, center.z), Quaternion.Euler(90f, 0f, 0f));
    }

    private void ConfigureDeliveryZone()
    {
        BoxCollider homeCollider = deliveryZone.GetComponent<BoxCollider>();
        homeCollider.isTrigger = true;
        homeCollider.center = new Vector3(0f, 4f, 0f);
        homeCollider.size = new Vector3(1f, 8f, 1f);

        Rigidbody homeBody = deliveryZone.GetComponent<Rigidbody>();
        homeBody.isKinematic = true;
        homeBody.useGravity = false;
    }

    private void ConfigureEnemyPatrols()
    {
        Bounds arenaBounds = groundTransform.GetComponent<Renderer>().bounds;
        Vector3[] zoneCenters = GetZoneCenters(arenaBounds);

        for (int i = 0; i < enemyPatrols.Count; i++)
        {
            EnemyPatrolReference patrol = enemyPatrols[i];
            EnemyAgent enemy = patrol.EnemyAgent;
            Vector3 center = zoneCenters[i];
            enemy.Initialize(config, playerTransform, projectilePool, center, config.PatrolRadius, config.PatrolRadius);
            enemy.transform.position = new Vector3(center.x, arenaBounds.max.y + 0.65f, center.z);
            ConfigureRangeRing(patrol.PatrolRange, center, config.PatrolRadius, arenaBounds.max.y);
        }
    }

    private void SpawnHostages()
    {
        List<Hostage> hostages = new List<Hostage>(sceneHostages ?? new Hostage[0]);
        hostages.RemoveAll(hostage => hostage == null);
        if (hostages.Count > config.MaximumHostages)
        {
            Debug.LogWarning("The scene has more hostages than GameConfig.MaximumHostages. Extra hostages are disabled.", this);
            for (int i = config.MaximumHostages; i < hostages.Count; i++) hostages[i].gameObject.SetActive(false);
            hostages.RemoveRange(config.MaximumHostages, hostages.Count - config.MaximumHostages);
        }

        Hostage template = hostages.Count > 0 ? hostages[0] : null;
        List<Vector3> occupiedPositions = new List<Vector3>(config.MaximumHostages);
        Bounds arenaBounds = groundTransform.GetComponent<Renderer>().bounds;
        Vector3[] zoneCenters = GetZoneCenters(arenaBounds);
        int guaranteedZoneCount = Mathf.Min(zoneCenters.Length, config.MaximumHostages);

        for (int i = 0; i < config.MaximumHostages; i++)
        {
            int zoneIndex = i < guaranteedZoneCount ? i : Random.Range(0, zoneCenters.Length);
            if (!TryFindHostagePosition(zoneCenters[zoneIndex], occupiedPositions, arenaBounds, out Vector3 position))
            {
                Debug.LogError("Could not find a clear spawn point for all configured hostages.", this);
                return;
            }

            Hostage hostage = i < hostages.Count ? hostages[i] : CreateHostage(template);
            Transform hostageTransform = hostage.transform;
            hostage.name = "Hostage";
            if (hostageTransform.parent != environmentRoot)
                hostageTransform.SetParent(environmentRoot, true);
            hostageTransform.position = position;
            hostage.gameObject.SetActive(true);
            ConfigureHostageCollider(hostage.gameObject);
            occupiedPositions.Add(position);
            if (i >= hostages.Count) hostages.Add(hostage);
        }
    }

    private Hostage CreateHostage(Hostage template)
    {
        GameObject hostageObject;
        if (template != null)
        {
            hostageObject = Instantiate(template.gameObject, environmentRoot);
        }
        else
        {
            hostageObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            hostageObject.transform.localScale = Vector3.one * 0.65f;
            Renderer hostageRenderer = hostageObject.GetComponent<Renderer>();
            if (hostageRenderer != null && hostageMaterial != null)
                hostageRenderer.sharedMaterial = hostageMaterial;
            hostageObject.AddComponent<Hostage>();
        }

        return hostageObject.GetComponent<Hostage>();
    }

    private bool TryFindHostagePosition(Vector3 zoneCenter, List<Vector3> occupiedPositions,
        Bounds arenaBounds, out Vector3 result)
    {
        for (int attempt = 0; attempt < 100; attempt++)
        {
            Vector2 offset = Random.insideUnitCircle * Mathf.Max(0.5f, config.PatrolRadius - 1f);
            Vector3 candidate = zoneCenter + new Vector3(offset.x, 0.65f, offset.y);
            if (IsValidHostagePosition(candidate, zoneCenter, occupiedPositions, arenaBounds))
            {
                result = candidate;
                return true;
            }
        }

        for (int x = -2; x <= 2; x++)
        for (int z = -2; z <= 2; z++)
        {
            Vector2 offset = new Vector2(x * 1.3f, z * 1.3f);
            if (offset.magnitude > config.PatrolRadius - 0.5f) continue;
            Vector3 candidate = zoneCenter + new Vector3(offset.x, 0.65f, offset.y);
            if (IsValidHostagePosition(candidate, zoneCenter, occupiedPositions, arenaBounds))
            {
                result = candidate;
                return true;
            }
        }

        result = default;
        return false;
    }

    private static bool IsValidHostagePosition(Vector3 point, Vector3 zoneCenter,
        List<Vector3> occupiedPositions, Bounds arenaBounds)
    {
        if (point.x < arenaBounds.min.x || point.x > arenaBounds.max.x ||
            point.z < arenaBounds.min.z || point.z > arenaBounds.max.z ||
            Vector3.Distance(point, zoneCenter + Vector3.up * 0.65f) <= 1.5f)
            return false;

        foreach (Vector3 occupied in occupiedPositions)
            if (Vector3.Distance(point, occupied) < 0.9f)
                return false;

        return true;
    }

    private static Vector3[] GetZoneCenters(Bounds bounds)
    {
        float x = Mathf.Max(1f, bounds.extents.x - 5f);
        float z = Mathf.Max(1f, bounds.extents.z - 5f);
        return new[]
        {
            bounds.center + new Vector3(-x, 0f, z),
            bounds.center + new Vector3(x, 0f, z),
            bounds.center + new Vector3(-x, 0f, -z),
            bounds.center + new Vector3(x, 0f, -z)
        };
    }

    private static void ConfigureRangeRing(LineRenderer line, Vector3 center, float radius, float groundTop)
    {
        line.transform.SetPositionAndRotation(
            new Vector3(center.x, groundTop + 0.035f, center.z), Quaternion.identity);
        line.useWorldSpace = false;
        line.loop = true;
        line.positionCount = 64;
        line.startWidth = 0.08f;
        line.endWidth = 0.08f;
        for (int i = 0; i < line.positionCount; i++)
        {
            float angle = i * Mathf.PI * 2f / line.positionCount;
            line.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
        }
    }

    private static void ConfigureHostageCollider(GameObject hostage)
    {
        SphereCollider collider = hostage.GetComponent<SphereCollider>();
        if (collider == null) collider = hostage.AddComponent<SphereCollider>();
        collider.isTrigger = true;

        Rigidbody body = hostage.GetComponent<Rigidbody>();
        if (body == null) body = hostage.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
    }
}

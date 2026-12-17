using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Scene composition root. Reuses scene-authored objects and creates only missing pieces.
/// </summary>
public sealed class RescueGameBootstrap : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] private GameConfig config;
    [SerializeField] private int randomSeed;

    [Header("Optional scene references")]
    [SerializeField] private Transform environmentRoot;
    [SerializeField] private Transform groundTransform;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private RescueGameManager gameManager;
    [SerializeField] private ProjectilePool projectilePool;
    [SerializeField] private Camera topDownCamera;
    [SerializeField] private Light arenaLight;
    [SerializeField] private DeliveryZone deliveryZone;
    [SerializeField] private List<EnemyPatrolReference> enemyPatrols = new();
    [SerializeField] private Hostage[] sceneHostages = new Hostage[0];
    [SerializeField] private GameHud gameHud;

    [Header("Shared material assets")]
    [SerializeField] private Material groundMaterial;
    [SerializeField] private Material playerMaterial;
    [SerializeField] private Material enemyMaterial;
    [SerializeField] private Material hostageMaterial;
    [SerializeField] private Material homeMaterial;
    [SerializeField] private Material rangeMaterial;

    private void Start()
    {
        if (config == null)
        {
            Debug.LogError("RescueGameBootstrap needs a GameConfig asset.", this);
            enabled = false;
            return;
        }

        if (randomSeed != 0) Random.InitState(randomSeed);
        Time.timeScale = 0f;
        GameState.Reset();
        EnsureGround();
        ConfigureCamera();
        EnsureLighting();
        EnsureGameManager();
        EnsurePlayer();
        EnsureProjectilePool();
        EnsureDeliveryZone();
        EnsureEnemies();
        EnsureHostages();
        if (gameHud == null)
        {
            Debug.LogError("RescueGameBootstrap needs the scene GameHud reference assigned.", this);
            enabled = false;
            return;
        }

        if (!gameHud.InitializeCurrentState(playerTransform.GetComponent<PlayerHealth>()))
        {
            enabled = false;
        }
    }

    private void EnsureGround()
    {
        if (groundTransform != null) return;

        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "Arena Ground";
        ground.transform.position = new Vector3(0f, -0.3f, 0f);
        ground.transform.localScale = new Vector3(36f, 0.6f, 36f);
        ApplyMaterial(ground, groundMaterial);
        if (environmentRoot != null) ground.transform.SetParent(environmentRoot, true);
        groundTransform = ground.transform;
    }

    private void ConfigureCamera()
    {
        if (topDownCamera == null)
        {
            GameObject cameraObject = gameObject;
            if (GetComponent<Camera>() == null) gameObject.AddComponent<Camera>();
            cameraObject.tag = "MainCamera";
            topDownCamera = cameraObject.GetComponent<Camera>();
        }

        topDownCamera.orthographic = true;
        topDownCamera.orthographicSize = 21f;
        Vector3 center = GetArenaBounds().center;
        topDownCamera.transform.SetPositionAndRotation(
            new Vector3(center.x, center.y + 34f, center.z), Quaternion.Euler(90f, 0f, 0f));
    }

    private void EnsureLighting()
    {
        if (arenaLight != null) return;

        GameObject lightObject = new GameObject("Arena Light");
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;
        lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        arenaLight = light;
    }

    private void EnsureGameManager()
    {
        if (gameManager == null)
            gameManager = new GameObject("Rescue Game Manager").AddComponent<RescueGameManager>();
        gameManager.Initialize(config);
    }

    private void EnsurePlayer()
    {
        if (playerTransform == null)
        {
            GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Player";
            player.tag = "Player";
            player.transform.position = new Vector3(GetArenaBounds().center.x, 1f, GetArenaBounds().center.z);
            Destroy(player.GetComponent<CapsuleCollider>());
            CharacterController controller = player.AddComponent<CharacterController>();
            controller.height = 2f;
            controller.radius = 0.48f;
            ApplyMaterial(player, playerMaterial);
            playerTransform = player.transform;
            if (environmentRoot != null) playerTransform.SetParent(environmentRoot, true);
        }

        GameObject playerObject = playerTransform.gameObject;
        playerObject.tag = "Player";
        PlayerHealth health = GetOrAdd<PlayerHealth>(playerObject);
        PlayerController movement = GetOrAdd<PlayerController>(playerObject);
        HostageCarrier carrier = GetOrAdd<HostageCarrier>(playerObject);
        health.Initialize(config);
        movement.Initialize(config);
        carrier.Initialize(config, gameManager);
    }

    private void EnsureProjectilePool()
    {
        if (projectilePool == null)
            projectilePool = new GameObject("Projectile Pool").AddComponent<ProjectilePool>();
        projectilePool.Initialize(config);
    }

    private void EnsureDeliveryZone()
    {
        if (deliveryZone != null)
        {
            BoxCollider existingCollider = deliveryZone.GetComponent<BoxCollider>();
            if (existingCollider != null)
            {
                existingCollider.isTrigger = true;
                existingCollider.center = new Vector3(0f, 2f, 0f);
                existingCollider.size = new Vector3(1f, 4f, 1f);
            }
            Rigidbody existingBody = deliveryZone.GetComponent<Rigidbody>();
            if (existingBody == null) existingBody = deliveryZone.gameObject.AddComponent<Rigidbody>();
            existingBody.isKinematic = true;
            existingBody.useGravity = false;
            return;
        }

        GameObject home = GameObject.CreatePrimitive(PrimitiveType.Cube);
        home.name = "Home Delivery Zone";
        home.transform.position = GetArenaBounds().center + new Vector3(-14.8f, 0.12f, 0f);
        home.transform.localScale = new Vector3(5f, 0.25f, 7f);
        ApplyMaterial(home, homeMaterial);
        BoxCollider collider = home.GetComponent<BoxCollider>();
        collider.isTrigger = true;
        Rigidbody body = home.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        home.AddComponent<DeliveryZone>();
        if (environmentRoot != null) home.transform.SetParent(environmentRoot, true);
    }

    private void EnsureEnemies()
    {
        Bounds bounds = GetArenaBounds();
        Vector3[] centers = GetZoneCenters(bounds);
        if (enemyPatrols == null || enemyPatrols.Count != centers.Length)
            Debug.LogError($"RescueGameBootstrap has {enemyPatrols?.Count ?? 0} enemy patrol entries; this scene needs exactly {centers.Length}.", this);

        int configuredCount = Mathf.Min(enemyPatrols?.Count ?? 0, centers.Length);
        for (int i = 0; i < configuredCount; i++)
        {
            EnemyPatrolReference patrol = enemyPatrols[i];
            if (patrol == null || patrol.EnemyAgent == null || patrol.PatrolRange == null)
            {
                Debug.LogError($"Enemy patrol entry {i} needs both an EnemyAgent and its LineRenderer reference.", this);
                continue;
            }

            EnemyAgent enemy = patrol.EnemyAgent;
            enemy.Initialize(config, playerTransform, projectilePool, centers[i], config.PatrolRadius, config.PatrolRadius);
            enemy.transform.position = new Vector3(centers[i].x, bounds.max.y + 0.65f, centers[i].z);
            ConfigureRangeRing(patrol.PatrolRange, centers[i], config.PatrolRadius, bounds.max.y);
        }
    }

    private void EnsureHostages()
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
        List<Vector3> occupied = new List<Vector3>(config.MaximumHostages);
        Vector3[] centers = GetZoneCenters(GetArenaBounds());
        int guaranteedZoneCount = Mathf.Min(centers.Length, config.MaximumHostages);

        for (int i = 0; i < config.MaximumHostages; i++)
        {
            int zoneIndex = i < guaranteedZoneCount ? i : Random.Range(0, centers.Length);
            Vector3 zoneCenter = centers[zoneIndex];
            Vector3 position;
            if (!TryFindHostagePosition(zoneCenter, occupied, out position))
            {
                Debug.LogError("Could not find a clear spawn point for all configured hostages.", this);
                break;
            }

            Hostage hostage = i < hostages.Count
                ? hostages[i]
                : CreateHostage(template);
            GameObject hostageObject = hostage.gameObject;
            hostageObject.name = "Hostage";
            if (environmentRoot != null && hostageObject.transform.parent != environmentRoot)
                hostageObject.transform.SetParent(environmentRoot, true);
            hostageObject.transform.position = position;
            hostageObject.SetActive(true);
            ConfigureHostageCollider(hostageObject);
            occupied.Add(position);
            if (i >= hostages.Count) hostages.Add(hostage);
        }
    }

    private Hostage CreateHostage(Hostage template)
    {
        GameObject hostageObject = template != null
            ? Instantiate(template.gameObject, environmentRoot)
            : CreateHostagePrimitive();
        return hostageObject.GetComponent<Hostage>();
    }

    private GameObject CreateHostagePrimitive()
    {
        GameObject hostage = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        hostage.transform.localScale = Vector3.one * 0.65f;
        Renderer renderer = hostage.GetComponent<Renderer>();
        if (renderer != null && hostageMaterial != null) renderer.sharedMaterial = hostageMaterial;
        hostage.AddComponent<Hostage>();
        return hostage;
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

    private bool TryFindHostagePosition(Vector3 center, List<Vector3> occupied, out Vector3 result)
    {
        Bounds arena = GetArenaBounds();
        for (int attempt = 0; attempt < 100; attempt++)
        {
            Vector2 offset = Random.insideUnitCircle * Mathf.Max(0.5f, config.PatrolRadius - 1f);
            Vector3 candidate = center + new Vector3(offset.x, 0.65f, offset.y);
            if (IsValidHostagePosition(candidate, center, arena, occupied))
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
                Vector3 candidate = center + new Vector3(offset.x, 0.65f, offset.y);
                if (IsValidHostagePosition(candidate, center, arena, occupied))
                {
                    result = candidate;
                    return true;
                }
            }

        result = default;
        return false;
    }

    private static bool IsValidHostagePosition(Vector3 point, Vector3 center, Bounds arena, List<Vector3> occupied)
    {
        if (point.x < arena.min.x || point.x > arena.max.x ||
            point.z < arena.min.z || point.z > arena.max.z ||
            Vector3.Distance(point, center + Vector3.up * 0.65f) <= 1.5f) return false;
        foreach (Vector3 other in occupied)
            if (Vector3.Distance(point, other) < 0.9f) return false;
        return true;
    }

    private Bounds GetArenaBounds()
    {
        Renderer groundRenderer = groundTransform != null ? groundTransform.GetComponent<Renderer>() : null;
        return groundRenderer != null ? groundRenderer.bounds : new Bounds(Vector3.zero, new Vector3(36f, 1f, 36f));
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
        if (line == null) return;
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

    private static T GetOrAdd<T>(GameObject target) where T : Component
    {
        T component = target.GetComponent<T>();
        return component != null ? component : target.AddComponent<T>();
    }

    private static void ApplyMaterial(GameObject target, Material material)
    {
        if (target == null || material == null) return;
        Renderer targetRenderer = target.GetComponent<Renderer>();
        if (targetRenderer != null) targetRenderer.sharedMaterial = material;
    }

}

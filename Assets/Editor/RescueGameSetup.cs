using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.IO;

public static class RescueGameSetup
{
    [InitializeOnLoadMethod]
    private static void SetupAfterImport()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            const string configPath = "Assets/Settings/RescueGameConfig.asset";
            RescueGameBootstrap bootstrap = Object.FindFirstObjectByType<RescueGameBootstrap>();
            if (AssetDatabase.LoadAssetAtPath<GameConfig>(configPath) == null ||
                bootstrap == null)
                Setup();
            ProjectilePool pool = Object.FindFirstObjectByType<ProjectilePool>();
            bool poolMaterialMissing = pool != null &&
                new SerializedObject(pool).FindProperty("projectileMaterial").objectReferenceValue == null;
            if (AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Player.mat") == null || poolMaterialMissing)
                CreateAndAssignMaterials();
            FixHealthBarLayout();
        };
    }

    [MenuItem("Tools/Rescue Game/Fix Health Bar Layout")]
    public static void FixHealthBarLayout()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        GameObject hud = GameObject.Find("Game HUD");
        Transform fillTransform = hud != null ? hud.transform.Find("Health Background/Health Fill") : null;
        if (fillTransform == null) return;

        RectTransform fill = fillTransform.GetComponent<RectTransform>();
        if (fill == null) return;
        bool needsFix = fill.anchorMin != Vector2.zero || fill.anchorMax != Vector2.one ||
                        fill.offsetMin != Vector2.zero || fill.offsetMax != Vector2.zero ||
                        fill.sizeDelta != Vector2.zero || fill.pivot != new Vector2(0f, 0.5f);
        if (!needsFix) return;

        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.pivot = new Vector2(0f, 0.5f);
        fill.anchoredPosition = Vector2.zero;
        fill.sizeDelta = Vector2.zero;
        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;
        EditorUtility.SetDirty(fill);

        Image image = fill.GetComponent<Image>();
        if (image != null)
        {
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            image.fillAmount = 1f;
            EditorUtility.SetDirty(image);
        }

        Scene scene = SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Health bar fill anchors and offsets corrected.");
    }

    [MenuItem("Tools/Rescue Game/Create and Assign Materials")]
    public static void CreateAndAssignMaterials()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        if (!AssetDatabase.IsValidFolder("Assets/Materials"))
            AssetDatabase.CreateFolder("Assets", "Materials");

        Material ground = GetOrCreateMaterial("Assets/Materials/ArenaGround.mat", "Universal Render Pipeline/Lit", new Color(0.32f, 0.42f, 0.34f));
        Material player = GetOrCreateMaterial("Assets/Materials/Player.mat", "Universal Render Pipeline/Lit", new Color(0.62f, 0.9f, 0.2f));
        Material enemy = GetOrCreateMaterial("Assets/Materials/Enemy.mat", "Universal Render Pipeline/Lit", new Color(0.85f, 0.12f, 0.12f));
        Material hostage = GetOrCreateMaterial("Assets/Materials/Hostage.mat", "Universal Render Pipeline/Lit", new Color(0.08f, 0.38f, 1f));
        Material home = GetOrCreateMaterial("Assets/Materials/Home.mat", "Universal Render Pipeline/Lit", new Color(0.12f, 0.58f, 0.9f));
        Material projectile = GetOrCreateMaterial("Assets/Materials/Projectile.mat", "Universal Render Pipeline/Lit", new Color(1f, 0.3f, 0.08f));
        Material patrolRange = GetOrCreateMaterial("Assets/Materials/PatrolRange.mat", "Sprites/Default", new Color(0.9f, 0.1f, 0.1f, 0.75f));

        AssignPrefabMaterial("Assets/Prefebs/Player.prefab", player);
        AssignPrefabMaterial("Assets/Prefebs/Hostage.prefab", hostage);

        Scene scene = SceneManager.GetActiveScene();
        AssignSceneObjectMaterial("Arena Ground", ground);
        AssignSceneObjectMaterial("Player", player);
        AssignSceneObjectMaterial("Home Delivery Zone", home);
        foreach (EnemyAgent agent in Object.FindObjectsByType<EnemyAgent>(FindObjectsSortMode.None))
            AssignRendererMaterial(agent.gameObject, enemy);
        foreach (Hostage item in Object.FindObjectsByType<Hostage>(FindObjectsSortMode.None))
            AssignRendererMaterial(item.gameObject, hostage);
        foreach (LineRenderer line in Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None))
            line.sharedMaterial = patrolRange;
        foreach (ProjectilePool pool in Object.FindObjectsByType<ProjectilePool>(FindObjectsSortMode.None))
        {
            SerializedObject serializedPool = new SerializedObject(pool);
            SetMaterial(serializedPool, "projectileMaterial", projectile);
            serializedPool.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pool);
        }

        RescueGameBootstrap bootstrap = Object.FindFirstObjectByType<RescueGameBootstrap>();
        if (bootstrap != null)
        {
            SerializedObject serialized = new SerializedObject(bootstrap);
            SetMaterial(serialized, "groundMaterial", ground);
            SetMaterial(serialized, "playerMaterial", player);
            SetMaterial(serialized, "enemyMaterial", enemy);
            SetMaterial(serialized, "hostageMaterial", hostage);
            SetMaterial(serialized, "homeMaterial", home);
            SetMaterial(serialized, "rangeMaterial", patrolRange);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(bootstrap);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Rescue game material assets created and assigned.");
    }

    private static Material GetOrCreateMaterial(string path, string shaderName, Color color)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new System.InvalidOperationException("Required shader not found: " + shaderName);
            material = new Material(shader);
            material.name = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(material, path);
        }
        material.color = color;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void AssignPrefabMaterial(string path, Material material)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return;
        GameObject prefabContents = PrefabUtility.LoadPrefabContents(path);
        AssignRendererMaterial(prefabContents, material);
        PrefabUtility.SaveAsPrefabAsset(prefabContents, path);
        PrefabUtility.UnloadPrefabContents(prefabContents);
    }

    private static void AssignSceneObjectMaterial(string objectName, Material material)
    {
        GameObject target = GameObject.Find(objectName);
        if (target != null) AssignRendererMaterial(target, material);
    }

    private static void AssignRendererMaterial(GameObject target, Material material)
    {
        Renderer renderer = target.GetComponent<Renderer>();
        if (renderer == null) renderer = target.GetComponentInChildren<Renderer>(true);
        if (renderer == null) return;
        renderer.sharedMaterial = material;
        EditorUtility.SetDirty(renderer);
    }

    private static void SetMaterial(SerializedObject serialized, string propertyName, Material material)
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property != null) property.objectReferenceValue = material;
    }

    [MenuItem("Tools/Rescue Game/Setup Sample Scene")]
    public static void Setup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Rescue Game scene setup can only run outside Play Mode.");
            return;
        }

        const string configPath = "Assets/Settings/RescueGameConfig.asset";
        GameConfig config = AssetDatabase.LoadAssetAtPath<GameConfig>(configPath);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            AssetDatabase.CreateAsset(config, configPath);
        }
        Scene scene = SceneManager.GetActiveScene();
        RescueGameBootstrap bootstrap = Object.FindFirstObjectByType<RescueGameBootstrap>();
        if (bootstrap == null)
            bootstrap = new GameObject("Bootstrap").AddComponent<RescueGameBootstrap>();
        SerializedObject serialized = new SerializedObject(bootstrap);
        serialized.FindProperty("config").objectReferenceValue = config;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Rescue game config and scene bootstrap are ready.");
    }
}

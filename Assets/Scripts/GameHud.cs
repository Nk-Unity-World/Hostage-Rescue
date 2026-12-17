using UnityEngine;
using UnityEngine.UI;

public sealed class GameHud : MonoBehaviour
{
    private static GameHud instance;
    [SerializeField] private Text rescueText;
    [SerializeField] private Text saveText;
    [SerializeField] private Text timerText;
    [SerializeField] private Image healthFill;
    [SerializeField] private GameObject healthBarRoot;
    [SerializeField] private GameObject endPanel;
    [SerializeField] private Text endLabel;
    private PlayerHealth trackedHealth;

    public static void Create(GameHud sceneHud)
    {
        if (sceneHud != null)
        {
            instance = sceneHud;
            return;
        }
        GameObject canvasObject = new GameObject("Game HUD");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasObject.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasObject.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1920, 1080);
        canvasObject.AddComponent<GraphicRaycaster>();
        instance = canvasObject.AddComponent<GameHud>();
        instance.Build(canvasObject.transform);
    }

    public static GameHud InitializeInScene(GameHud sceneHud)
    {
        Create(sceneHud);
        return instance;
    }

    public void InitializeCurrentState(PlayerHealth playerHealth)
    {
        if (trackedHealth != null) trackedHealth.HealthChanged -= SetHealth;
        trackedHealth = playerHealth;
        if (trackedHealth != null)
        {
            trackedHealth.HealthChanged -= SetHealth;
            trackedHealth.HealthChanged += SetHealth;
            SetHealth(trackedHealth.CurrentHealth, trackedHealth.MaximumHealth);
        }
        SetRescue(0);
        SetSave(0);
        SetTimer(0f);
        if (healthBarRoot != null) healthBarRoot.SetActive(true);
        if (endPanel != null) endPanel.SetActive(false);
    }

    private void OnEnable()
    {
        GameEvents.RescueScoreChanged += SetRescue;
        GameEvents.SaveScoreChanged += SetSave;
        GameEvents.TimerChanged += SetTimer;
        if (trackedHealth != null)
        {
            trackedHealth.HealthChanged -= SetHealth;
            trackedHealth.HealthChanged += SetHealth;
            SetHealth(trackedHealth.CurrentHealth, trackedHealth.MaximumHealth);
        }
    }
    private void OnDisable()
    {
        GameEvents.RescueScoreChanged -= SetRescue;
        GameEvents.SaveScoreChanged -= SetSave;
        GameEvents.TimerChanged -= SetTimer;
        if (trackedHealth != null) trackedHealth.HealthChanged -= SetHealth;
    }

    private void Build(Transform root)
    {
        rescueText = Label(root, "Rescue Score: 0", new Vector2(0.37f, 0.93f), new Vector2(0.18f, 0.055f), 26, TextAnchor.MiddleCenter);
        saveText = Label(root, "Save Score: 0", new Vector2(0.63f, 0.93f), new Vector2(0.18f, 0.055f), 26, TextAnchor.MiddleCenter);
        timerText = Label(root, "Time: 00:00", new Vector2(0.5f, 0.865f), new Vector2(0.22f, 0.045f), 22, TextAnchor.MiddleCenter);
        RectTransform bar = Rect(root, "Health Background", new Vector2(0.5f, 0.79f), new Vector2(0.36f, 0.035f));
        healthBarRoot = bar.gameObject;
        bar.GetComponent<Image>().color = new Color(0.18f, 0.18f, 0.18f, 0.85f);
        GameObject fillObject = new GameObject("Health Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        fillObject.transform.SetParent(bar, false);
        RectTransform fill = fillObject.GetComponent<RectTransform>();
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.pivot = new Vector2(0f, 0.5f);
        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;
        healthFill = fillObject.GetComponent<Image>(); healthFill.color = new Color(0.45f, 1f, 0.2f);
        healthFill.type = Image.Type.Filled; healthFill.fillMethod = Image.FillMethod.Horizontal;
        endPanel = new GameObject("End Popup"); endPanel.transform.SetParent(root, false);
        RectTransform panelRect = endPanel.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f); panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(500, 220);
        Image panelImage = endPanel.AddComponent<Image>(); panelImage.color = new Color(0.05f, 0.05f, 0.05f, 0.92f);
        endLabel = Label(endPanel.transform, "", new Vector2(0.5f, 0.5f), new Vector2(0.9f, 0.75f), 44, TextAnchor.MiddleCenter);
        endPanel.SetActive(false);
    }

    private static Text Label(Transform parent, string value, Vector2 anchor, Vector2 size, int fontSize, TextAnchor alignment)
    {
        GameObject item = new GameObject(value + " Label"); item.transform.SetParent(parent, false);
        RectTransform rect = item.AddComponent<RectTransform>(); rect.anchorMin = anchor; rect.anchorMax = anchor;
        rect.anchoredPosition = Vector2.zero; rect.sizeDelta = new Vector2(Screen.width * size.x, Screen.height * size.y);
        Text text = item.AddComponent<Text>(); text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = value; text.fontSize = fontSize; text.color = Color.white; text.alignment = alignment;
        text.horizontalOverflow = HorizontalWrapMode.Overflow; text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }
    private static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 size)
    {
        GameObject item = new GameObject(name); item.transform.SetParent(parent, false);
        RectTransform rect = item.AddComponent<RectTransform>(); rect.anchorMin = anchor; rect.anchorMax = anchor;
        rect.anchoredPosition = Vector2.zero; rect.sizeDelta = new Vector2(Screen.width * size.x, Screen.height * size.y);
        item.AddComponent<Image>(); return rect;
    }
    private void SetRescue(int value) { if (rescueText != null) rescueText.text = "Rescue Score: " + value; }
    private void SetSave(int value) { if (saveText != null) saveText.text = "Save Score: " + value; }
    private void SetTimer(float value)
    {
        int seconds = Mathf.FloorToInt(value);
        if (timerText != null) timerText.text = $"Time: {seconds / 60:00}:{seconds % 60:00}";
    }
    private void SetHealth(float current, float maximum)
    {
        if (healthFill == null) return;
        float healthPercent = maximum > 0f ? Mathf.Clamp01(current / maximum) : 0f;
        RectTransform fillRect = healthFill.rectTransform;
        Vector2 anchorMax = fillRect.anchorMax;
        anchorMax.x = healthPercent;
        fillRect.anchorMax = anchorMax;
    }
    public static void ShowEnd(string message, bool hideHealthBar = false)
    {
        if (instance == null) return;
        if (hideHealthBar && instance.healthBarRoot != null)
            instance.healthBarRoot.SetActive(false);
        if (instance.endLabel != null) instance.endLabel.text = message;
        if (instance.endPanel != null) instance.endPanel.SetActive(true);
    }
}

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public sealed class GameHud : MonoBehaviour
{
    private static GameHud instance;

    [Header("HUD")]
    [SerializeField] private Text rescueText;
    [SerializeField] private Text saveText;
    [SerializeField] private Text timerText;
    [SerializeField] private Image healthFill;
    [SerializeField] private GameObject healthBarRoot;

    [Header("Menu")]
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private Button playButton;

    [Header("End screen")]
    [SerializeField] private GameObject endPanel;
    [SerializeField] private Text endLabel;
    [SerializeField] private Button replayButton;
    [SerializeField] private Button exitButton;

    [Header("UI Input")]
    [SerializeField] private EventSystem eventSystem;
    [SerializeField] private InputSystemUIInputModule inputModule;

    private PlayerHealth trackedHealth;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Debug.LogError("Only one GameHud should be present in the scene.", this);
            enabled = false;
            return;
        }

        instance = this;
    }

    private void OnEnable()
    {
        GameEvents.RescueScoreChanged += SetRescue;
        GameEvents.SaveScoreChanged += SetSave;
        GameEvents.TimerChanged += SetTimer;
        GameEvents.GameStarted += HandleGameStarted;
        BindFlowButtons();
    }

    private void OnDisable()
    {
        GameEvents.RescueScoreChanged -= SetRescue;
        GameEvents.SaveScoreChanged -= SetSave;
        GameEvents.TimerChanged -= SetTimer;
        GameEvents.GameStarted -= HandleGameStarted;
        if (trackedHealth != null) trackedHealth.HealthChanged -= SetHealth;
        UnbindFlowButtons();

        if (instance == this) instance = null;
    }

    public bool InitializeCurrentState(PlayerHealth playerHealth)
    {
        if (!HasRequiredReferences()) return false;

        if (trackedHealth != null) trackedHealth.HealthChanged -= SetHealth;
        trackedHealth = playerHealth;
        if (trackedHealth != null)
        {
            trackedHealth.HealthChanged -= SetHealth;
            trackedHealth.HealthChanged += SetHealth;
            SetHealth(trackedHealth.CurrentHealth, trackedHealth.MaximumHealth);
        }

        if (EventSystem.current == null || EventSystem.current != eventSystem)
            Debug.LogError("GameHud needs its scene EventSystem assigned and active.", this);
        if (inputModule == null || inputModule.gameObject != eventSystem.gameObject)
            Debug.LogError("Assign the scene InputSystemUIInputModule to GameHud.", this);

        BindFlowButtons();
        SetRescue(0);
        SetSave(0);
        SetTimer(0f);
        healthBarRoot.SetActive(true);
        endPanel.SetActive(false);
        menuPanel.SetActive(true);
        return true;
    }

    private bool HasRequiredReferences()
    {
        if (rescueText != null && saveText != null && timerText != null && healthFill != null &&
            healthBarRoot != null && menuPanel != null && playButton != null && endPanel != null &&
            endLabel != null && replayButton != null && exitButton != null && eventSystem != null &&
            inputModule != null)
            return true;

        Debug.LogError("GameHud is missing one or more Inspector references. Assign all HUD, menu, end screen, and UI input references.", this);
        return false;
    }

    private void BindFlowButtons()
    {
        if (playButton != null)
        {
            playButton.onClick.RemoveListener(RequestPlay);
            playButton.onClick.AddListener(RequestPlay);
        }
        if (replayButton != null)
        {
            replayButton.onClick.RemoveListener(RequestReplay);
            replayButton.onClick.AddListener(RequestReplay);
        }
        if (exitButton != null)
        {
            exitButton.onClick.RemoveListener(RequestExit);
            exitButton.onClick.AddListener(RequestExit);
        }
    }

    private void UnbindFlowButtons()
    {
        if (playButton != null) playButton.onClick.RemoveListener(RequestPlay);
        if (replayButton != null) replayButton.onClick.RemoveListener(RequestReplay);
        if (exitButton != null) exitButton.onClick.RemoveListener(RequestExit);
    }

    private static void RequestPlay() => GameEvents.RequestPlay();
    private static void RequestReplay() => GameEvents.RequestReplay();
    private static void RequestExit() => GameEvents.RequestExit();

    private void HandleGameStarted()
    {
        menuPanel.SetActive(false);
        endPanel.SetActive(false);
        healthBarRoot.SetActive(true);
    }

    private void SetRescue(int value) => rescueText.text = "Rescue Score: " + value;
    private void SetSave(int value) => saveText.text = "Save Score: " + value;

    private void SetTimer(float value)
    {
        int seconds = Mathf.FloorToInt(value);
        timerText.text = $"Time: {seconds / 60:00}:{seconds % 60:00}";
    }

    private void SetHealth(float current, float maximum)
    {
        float healthPercent = maximum > 0f ? Mathf.Clamp01(current / maximum) : 0f;
        RectTransform fillRect = healthFill.rectTransform;
        Vector2 anchorMax = fillRect.anchorMax;
        anchorMax.x = healthPercent;
        fillRect.anchorMax = anchorMax;
    }

    public static void ShowEnd(string message, bool hideHealthBar = false)
    {
        if (instance == null) return;
        if (hideHealthBar) instance.healthBarRoot.SetActive(false);
        instance.endLabel.text = message;
        instance.endPanel.SetActive(true);
    }
}

using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class RescueGameManager : MonoBehaviour
{
    [SerializeField] private GameConfig config;
    private int rescueScore;
    private int saveScore;
    private int savedHostages;
    private float elapsed;
    private bool ended;

    public void Initialize(GameConfig gameConfig) => config = gameConfig;

    private void OnEnable()
    {
        GameEvents.GameOver += HandleGameOver;
        GameEvents.GameWon += HandleGameWon;
        GameEvents.PlayRequested += HandlePlayRequested;
        GameEvents.ReplayRequested += HandleReplayRequested;
        GameEvents.ExitRequested += HandleExitRequested;
        GameState.Reset();
    }
    private void OnDisable()
    {
        GameEvents.GameOver -= HandleGameOver;
        GameEvents.GameWon -= HandleGameWon;
        GameEvents.PlayRequested -= HandlePlayRequested;
        GameEvents.ReplayRequested -= HandleReplayRequested;
        GameEvents.ExitRequested -= HandleExitRequested;
    }
    private void Update()
    {
        if (!GameState.IsPlaying || ended) return;
        elapsed += Time.deltaTime;
        GameEvents.RaiseTimer(elapsed);
    }
    public void RegisterRescue()
    {
        if (!GameState.IsPlaying || ended) return;
        rescueScore++;
        GameEvents.RaiseRescueScore(rescueScore);
    }
    public void RegisterSaved()
    {
        if (!GameState.IsPlaying || ended) return;
        saveScore++;
        savedHostages++;
        GameEvents.RaiseSaveScore(saveScore);
        if (savedHostages >= config.MaximumHostages) GameEvents.RaiseWin();
    }
    private void HandleGameOver() => Finish("Game Over", false);
    private void HandleGameWon() => Finish("You Win!", true);

    private void HandlePlayRequested()
    {
        if (GameState.IsPlaying || ended) return;
        rescueScore = 0;
        saveScore = 0;
        savedHostages = 0;
        elapsed = 0f;
        GameState.Begin();
        Time.timeScale = 1f;
        GameEvents.RaiseRescueScore(rescueScore);
        GameEvents.RaiseSaveScore(saveScore);
        GameEvents.RaiseTimer(elapsed);
        GameEvents.RaiseGameStarted();
    }

    private void HandleReplayRequested()
    {
        Time.timeScale = 1f;
        GameState.Reset();
        Scene activeScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(activeScene.buildIndex);
    }

    private void HandleExitRequested()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void Finish(string message, bool hideHealthBar)
    {
        if (ended) return;
        ended = true;
        GameState.Finish();
        Time.timeScale = 0f;
        GameHud.ShowEnd(message, hideHealthBar);
    }
}

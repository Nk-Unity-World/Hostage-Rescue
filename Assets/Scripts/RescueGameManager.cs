using UnityEngine;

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
        GameState.Reset();
    }
    private void OnDisable()
    {
        GameEvents.GameOver -= HandleGameOver;
        GameEvents.GameWon -= HandleGameWon;
    }
    private void Update()
    {
        if (ended) return;
        elapsed += Time.deltaTime;
        GameEvents.RaiseTimer(elapsed);
    }
    public void RegisterRescue()
    {
        if (ended) return;
        rescueScore++;
        GameEvents.RaiseRescueScore(rescueScore);
    }
    public void RegisterSaved()
    {
        if (ended) return;
        saveScore++;
        savedHostages++;
        GameEvents.RaiseSaveScore(saveScore);
        if (savedHostages >= config.MaximumHostages) GameEvents.RaiseWin();
    }
    private void HandleGameOver() => Finish("Game Over", false);
    private void HandleGameWon() => Finish("You Win!", true);
    private void Finish(string message, bool hideHealthBar)
    {
        if (ended) return;
        ended = true;
        GameState.Finish();
        Time.timeScale = 0f;
        GameHud.ShowEnd(message, hideHealthBar);
    }
}

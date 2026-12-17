using System;

public static class GameEvents
{
    public static event Action<int> RescueScoreChanged;
    public static event Action<int> SaveScoreChanged;
    public static event Action<float, float> HealthChanged;
    public static event Action<float> TimerChanged;
    public static event Action GameWon;
    public static event Action GameOver;
    public static event Action PlayRequested;
    public static event Action GameStarted;
    public static event Action ReplayRequested;
    public static event Action ExitRequested;

    internal static void RaiseRescueScore(int value) => RescueScoreChanged?.Invoke(value);
    internal static void RaiseSaveScore(int value) => SaveScoreChanged?.Invoke(value);
    internal static void RaiseHealth(float current, float maximum) => HealthChanged?.Invoke(current, maximum);
    internal static void RaiseTimer(float value) => TimerChanged?.Invoke(value);
    internal static void RaiseWin() => GameWon?.Invoke();
    internal static void RaiseGameOver() => GameOver?.Invoke();
    internal static void RequestPlay() => PlayRequested?.Invoke();
    internal static void RaiseGameStarted() => GameStarted?.Invoke();
    internal static void RequestReplay() => ReplayRequested?.Invoke();
    internal static void RequestExit() => ExitRequested?.Invoke();
}

public static class GameState
{
    public static bool IsFinished { get; private set; }
    public static void Reset() => IsFinished = false;
    public static void Finish() => IsFinished = true;
}

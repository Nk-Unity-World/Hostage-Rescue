public static class GameState
{
    public static bool IsPlaying { get; private set; }
    public static bool IsFinished { get; private set; }

    public static void Reset()
    {
        IsPlaying = false;
        IsFinished = false;
    }

    public static void Begin()
    {
        IsPlaying = true;
        IsFinished = false;
    }

    public static void Finish()
    {
        IsPlaying = false;
        IsFinished = true;
    }
}

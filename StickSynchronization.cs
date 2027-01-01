namespace StickLab;

public static class StickSynchronization
{
    public static StickPair Copy(StickPair pair, int source)
    {
        var tuning = source == 0 ? pair.Left : pair.Right;
        return new StickPair(tuning, tuning);
    }

    public static StickPair Edit(StickPair pair, int stick, Tuning tuning, bool linked)
    {
        if (linked) return new StickPair(tuning, tuning);
        return stick == 0 ? pair with { Left = tuning } : pair with { Right = tuning };
    }
}

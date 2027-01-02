namespace StickLab;

public static class TriggerSynchronization
{
    public static StickPair Copy(StickPair pair, int source)
    {
        var tuning = source == 0 ? pair.LeftTrigger : pair.RightTrigger;
        return pair with { LeftTrigger = tuning, RightTrigger = tuning };
    }
    public static StickPair Edit(StickPair pair, int trigger, TriggerTuning tuning, bool linked)
    {
        if (linked) return pair with { LeftTrigger = tuning, RightTrigger = tuning };
        return trigger == 0 ? pair with { LeftTrigger = tuning } : pair with { RightTrigger = tuning };
    }
}

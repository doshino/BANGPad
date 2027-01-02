using System;
namespace StickLab;
public sealed record StickPair(Tuning Left, Tuning Right, TriggerTuning LeftTrigger = default, TriggerTuning RightTrigger = default);
public sealed record GameProfile(Guid Id, string Name, Tuning Left, Tuning Right, TriggerTuning LeftTrigger = default, TriggerTuning RightTrigger = default)
{
    public StickPair Pair => new(Left, Right, LeftTrigger, RightTrigger);
}

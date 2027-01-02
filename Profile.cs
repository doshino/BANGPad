using System;
namespace StickLab;
public sealed record StickPair(Tuning Left, Tuning Right, TriggerTuning LeftTrigger = default, TriggerTuning RightTrigger = default, ButtonRemapping? Mapping = null, VibrationTuning? Motors = null);
public sealed record GameProfile(Guid Id, string Name, Tuning Left, Tuning Right, TriggerTuning LeftTrigger = default, TriggerTuning RightTrigger = default, ButtonRemapping? Mapping = null, SavedBind[]? Binds = null, VibrationTuning? Motors = null)
{
    public StickPair Pair => new(Left, Right, LeftTrigger, RightTrigger, Mapping is null || (Mapping.IsIdentity && Mapping.Threshold==50) ? null : Mapping, Motors == VibrationTuning.Default ? null : Motors);
}

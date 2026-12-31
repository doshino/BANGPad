using System;
namespace StickLab;
public sealed record StickPair(Tuning Left, Tuning Right);
public sealed record GameProfile(Guid Id, string Name, Tuning Left, Tuning Right)
{
    public StickPair Pair => new(Left, Right);
}
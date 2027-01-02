using System;
namespace StickLab;

// Immutable sequence definition. Times are relative to the start, in milliseconds.
public readonly record struct BindStep(int AtMs, PadButton Press, PadButton Release);
public sealed class BindSequence
{
    readonly BindStep[] steps;
    public int DurationMs { get; }
    public int Count => steps.Length;
    public BindStep this[int index] => steps[index];
    public BindSequence(int durationMs, params BindStep[] actions)
    {
        ArgumentNullException.ThrowIfNull(actions);
        if(durationMs < 1 || durationMs > 60000 || actions.Length == 0 || actions.Length > 1024)
            throw new ArgumentException("Invalid sequence size or duration");
        steps = (BindStep[])actions.Clone();
        int previous = -1;
        foreach(var step in steps)
        {
            if(step.AtMs < previous || step.AtMs < 0 || step.AtMs >= durationMs ||
                ((step.Press | step.Release) & ~ButtonRemapping.Eligible) != 0 ||
                (step.Press & step.Release) != 0)
                throw new ArgumentException("Invalid bind action");
            previous = step.AtMs;
        }
        DurationMs = durationMs;
    }
}

// Single-owner runtime; caller supplies monotonic elapsed milliseconds.
// Output is an overlay only, never a replacement for physical input.
public sealed class BindEngine
{
    BindSequence? sequence;
    long started;
    int next;
    PadButton held;
    public bool Active => sequence != null;
    public void Start(BindSequence definition, long nowMs)
    {
        ArgumentNullException.ThrowIfNull(definition);
        Cancel(); sequence = definition; started = nowMs;
    }
    public PadButton Advance(long nowMs)
    {
        var current = sequence;
        if(current == null) return PadButton.None;
        if(nowMs < started || nowMs - started >= current.DurationMs)
        { Cancel(); return PadButton.None; }
        long elapsed = nowMs - started;
        while(next < current.Count && current[next].AtMs <= elapsed)
        {
            var action = current[next++];
            held = (held & ~action.Release) | action.Press;
        }
        return held;
    }
    public void Cancel() { sequence = null; next = 0; held = PadButton.None; }
}

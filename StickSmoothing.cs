using System;
namespace StickLab;

// One instance per stick per physical read loop. No shared filter state.
public struct StickSmoothing
{
    private bool initialized;
    private double x, y;
    public void Reset() => initialized = false;
    public (double x, double y) Apply((double x, double y) input, double strength, double intervalMs)
    {
        if (!double.IsFinite(strength) || strength <= 0)
        {
            Reset(); return input;
        }
        if (!initialized || !double.IsFinite(intervalMs) || intervalMs <= 0 || intervalMs > 100)
        {
            initialized = true; x = input.x; y = input.y; return input;
        }
        // Time constant up to 40 ms; exact exponential response across polling rates.
        double tau = Math.Clamp(strength, 0, 100) * .4;
        double alpha = 1 - Math.Exp(-intervalMs / tau);
        x += (input.x - x) * alpha;
        y += (input.y - y) * alpha;
        if (Math.Abs(x - input.x) < 1e-6) x = input.x;
        if (Math.Abs(y - input.y) < 1e-6) y = input.y;
        return (x, y);
    }
}

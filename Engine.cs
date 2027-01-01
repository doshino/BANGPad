
using System;

namespace StickLab;

public record Tuning(
    string Shape = "Circular",
    double Center = 0,
    double Up = 0,
    double Down = 0,
    double Left = 0,
    double Right = 0,
    double Outer = 0,
    double Curve = 1,
    string OuterShape = "Default",
    bool AdvancedY = false,
    bool AdvancedX = false,
    ResponseCurve? CustomCurve = null,
    CustomShape? CustomBoundary = null,
    double SensitivityX = 1,
    double SensitivityY = 1,
    bool InvertX = false,
    bool InvertY = false,
    double Rotation = 0,
    double Smoothing = 0)
{
    // Shared immutable lookup: no trigonometry or allocation per HID report.
    private static readonly (double cos, double sin)[] RotationTable = BuildRotationTable();
    private static (double cos, double sin)[] BuildRotationTable()
    {
        var table = new (double cos, double sin)[361];
        for (int i = -180; i <= 180; i++)
        {
            double radians = i * Math.PI / 180;
            table[i + 180] = (Math.Cos(radians), Math.Sin(radians));
        }
        return table;
    }
    public (double x, double y) Apply(double x, double y)
    {
        var result = ApplyBase(x, y);
        if (SensitivityX == 1 && SensitivityY == 1 && !InvertX && !InvertY && Rotation == 0) return result;
        double ox = Math.Clamp(result.x * SensitivityX * (InvertX ? -1 : 1), -1, 1);
        double oy = Math.Clamp(result.y * SensitivityY * (InvertY ? -1 : 1), -1, 1);
        if (Rotation == 0 || !double.IsFinite(Rotation)) return (ox, oy);
        int angle = (int)Math.Round(Math.Clamp(Rotation, -180, 180));
        var (cos, sin) = RotationTable[angle + 180];
        // Positive Y is down; positive angle is clockwise. Uniform saturation preserves direction.
        double rx = ox * cos - oy * sin, ry = ox * sin + oy * cos;
        double scale = Math.Max(1, Math.Max(Math.Abs(rx), Math.Abs(ry)));
        return (rx / scale, ry / scale);
    }

    private (double x, double y) ApplyBase(double x, double y)
    {
        x = Math.Clamp(x, -1, 1);
        y = Math.Clamp(y, -1, 1);

        double rawX = x;
        double rawY = y;

        // =====================================
        // INNER DEADZONE
        // =====================================

        if (Center > 0)
        {
            switch (Shape)
            {
                case "Disabled":
                    break;

                case "Quadrada":

                    if (Math.Max(
                        Math.Abs(x),
                        Math.Abs(y)) <= Center)
                    {
                        return (0, 0);
                    }

                    break;

                case "Cruz":

                    if (Math.Abs(x) <= Center)
                        x = 0;

                    if (Math.Abs(y) <= Center)
                        y = 0;

                    break;

                case "X":

                    const double k = 0.7071067811865476;

                    double a = (x + y) * k;
                    double b = (x - y) * k;

                    if (Math.Abs(a) <= Center)
                        a = 0;

                    if (Math.Abs(b) <= Center)
                        b = 0;

                    x = (a + b) * k;
                    y = (a - b) * k;

                    break;

                default:

                    if (x * x + y * y <= Center * Center)
                        return (0, 0);

                    break;
            }
        }

        // =====================================
        // DIRECTIONAL DEADZONES
        // =====================================

        double verticalWidth =
            rawY < 0 ? Up : Down;

        double horizontalWidth =
            rawX < 0 ? Left : Right;

        if (verticalWidth > 0 &&
            Math.Abs(rawX) <=
            Math.Abs(rawY) * verticalWidth)
        {
            x = 0;
        }

        if (horizontalWidth > 0 &&
            Math.Abs(rawY) <=
            Math.Abs(rawX) * horizontalWidth)
        {
            y = 0;
        }

        // =====================================
        // OUTER SHAPE
        // =====================================

        if (OuterShape == "Custom")
        {
            double length = Math.Sqrt(x*x+y*y);
            if(length == 0) return (0,0);
            double radius = (CustomBoundary ?? CustomShape.Circle).Radius(Math.Atan2(x,-y));
            double magnitude = Math.Min(length / Math.Max(.001,1-Outer),1);
            double target = CustomCurve != null ? CustomCurve.Evaluate(magnitude) : Math.Pow(magnitude,Curve);
            double scale = target * radius / length;
            return (Math.Clamp(x*scale,-1,1),Math.Clamp(y*scale,-1,1));
        }

        switch (OuterShape)
        {
            case "Circular":
            {
                double length =
                    Math.Sqrt(x * x + y * y);

                if (length > 1)
                {
                    x /= length;
                    y /= length;
                }

                break;
            }

            case "Square":
            {
                double length =
                    Math.Sqrt(x * x + y * y);

                double maximum =
                    Math.Max(Math.Abs(x), Math.Abs(y));

                if (maximum > 0)
                {
                    double scale =
                        Math.Min(length, 1) / maximum;

                    x *= scale;
                    y *= scale;
                }

                break;
            }

            case "Default":
            default:
                break;
        }

        // =====================================
        // OUTER DEADZONE
        // =====================================

        if (Outer > 0)
        {
            double limit =
                Math.Max(0.001, 1 - Outer);

            double magnitude =
                OuterShape == "Circular"
                    ? Math.Sqrt(x * x + y * y)
                    : Math.Max(Math.Abs(x), Math.Abs(y));

            if (magnitude > 0)
            {
                double target =
                    Math.Min(magnitude / limit, 1);

                double scale = target / magnitude;

                x *= scale;
                y *= scale;
            }
        }

        // =====================================
        // RESPONSE CURVE
        // =====================================

        if (CustomCurve != null || Curve != 1)
        {
            double magnitude =
                OuterShape == "Circular"
                    ? Math.Sqrt(x * x + y * y)
                    : Math.Max(Math.Abs(x), Math.Abs(y));

            if (magnitude > 0)
            {
                double target = CustomCurve != null
                    ? CustomCurve.Evaluate(magnitude)
                    : Math.Pow(Math.Min(magnitude, 1), Curve);

                double scale = target / magnitude;

                x *= scale;
                y *= scale;
            }
        }

        return (
            Math.Clamp(x, -1, 1),
            Math.Clamp(y, -1, 1)
        );
    }
}

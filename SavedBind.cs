using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
namespace StickLab;

// Serializable definitions only; runtime state never belongs in a profile.
public sealed record SavedBind(Guid Id, string Name, bool Enabled, PadButton Activation,
    BindActivationMode Mode, int RepeatCount, int DurationMs, BindStep[]? Steps,
    GameBind? Preset = null, string Execution = "Timed Sequence")
{
    public BindSequence CreateSequence() => new(DurationMs, Steps ?? Array.Empty<BindStep>());
    public static SavedBind[] CopyLibrary(SavedBind[]? source)
    {
        ValidateLibrary(source);
        return source?.Select(b => b with { Steps = b.Steps?.ToArray() }).ToArray() ?? Array.Empty<SavedBind>();
    }
    public static void ValidateLibrary(SavedBind[]? source)
    {
        if (source == null) return;
        if (source.Length > 128) throw new IOException("Too many binds.");
        var ids = new HashSet<Guid>();
        var active = new HashSet<PadButton>();
        foreach (var b in source)
        {
            if (b == null || b.Id == Guid.Empty || !ids.Add(b.Id) || string.IsNullOrWhiteSpace(b.Name) || b.Name.Length > 80)
                throw new IOException("Invalid bind identity.");
            uint mask = (uint)b.Activation;
            if (mask == 0 || (mask & (mask - 1)) != 0 || (b.Activation & BindDigitalOutput.Supported) != b.Activation)
                throw new IOException("Invalid activation button.");
            if (b.Enabled && !active.Add(b.Activation)) throw new IOException("Conflicting enabled activation buttons.");
            if (b.Preset is {} preset)
            {
                if (!preset.Valid || preset.Activation != b.Activation || (b.Steps?.Length ?? 0) != 0)
                    throw new IOException("Invalid preset definition.");
                continue;
            }
            if (!Enum.IsDefined(b.Mode) || b.RepeatCount < 1 || b.RepeatCount > 50 || b.Execution is not ("Timed Sequence" or "Synchronized Hold" or "Continuous Repeat"))
                throw new IOException("Invalid bind mode.");
            try { _ = b.CreateSequence(); } catch (ArgumentException ex) { throw new IOException("Invalid bind sequence.", ex); }
            if (b.Steps!.Any(s => ((s.Press | s.Release) & ~BindDigitalOutput.Supported) != 0 || ((s.Press | s.Release) & b.Activation) != 0))
                throw new IOException("Invalid or conflicting output buttons.");
            if (b.Execution == "Synchronized Hold" && b.Steps!.Any(s => s.AtMs != 0 || s.Release != 0))
                throw new IOException("Invalid synchronized hold.");
        }
    }
}

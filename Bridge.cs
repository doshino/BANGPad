using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using HIDMaestro;

namespace StickLab;

public sealed class Bridge
{
    volatile VibrationSession? vibration;
    public VibrationTuning MotorTuning { get => pair.Motors ?? VibrationTuning.Default; set { var normalized=value.Normalize(); pair=pair with { Motors=normalized==VibrationTuning.Default?null:normalized }; var motor=vibration;if(motor!=null)motor.Tuning=normalized; } }
    public RumblePreview MotorPreview => vibration?.Preview ?? default;
    public bool VibrationAvailable => PhysicalConnected && vibration!=null;
    public Task TestVibration(int left,int right,int ms) => vibration?.Test(left,right,ms) ?? Task.FromException(new InvalidOperationException("Vibration unavailable"));
    public void StopVibration() => vibration?.Stop();
    public ButtonRemapping Remapping { get => pair.Mapping ?? ButtonRemapping.Identity; set => pair = pair with { Mapping = value.IsIdentity && value.Threshold==50 ? null : value }; }
    sealed record BindRequest(BindSequence? Sequence, BindActivation? Activation=null, GameBind? Game=null);
    sealed class SavedRuntime
    {
        public readonly BindEngine Engine = new();
        public readonly BindActivationRuntime Activation = new();
        public readonly GameBindRuntime Game = new();
        public SavedRuntime(SavedBind b) { if(b.Preset is {} g) Game.Configure(g); else Activation.Configure(new BindActivation(b.CreateSequence(),b.Activation,b.Execution=="Timed Sequence"?b.Mode:BindActivationMode.WhileHeld,b.RepeatCount),Engine); }
    }
    SavedBind[] library = Array.Empty<SavedBind>();
    public void SetBindLibrary(SavedBind[]? value) => Volatile.Write(ref library,SavedBind.CopyLibrary(value));
    BindRequest? bindRequest;
    BindRequest? armedBind;
    public bool QueueBindTest(BindSequence sequence)
    {
        if(!PhysicalConnected || !VirtualConnected || !VirtualRequested || SwitchingOutput)return false;
        for(int i=0;i<sequence.Count;i++)if(((sequence[i].Press|sequence[i].Release)&~BindDigitalOutput.Supported)!=0)return false;
        Interlocked.Exchange(ref bindRequest,new BindRequest(sequence));return true;
    }
    public bool QueueActivationTest(BindActivation activation)
    {
        if(!PhysicalConnected || SwitchingOutput)return false;
        var request=new BindRequest(null,activation);
        Volatile.Write(ref armedBind,request);
        Interlocked.Exchange(ref bindRequest,request);return true;
    }
    public bool QueueGameBind(GameBind game)
    {
        if(!game.Valid || !PhysicalConnected || SwitchingOutput)return false;
        var request=new BindRequest(null,null,game);
        Volatile.Write(ref armedBind,request);
        Interlocked.Exchange(ref bindRequest,request);return true;
    }
    public void CancelBindTest(){Volatile.Write(ref armedBind,null);Interlocked.Exchange(ref bindRequest,new BindRequest(null));}
    volatile StickPair pair = new(new Tuning(), new Tuning());
    public StickPair Tunings => pair;
    public void SetTunings(StickPair value) { var previous=MotorTuning; pair=value; if(previous!=MotorTuning && vibration is {} motor) motor.Tuning=MotorTuning; }
    public Tuning Left { get => pair.Left; set => pair = pair with { Left = value }; }
    public Tuning Right { get => pair.Right; set => pair = pair with { Right = value }; }
    public volatile CalibrationSettings Calibration = new();
    public volatile CalibrationCapture? Capture;

    public readonly record struct Sample(
        double X,
        double Y,
        double RX,
        double RY,
        double OX,
        double OY,
        double ORX,
        double ORY,
        double Us,
        double Hz,
        TriggerSample Triggers = default, TriggerSample ProcessedTriggers = default, ButtonSample Buttons = default
    );

    readonly object sampleGate = new();
    Sample latest;
    public Sample Latest { get { lock (sampleGate) return latest; } }
    public PerformanceMonitor Performance { get; } = new();

    int batteryPacked;
    public BatterySample Battery
    {
        get { int v=Volatile.Read(ref batteryPacked); return PhysicalConnected && (v&1)!=0 ? new(true,(v>>1)&127,(BatteryPower)(v>>8)) : default; }
    }
    void PublishBattery(BatterySample b) => Volatile.Write(ref batteryPacked,b.Available ? 1|(b.Percent<<1)|((int)b.Power<<8) : 0);
    public volatile bool PhysicalConnected;
    public volatile bool VirtualConnected;
    public volatile bool VirtualRequested;
    public volatile string OutputChoice = VirtualOutputRegistry.Auto;
    public volatile bool SwitchingOutput;

    public volatile string Status = "Disconnected";
    public volatile string VirtualError = "";

    public long ReceivedReports;
    public long InvalidReports;

    public static string DetectProfile(string path) =>
        ControllerRegistry.Resolve(path).Profile;

    public void SetVirtualOutput(bool enabled)
    {
        VirtualError = "";
        VirtualRequested = enabled;
    }

    public Task ReadPhysical(
        string path,
        CancellationToken ct)
    {
        return ReadLoop(
            path,
            DetectProfile(path),
            ct
        );
    }

    public Task Run(
        string path,
        string profile,
        CancellationToken ct)
    {
        VirtualRequested = true;

        return ReadLoop(path, profile, ct);
    }

    public Task RunVirtual(
        string path,
        CancellationToken ct)
    {
        return Run(
            path,
            DetectProfile(path),
            ct
        );
    }

    sealed class VirtualDevice : IDisposable
    {
        readonly HMContext context;
        readonly HMController controller;
        readonly object outputGate=new();
        readonly VibrationSession? motor;
        bool disposed;
        readonly string outputProfile;
        readonly Action<byte[]> submit;

        public VirtualDevice(string profile,VibrationSession? motor)
        {
            this.motor=motor;outputProfile=profile;
            context = new HMContext();

            try
            {
                context.LoadDefaultProfiles();

                var selected =
                    context.GetProfile(profile)
                    ?? throw new InvalidOperationException(
                        $"Profile unavailable: {profile}"
                    );

                var pad =
                    context.CreateController(selected);

                controller = pad;
                if(motor!=null){pad.OutputReceived+=OnOutput;pad.OutputDecoded+=OnDecoded;}

                submit = payload =>
                {
                    pad.SubmitRawReport(payload);
                };
            }
            catch
            {
                context.Dispose();
                throw;
            }
        }

        void OnOutput(HMController sender,HMOutputPacket packet){
            lock(outputGate){if(!disposed&&packet.Source==HMOutputSource.XInput&&VirtualRumble.XInput(packet.Data.Span,out var l,out var r))motor?.Game(l,r);}
        }
        void OnDecoded(object? sender,HMOutputDecodedEventArgs e){
            lock(outputGate){if(!disposed&&VirtualRumble.Decode(outputProfile,e.ReportId,e.Fields,e.CrcChecked,e.CrcValid,out var l,out var r))motor?.Game(l,r);}
        }
        public void Submit(byte[] payload)
        {
            submit(payload);
        }

        public void Dispose()
        {
            try
            {
                lock(outputGate){disposed=true;controller.OutputReceived-=OnOutput;controller.OutputDecoded-=OnDecoded;motor?.Game(0,0);}
                controller.Dispose();
            }
            finally
            {
                context.Dispose();
            }
        }
    }

    async Task ReadLoop(
        string path,
        string profile,
        CancellationToken ct)
    {
        var adapter = ControllerRegistry.Resolve(path);
        VirtualDevice? virtualPad = null;
        SavedBind[]? loadedLibrary = null;
        SavedRuntime[] runtimes = Array.Empty<SavedRuntime>();
        var bindEngine = new BindEngine();
        var activationRuntime = new BindActivationRuntime();
        var gameRuntime = new GameBindRuntime();
        Volatile.Write(ref armedBind,null);
        Interlocked.Exchange(ref bindRequest,null);

        PublishBattery(default);
        PhysicalConnected = false;
        VirtualConnected = false;

        ReceivedReports = 0;
        InvalidReports = 0;

        lock (sampleGate) latest = default;
        Performance.Reset();

        Status = "Opening physical controller...";

        void StopVirtual()
        {
            loadedLibrary=null; runtimes=Array.Empty<SavedRuntime>();
            activationRuntime.Configure(null,bindEngine);
                            gameRuntime.Configure(null);
            Interlocked.Exchange(ref bindRequest,Volatile.Read(ref armedBind));
            var pad = virtualPad;
            virtualPad = null;

            try
            {
                pad?.Dispose();
            }
            catch (Exception ex)
            {
                VirtualError = ex.Message;
            }
            finally
            {
                VirtualConnected = false;
            }
        }

        try
        {
            using var stream = adapter.OpenInput(path);

            if(VibrationOutput.Supported(adapter)) { vibration=new VibrationSession(path,adapter is DualShock4BluetoothAdapter); vibration.Tuning=MotorTuning; }
            PhysicalConnected = true;

            Status = $"Physical input active ({stream.ReportLength} bytes)";

            byte[] report = new byte[stream.ReportLength];
            byte[] payload = new byte[adapter.PayloadLength];
            byte[] converted = new byte[63];
            byte[] convertedXbox = new byte[18];
            byte[] convertedDS3 = new byte[48];
            byte[] convertedModernXbox = new byte[17];
            byte[] convertedStadia = new byte[9];
            byte[] convertedF310 = new byte[7];
            string activeProfile = profile;

            var leftFilter = new StickSmoothing();
            var leftHair = new HairTriggerState();
            var rightHair = new HairTriggerState();
            var rightFilter = new StickSmoothing();
            Tuning? previousLeft = null, previousRight = null;
            CalibrationSettings? previousCalibration = null;
            long previous = 0;
            double hz = 0;

            while (!ct.IsCancellationRequested)
            {
                int count = await stream.ReadAsync(
                    report.AsMemory(),
                    ct
                ).ConfigureAwait(false);

                long arrival = Stopwatch.GetTimestamp();

                if (count == 0)
                {
                    throw new IOException(
                        "Physical controller disconnected."
                    );
                }

                if (!adapter.IsValidReport(report, count))
                {
                    Interlocked.Increment(
                        ref InvalidReports
                    );

                    continue;
                }

                Interlocked.Increment(
                    ref ReceivedReports
                );

                PublishBattery(BatteryInput.Read(adapter, report, count));

                double intervalMs = previous == 0 ? 0 :
                    Stopwatch.GetElapsedTime(previous, arrival).TotalMilliseconds;
                previous = arrival;
                bool transition = false;

                // Virtual controller lifecycle
                string desired = VirtualOutputRegistry.Resolve(OutputChoice, profile);
                if (VirtualRequested && virtualPad != null && activeProfile != desired)
                {
                    SwitchingOutput = true;
                    transition = true;
                    StopVirtual();
                }

                if (VirtualRequested &&
                    virtualPad == null)
                {
                    transition = true;
                    try
                    {
                        Status =
                            "Creating virtual controller...";

                        virtualPad =
                            new VirtualDevice(desired,vibration);
                        activeProfile = desired;

                        VirtualConnected = true;

                        VirtualError = "";

                        Status =
                            $"Virtual output active: {activeProfile}";
                    }
                    catch (Exception ex)
                    {
                        StopVirtual();

                        VirtualRequested = false;
                        VirtualError = ex.ToString();

                        Status = "Virtual output failed";
                    }
                }

                if (!VirtualRequested &&
                    virtualPad != null)
                {
                    transition = true;
                    StopVirtual();

                    Status = $"Physical input active ({stream.ReportLength} bytes)";
                }

                SwitchingOutput = false;
                long start = Stopwatch.GetTimestamp();

                // Physical axes

                var input = adapter.DecodeReport(report);
                var triggers = TriggerInput.Read(adapter, report, count);
                var buttons = ButtonInput.Read(adapter, report, count);
                double x = input.X, y = input.Y;
                double rx = input.RX, ry = input.RY;

                // Deadzone engine

                Capture?.Add(input);
                var calibration = Calibration;
                var l = (x, y);
                var r = (rx, ry);
                if (calibration.Enabled)
                {
                    if (calibration.Left is { } lc) l = lc.Apply(x, y);
                    if (calibration.Right is { } rc) r = rc.Apply(rx, ry);
                }
                var tuning = Tunings;
                if (!triggers.Available || transition) { leftHair.Reset(); rightHair.Reset(); }
                var processedTriggers = triggers.Available ? new TriggerSample(true, leftHair.Apply(tuning.LeftTrigger, triggers.Left), rightHair.Apply(tuning.RightTrigger, triggers.Right)) : default;
                var left = tuning.Left.Apply(l.Item1, l.Item2);
                var right = tuning.Right.Apply(r.Item1, r.Item2);

                if (!ReferenceEquals(previousCalibration, calibration))
                {
                    leftFilter.Reset(); rightFilter.Reset();
                    previousCalibration = calibration;
                }
                if (!ReferenceEquals(previousLeft, tuning.Left)) leftFilter.Reset();
                if (!ReferenceEquals(previousRight, tuning.Right)) rightFilter.Reset();
                previousLeft = tuning.Left; previousRight = tuning.Right;
                left = leftFilter.Apply(left, tuning.Left.Smoothing, intervalMs);
                right = rightFilter.Apply(right, tuning.Right.Smoothing, intervalMs);

                long engineEnd = Stopwatch.GetTimestamp();
                double engineUs = Stopwatch.GetElapsedTime(start, engineEnd).TotalMicroseconds;
                double submissionUs = 0;
                bool submitted = false;
                bool failed = false;

                // Forward the original report,
                // replacing only the four axes.

                if (virtualPad != null)
                {
                    try
                    {
                        adapter.WritePayload(report, payload,
                            new ControllerState(left.x, left.y, right.x, right.y));

                        long submitStart = Stopwatch.GetTimestamp();
                        bool leftChanged = triggers.Available && processedTriggers.Left != triggers.Left;
                        bool rightChanged = triggers.Available && processedTriggers.Right != triggers.Right;
                        bool triggerChanged = leftChanged || rightChanged;
                        var mapping = tuning.Mapping ?? ButtonRemapping.Identity;
                        var request = Interlocked.Exchange(ref bindRequest,null);
                        long nowMs = (long)Stopwatch.GetElapsedTime(0,arrival).TotalMilliseconds;
                        if(request != null)
                        {
                            activationRuntime.Configure(null,bindEngine);
                            gameRuntime.Configure(null);
                            if(VirtualRequested && (activeProfile!=profile || BindDigitalOutput.NativeSupported(profile)))
                            {
                                if(request.Game is {} game) gameRuntime.Configure(game);
                                else if(request.Activation is {} activation) activationRuntime.Configure(activation,bindEngine);
                                else if(request.Sequence is {} sequence) bindEngine.Start(sequence,nowMs);
                            }
                        }
                        bool canBind = VirtualRequested && (activeProfile!=profile || BindDigitalOutput.NativeSupported(profile));
                        var overlay = canBind ? activationRuntime.Advance(buttons,nowMs,bindEngine) | gameRuntime.Advance(buttons,nowMs) : PadButton.None;
                        var analog = !canBind ? default(BindAnalog) : gameRuntime.Analog == default ? bindEngine.Analog : gameRuntime.Analog;
                        var definitions=Volatile.Read(ref library);
                        if(!ReferenceEquals(loadedLibrary,definitions))
                        {
                            var list=new System.Collections.Generic.List<SavedRuntime>();
                            foreach(var definition in definitions) if(definition.Enabled) list.Add(new SavedRuntime(definition));
                            runtimes=list.ToArray(); loadedLibrary=definitions;
                        }
                        if(canBind)
                        foreach(var runtime in runtimes)
                        {
                            overlay |= runtime.Activation.Advance(buttons,nowMs,runtime.Engine) | runtime.Game.Advance(buttons,nowMs);
                            var a=runtime.Game.Analog==default?runtime.Engine.Analog:runtime.Game.Analog;
                            analog=new BindAnalog(a.LX??analog.LX,a.LY??analog.LY,a.RX??analog.RX,a.RY??analog.RY,a.LT??analog.LT,a.RT??analog.RT);
                        }
                        var axes = analog.Apply(new ControllerState(left.x,left.y,right.x,right.y));
                        if(analog.LX.HasValue || analog.LY.HasValue || analog.RX.HasValue || analog.RY.HasValue) adapter.WritePayload(report,payload,axes);
                        if (activeProfile == profile) { if (triggerChanged) TriggerTuning.WriteNative(profile, payload, processedTriggers.Left, processedTriggers.Right, leftChanged, rightChanged); mapping.WriteNative(profile, payload, buttons, processedTriggers); BindDigitalOutput.WriteNative(profile,payload,overlay); if(analog.LT.HasValue || analog.RT.HasValue) TriggerTuning.WriteNative(profile,payload,analog.LT??0,analog.RT??0,analog.LT.HasValue,analog.RT.HasValue); virtualPad.Submit(payload); }
                        else {
                            var target = UniversalOutputEncoder.Length(activeProfile) switch {
                                18 => convertedXbox, 48 => convertedDS3, 17 => convertedModernXbox,
                                9 => convertedStadia, 7 => convertedF310, _ => converted
                            };
                            var state = UniversalOutputEncoder.Decode(adapter, report, payload, axes);
                            if (triggerChanged) state = state with { LT=processedTriggers.Left, RT=processedTriggers.Right, Keys=rightChanged ? TriggerTuning.UpdateClick(leftChanged ? TriggerTuning.UpdateClick(state.Keys,4,processedTriggers.Left) : state.Keys,8,processedTriggers.Right) : TriggerTuning.UpdateClick(state.Keys,4,processedTriggers.Left) };
                            state = mapping.Apply(state, buttons, processedTriggers);
                            state = analog.ApplyTriggers(BindDigitalOutput.Apply(state,overlay));
                            UniversalOutputEncoder.Encode(state,activeProfile,target);
                            virtualPad.Submit(target);
                        }
                        submissionUs = Stopwatch.GetElapsedTime(submitStart).TotalMicroseconds;
                        submitted = true;
                    }
                    catch (Exception ex)
                    {
                        StopVirtual();

                        VirtualRequested = false;
                        VirtualError = ex.ToString();

                        failed = true;
                        Status = "Virtual report failed";
                    }
                }

                double us = Stopwatch
                    .GetElapsedTime(start)
                    .TotalMicroseconds;

                if (intervalMs > 0)
                {
                    double instant = 1000 / intervalMs;
                    hz = hz == 0 ? instant : hz * 0.95 + 0.05 * instant;
                }
                Performance.Record(arrival, intervalMs, engineUs, submissionUs,
                    us, submitted, failed, transition);

                lock (sampleGate) latest = new Sample(
                    x,
                    y,
                    rx,
                    ry,
                    left.x,
                    left.y,
                    right.x,
                    right.y,
                    us,
                    hz,
                    triggers, processedTriggers, buttons
                );
            }
        }
        catch (OperationCanceledException)
            when (ct.IsCancellationRequested)
        {
            Status = "Disconnected";
        }
        catch (Exception ex)
        {
            Status = ex.Message;
            throw;
        }
        finally
        {
            PhysicalConnected=false;
            var motor=vibration; vibration=null;
            VirtualRequested = false;
            Volatile.Write(ref armedBind,null);

            StopVirtual();
            if(motor!=null) await motor.DisposeAsync();

            SwitchingOutput = false;
            PhysicalConnected = false;
            VirtualConnected = false;
        }
    }
}
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Windows.Input.Manipulations;

// Independent typed public consumer. Guidance is never compiled or used as expected output.
public static class InertiaProcessorReferenceCalls
{
    static readonly uint[] FiniteBits = [0x00000000, 0x80000000, 0x00000001, 0x80000001,
        0x00000002, 0x007fffff, 0x807fffff, 0x00800000, 0x80800000,
        0x3eaaaaab, 0x3f000000, 0xbf000000, 0x3f7fffff, 0x3f800000, 0x3f800001,
        0xbf800000, 0x3fc00000, 0xbfc00000, 0x40000000, 0xc0000000,
        0x40400000, 0x40800000, 0x41200000, 0xc1200000, 0x7f7ffffe, 0x7f7fffff, 0xff7fffff];
    static readonly uint[] InvalidBits = [0x7f800000, 0xff800000, 0x7fc00000, 0xffc00000, 0x7fc12345, 0x7f800001];
    static readonly string[] Fields = ["T.VX", "T.VY", "T.Decel", "T.Target", "R.V", "R.Decel", "R.Target",
        "E.Radius", "E.VX", "E.VY", "E.Decel", "E.TargetX", "E.TargetY"];

    public static string Availability()
    {
        var rows = new Rows(expectedScenarioCount: 1, factorSnapshots: false);
        rows.Add("public-construction-process-complete-events", () =>
        {
            var trace = new Trace(); Configure(trace.Actor, "translation", 10, false);
            trace.Call("Process", 1000000, () => trace.Actor.Process(1000000));
            trace.Call("Process", 1010000, () => trace.Actor.Process(1010000));
            trace.Call("Complete", 1020000, () => { trace.Actor.Complete(1020000); return null; });
            if (trace.DeltaCount != 2 || trace.CompletedCount != 1 || trace.Actor.IsRunning || !trace.AllSendersMatch)
                throw new InvalidOperationException("Public processor events did not establish genuine availability.");
            return trace.Finish();
        });
        return rows.Json();
    }

    public static string Run()
    {
        // Per culture: 1 + (3 * 15 * 33) + (3 * 3 * 5) + (8 * 2 * 3 * 4)
        // + 23 + (6 * 2) + (3 * 2 * 3) + (2 * 8) + 8 + (8 * 3 * 2)
        // + (4 * 3) + 9 = 1869. Four cultures = 7476 actual scenarios.
        var rows = new Rows(expectedScenarioCount: 7476, factorSnapshots: true);
        var oldCulture = CultureInfo.CurrentCulture; var oldUi = CultureInfo.CurrentUICulture;
        try
        {
            foreach (var culture in new[] { "", "en-US", "fr-FR", "tr-TR" })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
                var p = "culture/" + (culture == "" ? "invariant" : culture);
                rows.Add(p + "/construction", Defaults);
                foreach (var mode in new[] { "stopped", "running", "completed" })
                {
                    foreach (var field in new[] { "OriginX", "OriginY" }.Concat(Fields))
                    foreach (var bits in FiniteBits.Concat(InvalidBits))
                        rows.Add($"{p}/write/{mode}/{field}/{Hex(bits)}", () => WriteScenario(mode, field, F(bits)));
                    foreach (var kind in new[] { "T", "R", "E" })
                    foreach (var replacement in new[] { "same", "new", "null", "dispatch", "dispatch-null" })
                        rows.Add($"{p}/replace/{mode}/{kind}/{replacement}", () => Replacement(mode, kind, replacement));
                }
                foreach (var kind in new[] { "translation", "translation-y", "diagonal", "mixed", "rotation", "expansion", "contraction", "combined" })
                foreach (var target in new[] { false, true })
                foreach (var start in new long[] { 0, 1000000, -1000000 })
                foreach (var value in new float[] { 0, 1, -1, 2.5f })
                    rows.Add($"{p}/trajectory/{kind}/{target}/{L(start)}/{FloatHex(value)}", () => Trajectory(kind, value, target, start));
                foreach (var mode in Enumerable.Range(0, 23))
                    rows.Add($"{p}/startup/{mode:D2}", () => Startup(mode));
                foreach (var start in new long[] { 0, 1, -1, 1000000, long.MinValue, long.MaxValue })
                foreach (var force in new[] { false, true })
                    rows.Add($"{p}/time/{L(start)}/{force}", () => TimeScenario(start, force));
                foreach (var kind in new[] { "T", "R", "E" })
                foreach (var reverse in new[] { false, true })
                foreach (var running in new[] { 0, 1, 2 })
                    rows.Add($"{p}/shared/{kind}/{reverse}/{running}", () => Shared(kind, reverse, running));
                foreach (var phase in new[] { "Delta", "Completed" })
                foreach (var action in new[] { "throw", "process", "complete", "origin", "replace", "mutate", "unsubscribe", "subscribe" })
                    rows.Add($"{p}/callback/{phase}/{action}", () => Callback(phase, action));
                foreach (var mode in Enumerable.Range(0, 8))
                    rows.Add($"{p}/subscription/{mode}", () => Subscription(mode));
                foreach (var field in new[] { "T.VX", "T.Decel", "T.Target", "R.V", "R.Decel", "E.VX", "E.Decel", "E.TargetX" })
                foreach (var offset in new[] { -1, 0, 1 })
                foreach (var sign in new[] { 1, -1 })
                    rows.Add($"{p}/threshold/{field}/{offset}/{sign}", () => Threshold(field, offset, sign));
                foreach (var radius in new float[] { 1, 1.5f, 2, 10 })
                foreach (var decel in new float[] { 0, 0.5f, 1 })
                    rows.Add($"{p}/bound/{FloatHex(radius)}/{FloatHex(decel)}", () => Boundary(radius, decel));
                foreach (var mode in Enumerable.Range(0, 9))
                    rows.Add($"{p}/history/{mode}", () => History(mode));
            }
        }
        finally { CultureInfo.CurrentCulture = oldCulture; CultureInfo.CurrentUICulture = oldUi; }
        return rows.Json();
    }

    static object Defaults()
    {
        var t = new Trace(); var other = new InertiaProcessor2D();
        return new { trace = t.Finish(), other = t.State(other), distinct = !ReferenceEquals(t.Actor, other),
            translationDistinct = !ReferenceEquals(t.Actor.TranslationBehavior, other.TranslationBehavior),
            rotationDistinct = !ReferenceEquals(t.Actor.RotationBehavior, other.RotationBehavior),
            expansionDistinct = !ReferenceEquals(t.Actor.ExpansionBehavior, other.ExpansionBehavior), zero = Velocity(ManipulationVelocities2D.Zero),
            zeroIdentity = ReferenceEquals(ManipulationVelocities2D.Zero, ManipulationVelocities2D.Zero) };
    }
    static void Prime(Trace t, string mode)
    {
        Configure(t.Actor, "combined", 2, false);
        if (mode != "stopped") t.Call("prime/process", 1000000, () => t.Actor.Process(1000000));
        if (mode == "completed") t.Call("prime/complete", 1010000, () => { t.Actor.Complete(1010000); return null; });
    }
    static object WriteScenario(string mode, string field, float value)
    {
        var t = new Trace(); Prime(t, mode);
        t.Call("write/" + field, null, () => { Set(t.Actor, field, value); return Float(value); });
        t.Call("repeat-write/" + field, null, () => { Set(t.Actor, field, value); return Float(value); });
        t.Call("process-after-write", 1020000, () => t.Actor.Process(1020000));
        t.Call("complete-after-write", 1030000, () => { t.Actor.Complete(1030000); return null; });
        return t.Finish();
    }
    static object Replacement(string mode, string kind, string replacement)
    {
        var t = new Trace(); Prime(t, mode); var old = Get(t.Actor, kind);
        InertiaParameters2D? next = replacement == "same" ? old : replacement is "null" or "dispatch-null" ? null : New(kind);
        t.Call("replace", null, () => { if (replacement.StartsWith("dispatch", StringComparison.Ordinal)) t.Actor.SetParameters(next!); else Attach(t.Actor, kind, next); return t.Behavior(next); });
        t.Call("mutate-detached", null, () => { SetBehavior(old, kind == "R" ? "R.V" : kind + ".VX", 3); return t.Behavior(old); });
        t.Call("process", 1020000, () => t.Actor.Process(1020000));
        t.Call("complete", 1030000, () => { t.Actor.Complete(1030000); return null; });
        return new { old = t.Behavior(old), next = t.Behavior(next), trace = t.Finish() };
    }
    static void Configure(InertiaProcessor2D p, string kind, float value, bool target)
    {
        if (kind is "translation" or "translation-y" or "diagonal" or "mixed" or "combined")
        {
            var b = p.TranslationBehavior;
            b.InitialVelocityX = kind == "translation-y" ? 0 : value;
            b.InitialVelocityY = kind is "diagonal" or "combined" or "translation-y" ? value : kind == "mixed" ? -value : 0;
            if (target) b.DesiredDisplacement = 8; else b.DesiredDeceleration = 0.5f;
        }
        if (kind is "rotation" or "combined")
        { p.RotationBehavior.InitialVelocity = value; if (target) p.RotationBehavior.DesiredRotation = 8; else p.RotationBehavior.DesiredDeceleration = 0.25f; }
        if (kind is "expansion" or "contraction" or "combined")
        {
            var b = p.ExpansionBehavior; b.InitialRadius = kind == "contraction" ? 2 : 10;
            b.InitialVelocityX = b.InitialVelocityY = kind == "contraction" ? -Math.Abs(value) : value;
            if (target) { b.DesiredExpansionX = 8; b.DesiredExpansionY = 8; } else b.DesiredDeceleration = kind == "contraction" ? 0 : 0.125f;
        }
    }
    static object Trajectory(string kind, float value, bool target, long start)
    {
        var t = new Trace(); t.Call("configure", null, () => { Configure(t.Actor, kind, value, target); return null; });
        foreach (var offset in new long[] { 0, 0, 1, 4999, 5000, 9999, 10000, 20000, 39999, 40000, 40001, 80000, 160000, 640000 })
        { var stamp = unchecked(start + offset); t.Call("process/" + L(offset), stamp, () => t.Actor.Process(stamp)); }
        t.Call("complete", unchecked(start + 650000), () => { t.Actor.Complete(unchecked(start + 650000)); return null; });
        t.Call("after-completed/invalid-time", long.MinValue, () => t.Actor.Process(long.MinValue));
        return t.Finish();
    }
    static object Startup(int mode)
    {
        var t = new Trace(); var p = t.Actor;
        t.Call("configure-invalid-combination", null, () =>
        {
            switch (mode)
            {
                case 0: break;
                case 1: p.TranslationBehavior = null!; p.RotationBehavior = null!; p.ExpansionBehavior = null!; break;
                case 2: p.TranslationBehavior.InitialVelocityX = 0; break;
                case 3: p.TranslationBehavior.InitialVelocityY = 1; break;
                case 4: p.TranslationBehavior.DesiredDisplacement = 1; break;
                case 5: p.RotationBehavior.InitialVelocity = 0; break;
                case 6: p.RotationBehavior.InitialVelocity = 1; break;
                case 7: p.RotationBehavior.DesiredRotation = 1; break;
                case 8: p.ExpansionBehavior.InitialVelocityX = 1; p.ExpansionBehavior.DesiredDeceleration = 1; break;
                case 9: p.ExpansionBehavior.InitialVelocityY = 1; p.ExpansionBehavior.DesiredDeceleration = 1; break;
                case 10: p.ExpansionBehavior.InitialVelocityX = 1; p.ExpansionBehavior.InitialVelocityY = 2; p.ExpansionBehavior.DesiredDeceleration = 1; break;
                case 11: p.ExpansionBehavior.InitialVelocityX = 0; p.ExpansionBehavior.InitialVelocityY = F(0x80000000); p.ExpansionBehavior.DesiredDeceleration = 1; break;
                case 12: p.ExpansionBehavior.InitialVelocityX = p.ExpansionBehavior.InitialVelocityY = 1; break;
                case 13: p.ExpansionBehavior.InitialVelocityX = p.ExpansionBehavior.InitialVelocityY = 1; p.ExpansionBehavior.DesiredExpansionX = 2; break;
                case 14: p.ExpansionBehavior.InitialVelocityX = p.ExpansionBehavior.InitialVelocityY = 1; p.ExpansionBehavior.DesiredExpansionY = 2; break;
                case 15: p.ExpansionBehavior.InitialVelocityX = p.ExpansionBehavior.InitialVelocityY = 1; p.ExpansionBehavior.DesiredExpansionX = 2; p.ExpansionBehavior.DesiredExpansionY = 3; break;
                case 16: p.TranslationBehavior.InitialVelocityX = 1; p.ExpansionBehavior.InitialVelocityX = 1; p.RotationBehavior.InitialVelocity = 1; break;
                case 17: p.TranslationBehavior.InitialVelocityX = 1; p.TranslationBehavior.DesiredDeceleration = 1; p.ExpansionBehavior.InitialVelocityX = 1; p.RotationBehavior.InitialVelocity = 1; break;
                case 18: p.ExpansionBehavior.InitialVelocityX = p.ExpansionBehavior.InitialVelocityY = 1; p.ExpansionBehavior.DesiredDeceleration = 1; p.RotationBehavior.InitialVelocity = 1; break;
                case 19: p.TranslationBehavior.InitialVelocityX = 1; p.TranslationBehavior.DesiredDisplacement = 0; break;
                case 20: p.RotationBehavior.InitialVelocity = -1; p.RotationBehavior.DesiredRotation = 0; break;
                case 21: p.ExpansionBehavior.InitialVelocityX = p.ExpansionBehavior.InitialVelocityY = -1; p.ExpansionBehavior.DesiredExpansionX = p.ExpansionBehavior.DesiredExpansionY = 0; break;
                case 22: p.TranslationBehavior.InitialVelocityX = p.TranslationBehavior.InitialVelocityY = 0; p.TranslationBehavior.DesiredDeceleration = 0; break;
            }
            return null;
        });
        t.Call("startup/process", 1000000, () => p.Process(1000000));
        t.Call("startup/complete", 1010000, () => { p.Complete(1010000); return null; });
        t.Call("repair", null, () => { p.TranslationBehavior = new(); p.RotationBehavior = new(); p.ExpansionBehavior = new(); Configure(p, "combined", 2, false); return null; });
        var retry = mode % 2 == 0 ? 1000000L : 1020000L;
        t.Call("repair/process", retry, () => p.Process(retry));
        t.Call("repair/complete", 1030000, () => { p.Complete(1030000); return null; });
        return t.Finish();
    }
    static object TimeScenario(long start, bool force)
    {
        var t = new Trace(); Configure(t.Actor, "translation", 1, false); t.Actor.TranslationBehavior.DesiredDeceleration = 0;
        var stamps = new long[] { start, start, unchecked(start + 1), start, unchecked(start - 1), unchecked(start + 10000),
            unchecked(start + long.MaxValue / 2), unchecked(start + long.MaxValue - 100), unchecked(start - 1000), long.MinValue, long.MaxValue };
        for (var i = 0; i < stamps.Length; i++)
        { var stamp = stamps[i]; var complete = force && i == 3; t.Call(complete ? "complete" : "process", stamp, () => { if (complete) { t.Actor.Complete(stamp); return null; } return t.Actor.Process(stamp); }); }
        t.Call("final-complete", start, () => { t.Actor.Complete(start); return null; });
        return t.Finish();
    }
    static object Shared(string kind, bool reverse, int running)
    {
        var a = new Trace(); var b = new Trace(); var shared = New(kind);
        SetBehavior(shared, kind == "R" ? "R.V" : kind + ".VX", 2);
        if (kind == "E") SetBehavior(shared, "E.VY", 2);
        SetBehavior(shared, kind + ".Decel", 0.5f);
        if (reverse) { Attach(b.Actor, kind, shared); Attach(a.Actor, kind, shared); }
        else { Attach(a.Actor, kind, shared); Attach(b.Actor, kind, shared); }
        if (running is 1 or 2) a.Call("start-a", 1000000, () => a.Actor.Process(1000000));
        if (running == 2) b.Call("start-b", 1000000, () => b.Actor.Process(1000000));
        a.Call("shared-write", null, () => { SetBehavior(shared, kind == "R" ? "R.V" : kind + ".VX", 3); return a.Behavior(shared); });
        a.Call("continue-a", 1010000, () => a.Actor.Process(1010000));
        b.Call("continue-b", 1010000, () => b.Actor.Process(1010000));
        a.Call("detach-a", null, () => { Attach(a.Actor, kind, New(kind)); return null; });
        b.Call("shared-write-after-detach", null, () => { SetBehavior(shared, kind + ".Decel", 1); return b.Behavior(shared); });
        return new { a = a.Finish(), b = b.Finish(), same = ReferenceEquals(Get(b.Actor, kind), shared) };
    }
    static object Callback(string phase, string action)
    {
        var t = new Trace(); Configure(t.Actor, "combined", 2, false); var once = false;
        Action callback = () =>
        {
            if (once) return; once = true;
            t.Call("callback/" + action, 1000000, () =>
            {
                switch (action)
                {
                    case "throw": throw new CallbackSentinelException(phase);
                    case "process": return t.Actor.Process(1000000);
                    case "complete": t.Actor.Complete(1000000); break;
                    case "origin": t.Actor.InitialOriginX = 7; break;
                    case "replace": t.Actor.TranslationBehavior = new(); break;
                    case "mutate": t.Actor.TranslationBehavior.DesiredDisplacement = 12; break;
                    case "unsubscribe": t.Detach(); break;
                    case "subscribe": t.AttachExtra(); break;
                }
                return null;
            }, propagate: action == "throw");
        };
        if (phase == "Delta") t.DeltaAction = callback; else t.CompletedAction = callback;
        t.Call("process", 1000000, () => t.Actor.Process(1000000));
        t.Call("same-time", 1000000, () => t.Actor.Process(1000000));
        t.Call("advance", 1010000, () => t.Actor.Process(1010000));
        t.Call("force", 1020000, () => { t.Actor.Complete(1020000); return null; });
        t.Call("repeat-force", 1020000, () => { t.Actor.Complete(1020000); return null; });
        t.Call("after", 1030000, () => t.Actor.Process(1030000));
        return t.Finish();
    }
    static object Subscription(int mode)
    {
        var t = new Trace(); Configure(t.Actor, "translation", 2, false);
        t.Detach();
        if (mode is 1 or 3 or 4 or 5 or 6 or 7) t.Actor.Delta += t.OnDelta;
        if (mode is 2 or 3 or 4 or 5 or 6 or 7) t.Actor.Completed += t.OnCompleted;
        if (mode is 4 or 5) { t.Actor.Delta += t.OnDelta; t.Actor.Completed += t.OnCompleted; }
        if (mode == 5) { t.Actor.Delta -= t.OnDelta; t.Actor.Completed -= t.OnCompleted; }
        if (mode == 6) t.AttachExtra();
        if (mode == 7) { t.Actor.Delta -= t.OnDelta; t.Actor.Completed -= t.OnCompleted; t.Detach(); }
        t.Call("start", 1000000, () => t.Actor.Process(1000000));
        t.Call("advance", 1010000, () => t.Actor.Process(1010000));
        t.Call("complete", 1020000, () => { t.Actor.Complete(1020000); return null; });
        return t.Finish();
    }
    static object Threshold(string field, int offset, int sign)
    {
        double threshold = field.EndsWith("Decel", StringComparison.Ordinal) ? 100000000 * 2.2204460492503131e-16
            : field.Contains("Target", StringComparison.Ordinal) ? 2.2204460492503131e-16 : 10000 * 2.2204460492503131e-16;
        var value = F(unchecked((uint)(BitConverter.SingleToInt32Bits((float)threshold) + offset))) * sign;
        var t = new Trace(); Configure(t.Actor, "combined", 1, false);
        t.Call("threshold-write/" + field, null, () => { Set(t.Actor, field, value); return new { supplied = Float(value), threshold = Double(threshold) }; });
        foreach (var stamp in new long[] { 1000000, 1000001, 1009999, 1010000, 1010001, 1000000000 })
            t.Call("process", stamp, () => t.Actor.Process(stamp));
        return t.Finish();
    }
    static object Boundary(float radius, float decel)
    {
        var t = new Trace(); Configure(t.Actor, "contraction", 1, false);
        t.Actor.ExpansionBehavior.InitialRadius = radius; t.Actor.ExpansionBehavior.DesiredDeceleration = decel;
        foreach (var stamp in new long[] { 1000000, 1000001, 1004999, 1005000, 1005001, 1009999, 1010000, 1010001, 1020000, 1100000 })
            t.Call("process", stamp, () => t.Actor.Process(stamp));
        return t.Finish();
    }
    static object History(int mode)
    {
        var t = new Trace(); Configure(t.Actor, "combined", 2, false);
        t.DelayVelocityReads = mode is 1 or 2 or 3; t.ReadYFirst = mode is 2 or 4;
        t.Call("start", mode == 0 ? 0 : 1000000, () => t.Actor.Process(mode == 0 ? 0 : 1000000));
        t.Call("advance", 1010000, () => t.Actor.Process(1010000));
        t.Call("complete", 1020000, () => { t.Actor.Complete(1020000); return null; });
        t.Call("reset", null, () =>
        {
            switch (mode)
            {
                case 0: case 1: t.Actor.InitialOriginX = t.Actor.InitialOriginX; break;
                case 2: t.Actor.TranslationBehavior.InitialVelocityX = t.Actor.TranslationBehavior.InitialVelocityX; break;
                case 3: t.Actor.TranslationBehavior = t.Actor.TranslationBehavior; break;
                case 4: t.Actor.TranslationBehavior.DesiredDisplacement = 8; t.Actor.TranslationBehavior.DesiredDeceleration = 1; break;
                case 5: t.Actor.RotationBehavior.DesiredRotation = 8; t.Actor.RotationBehavior.DesiredDeceleration = 1; break;
                case 6: t.Actor.ExpansionBehavior.DesiredExpansionX = 8; t.Actor.ExpansionBehavior.DesiredExpansionY = 8; t.Actor.ExpansionBehavior.DesiredDeceleration = 1; break;
                case 7: t.Actor.InitialOriginY = F(0x80000000); break;
                case 8: t.Actor.SetParameters(new InertiaTranslationBehavior2D { InitialVelocityX = 3, DesiredDeceleration = 1 }); break;
            }
            return null;
        });
        t.DelayVelocityReads = false;
        t.Call("restart-same", 1000000, () => t.Actor.Process(1000000));
        t.Call("restart-later", 1030000, () => t.Actor.Process(1030000));
        t.Call("complete-again", 1040000, () => { t.Actor.Complete(1040000); return null; });
        return t.Finish();
    }

    static InertiaParameters2D New(string kind) => kind switch { "T" => new InertiaTranslationBehavior2D(), "R" => new InertiaRotationBehavior2D(), "E" => new InertiaExpansionBehavior2D(), _ => throw new ArgumentException(kind) };
    static InertiaParameters2D Get(InertiaProcessor2D p, string kind) => kind switch { "T" => p.TranslationBehavior, "R" => p.RotationBehavior, "E" => p.ExpansionBehavior, _ => throw new ArgumentException(kind) };
    static void Attach(InertiaProcessor2D p, string kind, InertiaParameters2D? b)
    {
        switch (kind) { case "T": p.TranslationBehavior = (InertiaTranslationBehavior2D)b!; break; case "R": p.RotationBehavior = (InertiaRotationBehavior2D)b!; break; case "E": p.ExpansionBehavior = (InertiaExpansionBehavior2D)b!; break; default: throw new ArgumentException(kind); }
    }
    static void Set(InertiaProcessor2D p, string field, float value)
    {
        if (field == "OriginX") p.InitialOriginX = value;
        else if (field == "OriginY") p.InitialOriginY = value;
        else SetBehavior(Get(p, field[..1]), field, value);
    }
    static void SetBehavior(InertiaParameters2D behavior, string field, float value)
    {
        switch (field)
        {
            case "T.VX": ((InertiaTranslationBehavior2D)behavior).InitialVelocityX = value; break;
            case "T.VY": ((InertiaTranslationBehavior2D)behavior).InitialVelocityY = value; break;
            case "T.Decel": ((InertiaTranslationBehavior2D)behavior).DesiredDeceleration = value; break;
            case "T.Target": ((InertiaTranslationBehavior2D)behavior).DesiredDisplacement = value; break;
            case "R.V": ((InertiaRotationBehavior2D)behavior).InitialVelocity = value; break;
            case "R.Decel": ((InertiaRotationBehavior2D)behavior).DesiredDeceleration = value; break;
            case "R.Target": ((InertiaRotationBehavior2D)behavior).DesiredRotation = value; break;
            case "E.Radius": ((InertiaExpansionBehavior2D)behavior).InitialRadius = value; break;
            case "E.VX": ((InertiaExpansionBehavior2D)behavior).InitialVelocityX = value; break;
            case "E.VY": ((InertiaExpansionBehavior2D)behavior).InitialVelocityY = value; break;
            case "E.Decel": ((InertiaExpansionBehavior2D)behavior).DesiredDeceleration = value; break;
            case "E.TargetX": ((InertiaExpansionBehavior2D)behavior).DesiredExpansionX = value; break;
            case "E.TargetY": ((InertiaExpansionBehavior2D)behavior).DesiredExpansionY = value; break;
            default: throw new ArgumentException(field);
        }
    }

    sealed class Trace
    {
        public readonly InertiaProcessor2D Actor = new();
        readonly Dictionary<object, int> identities = new(ReferenceEqualityComparer.Instance);
        readonly List<object> calls = []; readonly List<object> events = []; readonly List<object> retained = [];
        readonly object constructed;
        public Action? DeltaAction, CompletedAction;
        public bool DelayVelocityReads, ReadYFirst;
        public int DeltaCount, CompletedCount; public bool AllSendersMatch = true;
        int callIndex, eventIndex;
        public Trace() { constructed = State(Actor); Actor.Delta += OnDelta; Actor.Completed += OnCompleted; }
        int? Id(object? value) { if (value is null) return null; if (!identities.TryGetValue(value, out var id)) { id = identities.Count + 1; identities.Add(value, id); } return id; }
        public object State(InertiaProcessor2D p) => new { identity = Id(p), running = p.IsRunning, originX = Float(p.InitialOriginX), originY = Float(p.InitialOriginY), translation = Behavior(p.TranslationBehavior), rotation = Behavior(p.RotationBehavior), expansion = Behavior(p.ExpansionBehavior), repeatTranslation = ReferenceEquals(p.TranslationBehavior, p.TranslationBehavior), repeatRotation = ReferenceEquals(p.RotationBehavior, p.RotationBehavior), repeatExpansion = ReferenceEquals(p.ExpansionBehavior, p.ExpansionBehavior) };
        public object? Behavior(InertiaParameters2D? b) => b switch
        {
            null => null,
            InertiaTranslationBehavior2D t => new { identity = Id(t), type = t.GetType().FullName, vx = Float(t.InitialVelocityX), vy = Float(t.InitialVelocityY), deceleration = Float(t.DesiredDeceleration), target = Float(t.DesiredDisplacement) },
            InertiaRotationBehavior2D r => new { identity = Id(r), type = r.GetType().FullName, velocity = Float(r.InitialVelocity), deceleration = Float(r.DesiredDeceleration), target = Float(r.DesiredRotation) },
            InertiaExpansionBehavior2D e => new { identity = Id(e), type = e.GetType().FullName, radius = Float(e.InitialRadius), vx = Float(e.InitialVelocityX), vy = Float(e.InitialVelocityY), deceleration = Float(e.DesiredDeceleration), targetX = Float(e.DesiredExpansionX), targetY = Float(e.DesiredExpansionY) },
            _ => throw new ArgumentException("Unexpected public behavior")
        };
        public void Call(string name, long? timestamp, Func<object?> action, bool propagate = false)
        {
            var index = ++callIndex; var before = State(Actor); var firstEvent = eventIndex;
            object? result = null; Exception? failure = null;
            try { result = action(); } catch (Exception e) { failure = e; }
            calls.Add(new { index, name, timestamp = timestamp.HasValue ? Timestamp(timestamp.Value) : null, before, result, error = failure is null ? null : Diagnostic(failure), after = State(Actor), firstEvent, lastEvent = eventIndex,
                retained = DelayVelocityReads ? null : Retained() });
            if (failure is not null && propagate) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }
        public void OnDelta(object? sender, Manipulation2DDeltaEventArgs args)
        {
            DeltaCount++; AllSendersMatch &= ReferenceEquals(sender, Actor); retained.Add(args);
            events.Add(new { index = ++eventIndex, handler = "primary", kind = "Delta", sender = Id(sender), senderIsProcessor = ReferenceEquals(sender, Actor), state = State(Actor), args = DeltaArgs(args, !DelayVelocityReads) });
            DeltaAction?.Invoke();
        }
        public void OnCompleted(object? sender, Manipulation2DCompletedEventArgs args)
        {
            CompletedCount++; AllSendersMatch &= ReferenceEquals(sender, Actor); retained.Add(args);
            events.Add(new { index = ++eventIndex, handler = "primary", kind = "Completed", sender = Id(sender), senderIsProcessor = ReferenceEquals(sender, Actor), state = State(Actor), args = CompletedArgs(args, !DelayVelocityReads) });
            CompletedAction?.Invoke();
        }
        public void Detach() { Actor.Delta -= OnDelta; Actor.Completed -= OnCompleted; }
        public void AttachExtra()
        {
            Actor.Delta += (sender, args) => events.Add(new { index = ++eventIndex, handler = "extra", kind = "Delta", senderIsProcessor = ReferenceEquals(sender, Actor), state = State(Actor), args = DeltaArgs(args, true) });
            Actor.Completed += (sender, args) => events.Add(new { index = ++eventIndex, handler = "extra", kind = "Completed", senderIsProcessor = ReferenceEquals(sender, Actor), state = State(Actor), args = CompletedArgs(args, true) });
        }
        object DeltaArgs(Manipulation2DDeltaEventArgs a, bool velocity) => new { identity = Id(a), type = a.GetType().FullName, originX = Float(a.OriginX), originY = Float(a.OriginY), deltaIdentity = Id(a.Delta), cumulativeIdentity = Id(a.Cumulative), velocitiesIdentity = Id(a.Velocities), velocityIsZero = ReferenceEquals(a.Velocities, ManipulationVelocities2D.Zero), delta = Delta(a.Delta), cumulative = Delta(a.Cumulative), velocities = velocity ? ReadVelocity(a.Velocities) : EarlyVelocity(a.Velocities), repeatDelta = ReferenceEquals(a.Delta, a.Delta), repeatCumulative = ReferenceEquals(a.Cumulative, a.Cumulative), repeatVelocity = ReferenceEquals(a.Velocities, a.Velocities) };
        object CompletedArgs(Manipulation2DCompletedEventArgs a, bool velocity) => new { identity = Id(a), type = a.GetType().FullName, originX = Float(a.OriginX), originY = Float(a.OriginY), totalIdentity = Id(a.Total), velocitiesIdentity = Id(a.Velocities), velocityIsZero = ReferenceEquals(a.Velocities, ManipulationVelocities2D.Zero), total = Delta(a.Total), velocities = velocity ? ReadVelocity(a.Velocities) : EarlyVelocity(a.Velocities), repeatTotal = ReferenceEquals(a.Total, a.Total), repeatVelocity = ReferenceEquals(a.Velocities, a.Velocities) };
        object? EarlyVelocity(ManipulationVelocities2D v) => ReadYFirst ? new { expansionYOnly = Float(v.ExpansionVelocityY) } : null;
        object ReadVelocity(ManipulationVelocities2D v) { if (ReadYFirst) { _ = v.ExpansionVelocityY; _ = v.LinearVelocityY; } return Velocity(v); }
        object[] Retained() => retained.Select(a => a is Manipulation2DDeltaEventArgs d ? DeltaArgs(d, true) : CompletedArgs((Manipulation2DCompletedEventArgs)a, true)).ToArray();
        public object Finish() => new { culture = CultureInfo.CurrentCulture.Name, uiCulture = CultureInfo.CurrentUICulture.Name, constructed, calls = calls.ToArray(), events = events.ToArray(), after = State(Actor), retained = Retained(), zero = Velocity(ManipulationVelocities2D.Zero), deltaCount = DeltaCount, completedCount = CompletedCount, AllSendersMatch };
    }
    static object Delta(ManipulationDelta2D d) => new { type = d.GetType().FullName, x = Float(d.TranslationX), y = Float(d.TranslationY), rotation = Float(d.Rotation), scaleX = Float(d.ScaleX), scaleY = Float(d.ScaleY), expansionX = Float(d.ExpansionX), expansionY = Float(d.ExpansionY) };
    static object Velocity(ManipulationVelocities2D v) => new { type = v.GetType().FullName, x = Float(v.LinearVelocityX), y = Float(v.LinearVelocityY), angular = Float(v.AngularVelocity), expansionX = Float(v.ExpansionVelocityX), expansionY = Float(v.ExpansionVelocityY) };
    static object Timestamp(long value) => new { type = typeof(long).FullName, value = L(value), bits = unchecked((ulong)value).ToString("x16", CultureInfo.InvariantCulture), milliseconds = Double(value / 10000.0) };
    static string L(long value) => value.ToString(CultureInfo.InvariantCulture);
    static string Hex(uint value) => value.ToString("x8", CultureInfo.InvariantCulture);
    static float F(uint bits) => BitConverter.Int32BitsToSingle(unchecked((int)bits));
    static string FloatHex(float value) => Hex(unchecked((uint)BitConverter.SingleToInt32Bits(value)));
    static object Float(float value) => new { type = typeof(float).FullName, text = value.ToString("R", CultureInfo.InvariantCulture), bits = FloatHex(value), classification = float.IsNaN(value) ? "NaN" : float.IsPositiveInfinity(value) ? "+Infinity" : float.IsNegativeInfinity(value) ? "-Infinity" : value == 0 ? (BitConverter.SingleToInt32Bits(value) < 0 ? "-Zero" : "+Zero") : float.IsSubnormal(value) ? "Subnormal" : "Finite" };
    static object Double(double value) => new { type = typeof(double).FullName, text = value.ToString("R", CultureInfo.InvariantCulture), bits = unchecked((ulong)BitConverter.DoubleToInt64Bits(value)).ToString("x16", CultureInfo.InvariantCulture) };
    static object? Actual(object? value) => value switch { null => null, float f => Float(f), double d => Double(d), long l => Timestamp(l), _ => new { type = value.GetType().AssemblyQualifiedName, text = Convert.ToString(value, CultureInfo.InvariantCulture) } };
    // Nine recursively retained diagnostic fields. Only stack is eligible for future projection.
    static object Diagnostic(Exception e) => new { type = e.GetType().AssemblyQualifiedName, message = e.Message, hresult = e.HResult, parameter = (e as ArgumentException)?.ParamName,
        actualValue = e is ArgumentOutOfRangeException range ? Actual(range.ActualValue) : null, stack = e.StackTrace, inner = e.InnerException is null ? null : Diagnostic(e.InnerException),
        loaderExceptions = e is ReflectionTypeLoadException load ? load.LoaderExceptions.Select(x => x is null ? null : Diagnostic(x)).ToArray() : null,
        aggregateExceptions = e is AggregateException aggregate ? aggregate.InnerExceptions.Select(Diagnostic).ToArray() : null };
    static object Attempt(Func<object?> action) { try { return new { result = action(), error = (object?)null }; } catch (Exception e) { return new { result = (object?)null, error = Diagnostic(e) }; } }
    sealed class CallbackSentinelException(string phase) : Exception("V454 callback sentinel: " + phase) { }
    // Lossless storage factoring, never a comparison projection. Every getter is still read
    // at its original call/event/retained-read boundary. Freeze each whole observation before
    // retaining it, then intern JSON object values rather than live actor/list references.
    // Snapshot references are one-based and point only backwards, so expansion is acyclic.
    sealed class SnapshotStore
    {
        readonly Dictionary<string, int> ids = new(StringComparer.Ordinal);
        readonly List<JsonElement> entries = [];
        public int Count => entries.Count;
        public JsonElement[] Entries() => entries.ToArray();
        public object? Capture(JsonElement value)
        {
            if (value.ValueKind == JsonValueKind.Array)
                return value.EnumerateArray().Select(Capture).ToArray();
            if (value.ValueKind != JsonValueKind.Object) return value.Clone();
            var fields = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (var field in value.EnumerateObject())
            {
                if (field.Name == "$snapshot") throw new InvalidOperationException("Reserved snapshot marker in actual observation.");
                // All nine recursively typed diagnostic fields stay together and unchanged.
                fields.Add(field.Name, field.Name == "error" ? field.Value.Clone() : Capture(field.Value));
            }
            var frozen = JsonSerializer.SerializeToElement(fields);
            var key = frozen.GetRawText();
            if (!ids.TryGetValue(key, out var id))
            {
                id = entries.Count + 1;
                ids.Add(key, id);
                entries.Add(frozen);
            }
            return new Dictionary<string, int>(StringComparer.Ordinal) { ["$snapshot"] = id };
        }
    }
    sealed class Rows(int expectedScenarioCount, bool factorSnapshots)
    {
        const int MaxInnerJsonBytes = 15000000;
        readonly List<object> rows = []; readonly HashSet<string> ids = new(StringComparer.Ordinal);
        readonly SnapshotStore snapshots = new();
        public void Add(string id, Func<object?> action)
        {
            if (rows.Count >= expectedScenarioCount || rows.Count >= 10000)
                throw new InvalidOperationException("V466 source scenario count exceeded before observation: " + id);
            if (!ids.Add(id)) throw new InvalidOperationException("Duplicate observation ID: " + id);
            // Serialization here freezes this row before a later scenario can run. This is
            // also an explicit guarantee against future mutable collection capture changes.
            var observation = JsonSerializer.SerializeToElement(Attempt(action));
            object? result = factorSnapshots ? snapshots.Capture(observation.GetProperty("result")) : observation.GetProperty("result").Clone();
            rows.Add(new { id, observation = new { result, error = observation.GetProperty("error").Clone() } });
        }
        public string Json()
        {
            if (rows.Count != expectedScenarioCount)
                throw new InvalidOperationException("V466 source scenario count mismatch: " + rows.Count.ToString(CultureInfo.InvariantCulture));
            var output = rows.ToArray();
            if (factorSnapshots)
            {
                const string tableId = "corpus/immutable-snapshots";
                if (!ids.Add(tableId)) throw new InvalidOperationException("Duplicate snapshot table ID.");
                output = output.Concat(new object[] { new { id = tableId, observation = new { result = new {
                    encoding = "rpf-public-observation-object-dag-v1", scenarioCount = expectedScenarioCount,
                    indexBase = 1, referenceProperty = "$snapshot", snapshotCount = snapshots.Count,
                    entries = snapshots.Entries() }, error = (object?)null } } }).ToArray();
            }
            if (output.Length > 10000) throw new InvalidOperationException("V466 source outer row bound exceeded.");
            // Refuse the entire result before CallerHost wraps .result as a JSON string.
            // Never truncate, sample away, suppress or silently replace an actual value.
            var json = JsonSerializer.Serialize(output);
            var bytes = Encoding.UTF8.GetByteCount(json);
            if (bytes > MaxInnerJsonBytes)
                throw new InvalidOperationException("V466 inner JSON UTF-8 byte budget exceeded: " + bytes.ToString(CultureInfo.InvariantCulture) + " > " + MaxInnerJsonBytes.ToString(CultureInfo.InvariantCulture));
            return json;
        }
    }
}

using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Windows.Input.Manipulations;

// Public genuine-oracle consumer. Never compile guidance or derive expected values from RPF.
public static class ManipulationProcessorReferenceCalls
{
    // 26 finite values and six invalid values; paired dimensions avoid a Cartesian explosion.
    static readonly uint[] Finite = [0, 0x80000000, 1, 0x80000001, 0x007fffff, 0x807fffff,
        0x00800000, 0x80800000, 0x3eaaaaab, 0x3f000000, 0xbf000000, 0x3f7fffff,
        0x3f800000, 0x3f800001, 0xbf800000, 0x3fc00000, 0xbfc00000, 0x40000000,
        0xc0000000, 0x40400000, 0x40800000, 0x41200000, 0xc1200000, 0x7f7ffffe,
        0x7f7fffff, 0xff7fffff];
    static readonly uint[] Nonfinite = [0x7f800000, 0xff800000, 0x7fc00000, 0xffc00000, 0x7fc12345, 0x7f800001];
    static readonly int[] Masks = [.. Enumerable.Range(0, 16), -1, 16, int.MinValue, int.MaxValue];

    public static string Availability()
    {
        var rows = new Rows();
        rows.Add("all-public-rows", () =>
        {
            // Public metadata only; exact declarations remain independently pinned in Guidance.
            var types = new[] { typeof(ManipulationProcessor2D), typeof(Manipulation2DStartedEventArgs),
                typeof(Manipulation2DDeltaEventArgs), typeof(Manipulation2DCompletedEventArgs), typeof(ManipulationDelta2D), typeof(ManipulationVelocities2D) };
            var counts = new[] { 23, 4, 10, 8, 14, 11 };
            var records = new List<object>();
            for (var i = 0; i < types.Length; i++)
            {
                var members = types[i].GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
                if (members.Length != counts[i]) throw new InvalidOperationException("Unexpected public row count: " + types[i].FullName);
                records.Add(new { type = types[i].FullName, rows = members.Select(m => new { kind = m.MemberType.ToString(), name = m.Name, signature = m.ToString() }).OrderBy(m => m.name, StringComparer.Ordinal).ThenBy(m => m.signature, StringComparer.Ordinal).ToArray() });
            }
            return records;
        });
        rows.Add("typed-all-public-calls-shared-event-getters", () =>
        {
            var pivot = new ManipulationPivot2D { X = 0, Y = 0, Radius = 10 };
            var first = new ManipulationProcessor2D(Manipulations2D.All);
            var t = new Trace(new ManipulationProcessor2D(Manipulations2D.All, pivot), 1);
            EventHandler<Manipulation2DStartedEventArgs> s = (_, _) => { };
            EventHandler<Manipulation2DDeltaEventArgs> d = (_, _) => { };
            EventHandler<Manipulation2DCompletedEventArgs> c = (_, _) => { };
            t.Actor.Started += s; t.Actor.Started -= s; t.Actor.Delta += d; t.Actor.Delta -= d; t.Actor.Completed += c; t.Actor.Completed -= c;
            t.Actor.MinimumScaleRotateRadius = t.Actor.MinimumScaleRotateRadius;
            t.Actor.SupportedManipulations = t.Actor.SupportedManipulations;
            t.Actor.Pivot = t.Actor.Pivot; t.Actor.SetParameters(pivot);
            t.Process(0, [M(1, 100, 0), M(2, -100, 0)]);
            t.Process(100000, [M(1, 110, 10), M(2, -110, -10)]);
            t.Complete(200000); t.Read("availability/all");
            if (t.StartedCount == 0 || t.DeltaCount == 0 || t.CompletedCount == 0) throw new InvalidOperationException("Real events unavailable.");
            return new { first = t.Settings(first), trace = t.Finish(), zero = Velocity(ManipulationVelocities2D.Zero), zeroStable = ReferenceEquals(ManipulationVelocities2D.Zero, ManipulationVelocities2D.Zero) };
        });
        return rows.Json();
    }

    public static string Run()
    {
        var rows = new Rows(expectedScenarioCount: 80, factorSnapshots: true);
        var oldCulture = CultureInfo.CurrentCulture; var oldUi = CultureInfo.CurrentUICulture;
        try
        {
            foreach (var culture in new[] { "", "en-US", "fr-FR", "tr-TR" })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
                var prefix = culture == "" ? "invariant" : culture;
                for (var mode = 0; mode < 4; mode++)
                {
                    var captured = mode;
                    rows.Add($"{prefix}/rotation/{mode}", () => SupplementalRotation(captured));
                    rows.Add($"{prefix}/smoothing-age/{mode}", () => SupplementalAge(captured));
                    rows.Add($"{prefix}/scale-overflow/{mode}", () => SupplementalScale(captured));
                    rows.Add($"{prefix}/membership-completion/{mode}", () => SupplementalCompletion(captured));
                    rows.Add($"{prefix}/pinned-radius/{mode}", () => SupplementalPinned(captured));
                }
            }
        }
        finally { CultureInfo.CurrentCulture = oldCulture; CultureInfo.CurrentUICulture = oldUi; }
        return rows.Json();
    }

    static object SupplementalRotation(int mode)
    {
        var single = (mode & 2) != 0;
        var clockwise = (mode & 1) == 0;
        var actor = new ManipulationProcessor2D(single ? Manipulations2D.Rotate : Manipulations2D.All,
            single ? new ManipulationPivot2D { X = 0, Y = 0, Radius = 1 } : null);
        var t = new Trace(actor, 1);
        // Exact cardinal inputs: no platform-dependent trigonometric input generation.
        float[] xs = [100, 0, -100, 0];
        float[] ys = [0, 100, 0, -100];
        for (var step = 0; step <= 12; step++)
        {
            var index = clockwise ? step % 4 : (4 - step % 4) % 4;
            var first = M(1, xs[index], ys[index]);
            t.Process(step * 10000L, single ? [first] : [first, M(2, -xs[index], -ys[index])]);
        }
        t.Read("rotation/before-completion"); t.Complete(130000); return t.Finish();
    }

    static object SupplementalAge(int mode)
    {
        var t = new Trace(read: 1);
        // Pair radii 20/21 retain strong smoothing. A gap below the last-sample
        // reset boundary still ages several synthetic/older queue members out.
        long[][] times = [ [0, 10000, 1510000, 1520000], [0, 10000, 2000000, 2010000],
            [0, 10000, 2010000, 2020000], [0, 10000, 2010001, 2020001] ];
        for (var i = 0; i < times[mode].Length; i++)
        {
            float radius = i % 2 == 0 ? 20 : 21;
            t.Process(times[mode][i], [M(1, radius, 0), M(2, -radius, 0)]);
        }
        t.Read("age/before-completion"); t.Complete(times[mode][^1] + 10000); return t.Finish();
    }

    static object SupplementalScale(int mode)
    {
        var t = new Trace(read: 1);
        float huge = mode < 2 ? 1e18f : 1e12f;
        long time = 0; int id = 1;
        t.Process(time, [M(id, 20, 0), M(id + 1, -20, 0)]);
        // Replacing both contacts changes the geometric baseline while retaining
        // the public manipulation's cumulative scale. Successive finite expansion
        // factors drive scale to the finite saturation bound, then resume smoothing.
        for (var cycle = 0; cycle < 4; cycle++)
        {
            time += 10000;
            t.Process(time, [M(id, huge, 0), M(id + 1, -huge, 0)]);
            id += 2; time += 10000;
            t.Process(time, [M(id, 20, 0), M(id + 1, -20, 0)]);
        }
        for (var i = 0; i < 4; i++)
        {
            time += mode % 2 == 0 ? 10000 : 1500000;
            float radius = i % 2 == 0 ? 21 : 20;
            t.Process(time, [M(id, radius, 0), M(id + 1, -radius, 0)]);
        }
        t.Read("scale/before-completion"); t.Complete(time + 10000); return t.Finish();
    }

    static object SupplementalCompletion(int mode)
    {
        var t = new Trace(read: 1);
        t.Process(0, [M(int.MinValue, 100, 0), M(int.MaxValue, -100, 0)]);
        t.Process(10000, [M(int.MaxValue, -101, 1), M(int.MinValue, 101, -1)]);
        // The enumerable completes the active manipulation after the outer call
        // snapshots its removal set. The outer call must then handle its stale
        // removal set against the completed, empty sequence without a second event.
        t.Process(30000, CompleteDuringEnumeration(t, mode), "reentrant-enumeration",
            new { mode, completeTimestamp = 20000, yields = mode < 2 ? "empty" : "one-new-contact" });
        t.Complete(40000); t.Complete(50000);
        t.Process(60000, [M(0, 20, 0), M(-1, -20, 0)]);
        t.Process(70000, [M(-1, -21, 1), M(0, 21, -1)]);
        t.Process(80000, []); return t.Finish();
    }

    static IEnumerable<Manipulator2D> CompleteDuringEnumeration(Trace t, int mode)
    {
        t.Note("enumerator/begin", mode);
        if ((mode & 1) == 0) t.Complete(20000);
        else t.Process(20000, [], "enumerator/nested-removal");
        if (mode >= 2) yield return M(123, 3, 4);
        t.Note("enumerator/end", mode);
    }

    static object SupplementalPinned(int mode)
    {
        var pivot = new ManipulationPivot2D { X = 0, Y = 0, Radius = 20 };
        var t = new Trace(new ManipulationProcessor2D(Manipulations2D.Rotate | Manipulations2D.Scale, pivot), 1);
        float oldX = mode == 0 ? 0 : mode == 1 ? -30 : -20;
        float newX = mode == 0 ? 10 : mode == 1 ? -10 : mode == 2 ? -20 : -21;
        t.Process(0, [M(1, oldX, 0), M(2, oldX + 100, 0)]);
        t.Process(10000, [M(1, newX, 0), M(2, newX + 100, 0)]);
        t.Process(20000, [M(1, -newX, 1), M(2, 100 - newX, -1)]);
        t.Complete(30000); return t.Finish();
    }

    static Manipulator2D M(int id, float x, float y) => new(id, x, y);
    static ManipulationPivot2D? Pivot(int mode) => mode switch
    { 0 => null, 1 => new(), 2 => new() { X = 0 }, 3 => new() { X = 0, Y = 0, Radius = 20 },
        4 => new() { X = 10, Y = -20, Radius = 40 }, _ => new() { Y = 0 } };
    static object Construction(int mask, int pivot)
    {
        var rows = new Rows();
        rows.Add("one-argument", () => { var t = new Trace(new((Manipulations2D)mask)); return t.Finish(); });
        rows.Add("two-arguments", () => { var t = new Trace(new((Manipulations2D)mask, Pivot(pivot))); t.Process(0, [M(1, 3, 4)]); t.Complete(10000); return t.Finish(); });
        return rows.Values;
    }
    static object Bits(bool active, string field, float value)
    {
        var t = new Trace(); if (active) t.Process(0, [M(1, 100, 0), M(2, -100, 0)]);
        t.Call("write/" + field, null, new { value = Float(value) }, () =>
        {
            if (field == "minimum") t.Actor.MinimumScaleRotateRadius = value;
            else if (field.StartsWith("pivot", StringComparison.Ordinal))
            {
                var pivot = new ManipulationPivot2D { X = 0, Y = 0, Radius = 20 }; t.Actor.Pivot = pivot;
                if (field == "pivot-x") pivot.X = value; else if (field == "pivot-y") pivot.Y = value; else pivot.Radius = value;
                t.Actor.SetParameters(pivot);
            }
            else { var m = field == "position-x" ? M(1, value, 10) : M(1, 10, value); t.Process(10000, [m]); }
            return Float(value);
        });
        t.Process(20000, [M(1, 110, 10), M(2, -110, -10)]); t.Complete(30000); return t.Finish();
    }
    static object Mask(bool active, int mask)
    {
        var t = new Trace(); if (active) t.Process(0, [M(1, 100, 0), M(2, -100, 0)]);
        t.Call("set-mask", null, mask, () => { t.Actor.SupportedManipulations = (Manipulations2D)mask; return null; });
        t.Process(10000, [M(1, 110, 20), M(2, -110, -20)]); t.Complete(20000); return t.Finish();
    }
    static object Parameters(int mode)
    {
        var t = new Trace(); var pivot = new ManipulationPivot2D { X = 0, Y = 0, Radius = 20 };
        if ((mode & 1) != 0) t.Process(0, [M(1, 100, 0)]);
        t.Call("parameters", null, mode, () => { if (mode < 2) t.Actor.SetParameters(null!); else if (mode < 4) t.Actor.Pivot = null!; else if (mode < 6) t.Actor.SetParameters(pivot); else t.Actor.Pivot = pivot; return new { identity = ReferenceEquals(t.Actor.Pivot, pivot) }; });
        t.Process(10000, [M(1, 0, 100)]);
        t.Call("mutate-live-pivot", null, null, () => { pivot.X = 10; pivot.Y = -10; pivot.Radius = 50; return null; });
        t.Process(20000, [M(1, -100, 0)]); t.Actor.Pivot = new() { X = 1, Y = 2, Radius = 0 };
        t.Process(30000, [M(1, 0, -100)]); t.Complete(40000); return t.Finish();
    }
    static object Trajectory(int mask, int shape)
    {
        var t = new Trace(new((Manipulations2D)mask, shape >= 7 ? Pivot(shape - 7) : null), shape % 4);
        for (var i = 0; i < 13; i++)
        {
            float x = 100 + i * 4, y = i * 3;
            Manipulator2D[] contacts = shape switch
            {
                0 => [M(1, i * 8, i * 12)], 1 => [M(1, x, 0), M(2, -x, 0)],
                2 => [M(1, x, y), M(2, -x, -y)], 3 => [M(1, 100 - i * 8, 0), M(2, -100 + i * 8, 0)],
                4 => [M(1, 0, 0), M(2, x, y), M(3, -x, -y)],
                5 => [M(1, i % 4 == 0 ? 100 : i % 4 == 2 ? -100 : 0, i % 4 == 1 ? 100 : i % 4 == 3 ? -100 : 0), M(2, 0, 0)],
                6 => [M(1, 0, 0), M(2, 0, 0)], _ => [M(1, i % 4 == 0 ? 100 : i % 4 == 2 ? -100 : 0, i % 4 == 1 ? 100 : i % 4 == 3 ? -100 : 0)]
            };
            t.Process(i * 100000L, contacts); if (i == 3) t.Read("after-later-process");
        }
        t.Process(1400000, []); t.Read("after-removal-completion"); t.Process(0, [M(9, 4, 5)]); t.Read("after-reset"); t.Complete(10000); return t.Finish();
    }
    static object History(int mode, long gap)
    {
        var t = new Trace(read: mode); t.Process(0, [M(1, 0, 0)]);
        for (var i = 1; i <= 12; i++) t.Process(i * 100000, [M(1, i * i, -i)]);
        t.Read("after-history");
        for (var i = 1; i <= 7; i++) t.Process(1200000 + i * gap, [M(1, 144, -12)]);
        t.Read("after-stationary"); t.Process(1200000 + 8 * gap, [M(1, 150, -15)]); t.Complete(1200000 + 9 * gap); t.Read("completed");
        t.Process(-10000, [M(2, 0, 0)]); t.Process(0, [M(2, 30, 60)]); t.Read("new-sequence"); t.Complete(10000); return t.Finish();
    }
    static object Deferred(int read, int stage)
    {
        var t = new Trace(read: read);
        t.Process(0, [M(1, 100, 0), M(2, -100, 0)]);
        t.Process(100000, [M(1, 120, 20), M(2, -120, -20)]);
        if (stage == 0) t.Read("first-immediate-after-process");
        t.Process(200000, [M(1, 150, 60), M(2, -150, -60)]);
        t.Process(300000, [M(1, 150, 60), M(2, -150, -60)]);
        if (stage == 1) t.Read("first-after-later-process");
        t.Complete(400000);
        if (stage == 2) t.Read("first-after-completion");
        t.Process(0, [M(3, 1, 2)]); t.Process(100000, [M(3, 101, 202)]);
        if (stage == 3) t.Read("first-after-reset-and-new-motion");
        t.Complete(200000); t.Read("repeat-after-second-completion"); return t.Finish();
    }
    static object Time(long start, int mode)
    {
        var t = new Trace(read: mode);
        var stamps = new long[] { start, start, unchecked(start + 1), unchecked(start + 9999), unchecked(start + 10000), unchecked(start - 1), unchecked(start + long.MaxValue), long.MinValue, long.MaxValue };
        for (var i = 0; i < stamps.Length; i++)
        { if (mode == 3 && i % 3 == 2) t.Complete(stamps[i]); else t.Process(stamps[i], [M(1, i, -i)]); }
        t.Complete(start); t.Complete(long.MinValue); t.Process(long.MaxValue, null); t.Process(long.MinValue, []); return t.Finish();
    }
    static object Membership(int mode)
    {
        var t = new Trace(read: mode % 4);
        var ids = mode >= 6 ? new[] { int.MinValue, int.MaxValue, -1 } : new[] { 1, 2, 3 };
        Manipulator2D[][] batches = [[], [M(ids[0], 10, 20)], [M(ids[0], 11, 21), M(ids[1], -50, -20)],
            [M(ids[2], 80, -40), M(ids[1], -40, -30), M(ids[0], 12, 22)],
            [M(ids[2], 90, -30), M(ids[0], 13, 23)], [M(ids[1], 50, -20)],
            [M(ids[1], 51, -19), M(ids[1], 90, 90)], [M(ids[1], 100, 100), M(ids[0], 1, 2), M(ids[0], 3, 4)], [], [M(ids[0], 8, 9)], []];
        for (var i = 0; i < batches.Length; i++)
        { var batch = mode % 2 == 0 ? batches[i] : batches[i].Reverse().ToArray(); t.Process(i * 100000, batch); }
        if (mode % 3 == 0) { t.Process(1200000, null); t.Complete(1300000); }
        return t.Finish();
    }
    static object Threshold(float radius, int mode)
    {
        var t = new Trace(read: mode);
        t.Call("configure", null, Float(radius), () => { t.Actor.MinimumScaleRotateRadius = mode == 3 ? 0 : 20; if (mode == 2) t.Actor.Pivot = new() { X = 0, Y = 0, Radius = radius }; return null; });
        for (var i = 0; i < 14; i++)
        {
            var factor = i < 7 ? 1 + i * 0.01f : 1 - (i - 7) * 0.02f;
            var x = radius * factor; var y = i % 2 == 0 ? 0 : radius * 0.1f;
            var stamp = i < 10 ? i * 150000L : 5000000L + i * 100000;
            t.Call("threshold/build-and-process", stamp, new { x = Float(x), y = Float(y), radius = Float(radius), factor = Float(factor) }, () =>
            { t.Process(stamp, mode == 2 ? [M(1, x, y)] : [M(1, x, y), M(2, -x, -y)]); return null; });
            if (i == 5) t.Call("shrink-smoothing", null, null, () => { t.Actor.MinimumScaleRotateRadius = mode == 1 ? 1 : 20; return null; });
            if (i == 8 && mode == 3) t.Actor.SupportedManipulations = Manipulations2D.Translate;
        }
        t.Complete(7000000); return t.Finish();
    }
    static object Extreme(float value, int mode)
    {
        var t = new Trace(read: mode); t.Actor.MinimumScaleRotateRadius = 0;
        var opposite = -value;
        t.Process(0, [M(1, value, opposite), M(2, opposite, value)]);
        t.Process(100000, [M(1, opposite, value), M(2, value, opposite)]);
        t.Process(200000, [M(1, float.MaxValue, value), M(2, -float.MaxValue, opposite)]);
        t.Process(300000, [M(1, 0, 0), M(2, 0, 0)]);
        t.Process(400000, [M(1, value, value), M(2, opposite, opposite)]); t.Complete(500000); return t.Finish();
    }
    static object Callback(string phase, string action, int read)
    {
        var t = new Trace(read: read); var once = false;
        t.Hook = kind =>
        {
            if (kind != phase || once) return; once = true;
            t.Note("callback/action", new { kind, action });
            switch (action)
            {
                case "throw": throw t.Sentinel;
                case "complete": t.Complete(300000); break;
                case "process": t.Process(300000, [M(7, 30, 40)]); break;
                case "pivot": t.Actor.SetParameters(new ManipulationPivot2D { X = 0, Y = 0, Radius = 1 }); break;
                case "mask": t.Actor.SupportedManipulations = Manipulations2D.None; break;
                case "unsubscribe": t.Detach(); break;
                case "subscribe": t.Attach(); break;
            }
        };
        t.Process(0, [M(1, 100, 0)]); t.Process(100000, [M(1, 0, 100)]);
        t.Process(400000, [M(1, -100, 0)]); t.Complete(500000); t.Read("after-callback");
        t.Process(600000, [M(8, 10, 20)]); t.Complete(700000); return t.Finish();
    }
    static object Subscription(int mode)
    {
        var t = new Trace(read: mode % 4); t.Detach();
        EventHandler<Manipulation2DStartedEventArgs> s = (sender, a) => t.Note("external/Started", new { sender = ReferenceEquals(sender, t.Actor), args = t.Geometry(a) });
        EventHandler<Manipulation2DDeltaEventArgs> d = (sender, a) => t.Note("external/Delta", new { sender = ReferenceEquals(sender, t.Actor), args = t.Geometry(a), velocity = Velocity(a.Velocities) });
        EventHandler<Manipulation2DCompletedEventArgs> c = (sender, a) => t.Note("external/Completed", new { sender = ReferenceEquals(sender, t.Actor), args = t.Geometry(a), velocity = Velocity(a.Velocities) });
        t.Actor.Started += null; t.Actor.Started -= null; t.Actor.Delta += null; t.Actor.Delta -= null; t.Actor.Completed += null; t.Actor.Completed -= null;
        for (var i = 0; i < mode % 3; i++) { t.Actor.Started += s; t.Actor.Delta += d; t.Actor.Completed += c; }
        if (mode >= 3) { t.Actor.Started -= s; t.Actor.Delta -= d; t.Actor.Completed -= c; }
        if (mode >= 6) t.Attach();
        t.Process(0, [M(1, 0, 0)]); t.Process(100000, [M(1, 10, 20)]); t.Complete(200000);
        t.Actor.Started -= s; t.Actor.Delta -= d; t.Actor.Completed -= c;
        t.Process(300000, [M(2, 20, 30)]); t.Process(400000, [M(2, 30, 40)]); t.Complete(500000); return t.Finish();
    }
    static object Enumeration(int mode, bool active)
    {
        var t = new Trace(); if (active) t.Process(0, [M(1, 0, 0), M(2, 20, 30)]);
        var contacts = new[] { M(1, 10, 20), M(2, 25, 35), M(3, -10, -20) };
        IEnumerable<Manipulator2D>? input = mode switch
        {
            0 => null, 1 => Array.Empty<Manipulator2D>(), 2 => contacts, 3 => contacts.ToList(),
            4 => new[] { contacts[0], contacts[0], M(1, 40, 50), contacts[1] },
            _ => new ObservedEnumerable(t, contacts, mode)
        };
        t.Process(100000, input, "enumeration", new { mode, contacts = contacts.Select(Contact).ToArray() });
        t.Process(200000, contacts); t.Read("after-enumeration-retry"); t.Process(300000, []); t.Complete(400000); return t.Finish();
    }

    // This is a real public IEnumerable of the real public struct, not a substitute processor.
    sealed class ObservedEnumerable(Trace trace, Manipulator2D[] contacts, int mode) : IEnumerable<Manipulator2D>
    {
        public IEnumerator<Manipulator2D> GetEnumerator()
        {
            trace.Note("iterator/GetEnumerator", mode);
            if (mode == 5) throw trace.Sentinel;
            return new Enumerator(trace, contacts, mode);
        }
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        sealed class Enumerator(Trace trace, Manipulator2D[] contacts, int mode) : IEnumerator<Manipulator2D>
        {
            int index = -1;
            public Manipulator2D Current
            {
                get
                {
                    trace.Note("iterator/Current", index);
                    if ((mode == 6 && index == 1) || (mode is 10 or 12 && index == 0)) throw trace.Sentinel;
                    return contacts[index];
                }
            }
            object IEnumerator.Current => Current;
            public bool MoveNext()
            {
                index++; trace.Note("iterator/MoveNext", index);
                if ((mode == 7 && index == 1) || (mode == 11 && index == 0)) throw trace.Sentinel;
                if (mode == 9 && index == 1)
                {
                    contacts[1] = M(2, -70, 80); trace.Actor.SupportedManipulations = Manipulations2D.TranslateX;
                    trace.Actor.Pivot = new() { X = 0, Y = 0, Radius = 1 };
                    trace.Note("iterator/mutation", new { contact = Contact(contacts[1]), settings = trace.Settings(trace.Actor) });
                }
                return index < contacts.Length;
            }
            public void Reset() => throw new NotSupportedException("Caller iterator reset is unsupported.");
            public void Dispose()
            {
                trace.Note("iterator/Dispose", index);
                if (mode is 8 or 12) throw trace.DisposeSentinel;
            }
        }
    }

    sealed class Trace
    {
        public ManipulationProcessor2D Actor { get; }
        public readonly Exception Sentinel = new InvalidOperationException("V459 public caller sentinel");
        public readonly Exception DisposeSentinel = new ApplicationException("V459 iterator Dispose sentinel");
        readonly List<object> journal = [];
        readonly List<object> retained = [];
        readonly List<object> identities = [];
        readonly int read;
        int serial;
        public int StartedCount, DeltaCount, CompletedCount;
        public Action<string>? Hook;
        public Trace(ManipulationProcessor2D? actor = null, int read = 0)
        { Actor = actor ?? new(Manipulations2D.All); this.read = read; Attach(); Note("initial", Settings(Actor)); }
        public void Attach() { Actor.Started += Started; Actor.Delta += Delta; Actor.Completed += Completed; Note("subscribe", null); }
        public void Detach() { Actor.Started -= Started; Actor.Delta -= Delta; Actor.Completed -= Completed; Note("unsubscribe", null); }
        void Started(object? sender, Manipulation2DStartedEventArgs args) { StartedCount++; Event("Started", sender, args); }
        void Delta(object? sender, Manipulation2DDeltaEventArgs args) { DeltaCount++; Event("Delta", sender, args); }
        void Completed(object? sender, Manipulation2DCompletedEventArgs args) { CompletedCount++; Event("Completed", sender, args); }
        void Event(string kind, object? sender, object args)
        {
            retained.Add(args);
            Note("event", new { kind, senderMatches = ReferenceEquals(sender, Actor), sender = Identity(sender), args = Geometry(args), settings = Settings(Actor) });
            if (read == 1) ReadOne("inside-event/all", args, 1);
            else if (read == 2) ReadOne("inside-event/linear-only", args, 2);
            else if (read == 3) ReadOne("inside-event/angular-expansion-only", args, 3);
            Hook?.Invoke(kind);
        }
        public int Identity(object? value)
        {
            if (value is null) return 0;
            for (var i = 0; i < identities.Count; i++) if (ReferenceEquals(identities[i], value)) return i + 1;
            identities.Add(value); return identities.Count;
        }
        public object Settings(ManipulationProcessor2D actor)
        {
            var p = actor.Pivot;
            return new { actor = Identity(actor), supported = (int)actor.SupportedManipulations, minimum = Float(actor.MinimumScaleRotateRadius),
                pivot = p is null ? null : new { identity = Identity(p), x = Float(p.X), y = Float(p.Y), radius = Float(p.Radius) }, pivotStable = ReferenceEquals(p, actor.Pivot) };
        }
        public void Note(string kind, object? value) => journal.Add(new { order = ++serial, kind, value });
        public void Call(string name, long? timestamp, object? input, Func<object?> action)
        {
            var call = ++serial;
            journal.Add(new { order = call, kind = "call/begin", name, timestamp = timestamp?.ToString(CultureInfo.InvariantCulture), input, settings = Settings(Actor) });
            object? result = null; Exception? error = null;
            try { result = action(); } catch (Exception exception) { error = exception; }
            journal.Add(new { order = ++serial, kind = "call/end", call, name, result, error = error is null ? null : Diagnostic(error),
                sentinelIdentity = error is null ? null : ReferenceEquals(error, Sentinel) ? "body" : ReferenceEquals(error, DisposeSentinel) ? "dispose" : "other", settings = Settings(Actor) });
        }
        public void Process(long timestamp, IEnumerable<Manipulator2D>? contacts, string name = "ProcessManipulators", object? input = null)
        {
            // Only known arrays are inspected by the caller; custom enumerables are never pre-enumerated.
            input ??= contacts is Manipulator2D[] array ? new { kind = "array", orderedContacts = array.Select(Contact).ToArray() } : contacts is null ? new { kind = "null" } : new { kind = contacts.GetType().Name };
            Call(name, timestamp, input, () => { Actor.ProcessManipulators(timestamp, contacts!); return null; });
        }
        public void Complete(long timestamp) => Call("CompleteManipulation", timestamp, null, () => { Actor.CompleteManipulation(timestamp); return null; });
        public object Geometry(object value) => value switch
        {
            Manipulation2DStartedEventArgs a => new { kind = "Started", identity = Identity(a), originX = Float(a.OriginX), originY = Float(a.OriginY), repeated = new[] { Float(a.OriginX), Float(a.OriginY) } },
            Manipulation2DDeltaEventArgs a => new { kind = "Delta", identity = Identity(a), originX = Float(a.OriginX), originY = Float(a.OriginY), delta = DeltaValue(a.Delta), cumulative = DeltaValue(a.Cumulative),
                deltaIdentity = Identity(a.Delta), cumulativeIdentity = Identity(a.Cumulative), velocityIdentity = Identity(a.Velocities), stable = ReferenceEquals(a.Delta, a.Delta) && ReferenceEquals(a.Cumulative, a.Cumulative) && ReferenceEquals(a.Velocities, a.Velocities), repeatedOrigins = new[] { Float(a.OriginX), Float(a.OriginY) } },
            Manipulation2DCompletedEventArgs a => new { kind = "Completed", identity = Identity(a), originX = Float(a.OriginX), originY = Float(a.OriginY), total = DeltaValue(a.Total), totalIdentity = Identity(a.Total), velocityIdentity = Identity(a.Velocities),
                stable = ReferenceEquals(a.Total, a.Total) && ReferenceEquals(a.Velocities, a.Velocities), repeatedOrigins = new[] { Float(a.OriginX), Float(a.OriginY) } },
            _ => throw new ArgumentException("Unexpected public event type.", nameof(value))
        };
        void ReadOne(string stage, object args, int mode)
        {
            var v = args is Manipulation2DDeltaEventArgs d ? d.Velocities : args is Manipulation2DCompletedEventArgs c ? c.Velocities : null;
            object? values = v is null ? null : mode == 2 ? new { linearX = Float(v.LinearVelocityX), linearY = Float(v.LinearVelocityY), againX = Float(v.LinearVelocityX), againY = Float(v.LinearVelocityY) }
                : mode == 3 ? new { angular = Float(v.AngularVelocity), expansionY = Float(v.ExpansionVelocityY), expansionX = Float(v.ExpansionVelocityX), againAngular = Float(v.AngularVelocity), againX = Float(v.ExpansionVelocityX) }
                : Velocity(v);
            Note("retained/read", new { stage, args = Geometry(args), values });
        }
        public void Read(string stage) { foreach (var args in retained.ToArray()) ReadOne(stage, args, 1); }
        public object Finish()
        {
            Read("finish/all");
            return new { journal, settings = Settings(Actor), counts = new { StartedCount, DeltaCount, CompletedCount },
                zero = Velocity(ManipulationVelocities2D.Zero), zeroStable = ReferenceEquals(ManipulationVelocities2D.Zero, ManipulationVelocities2D.Zero) };
        }
    }
    static object Contact(Manipulator2D m) => new { id = m.Id, x = Float(m.X), y = Float(m.Y) };
    static object DeltaValue(ManipulationDelta2D d) => new
    {
        translationX = Float(d.TranslationX), translationY = Float(d.TranslationY), scaleX = Float(d.ScaleX), scaleY = Float(d.ScaleY), rotation = Float(d.Rotation), expansionX = Float(d.ExpansionX), expansionY = Float(d.ExpansionY),
        repeated = new[] { Float(d.TranslationX), Float(d.TranslationY), Float(d.ScaleX), Float(d.ScaleY), Float(d.Rotation), Float(d.ExpansionX), Float(d.ExpansionY) }
    };
    static object Velocity(ManipulationVelocities2D v) => new
    {
        linearX = Float(v.LinearVelocityX), linearY = Float(v.LinearVelocityY), angular = Float(v.AngularVelocity), expansionX = Float(v.ExpansionVelocityX), expansionY = Float(v.ExpansionVelocityY),
        repeated = new[] { Float(v.ExpansionVelocityY), Float(v.ExpansionVelocityX), Float(v.AngularVelocity), Float(v.LinearVelocityY), Float(v.LinearVelocityX) }
    };
    static float F(uint bits) => BitConverter.Int32BitsToSingle(unchecked((int)bits));
    static string Hex(uint bits) => bits.ToString("x8", CultureInfo.InvariantCulture);
    static string FH(float value) => Hex(unchecked((uint)BitConverter.SingleToInt32Bits(value)));
    static object Float(float value) => new { type = typeof(float).FullName, value = value.ToString("R", CultureInfo.InvariantCulture), bits = FH(value) };
    static object? Actual(object? value) => value is float f ? Float(f) : value is null ? null : new { type = value.GetType().AssemblyQualifiedName, value = Convert.ToString(value, CultureInfo.InvariantCulture) };
    // Nine structured fields. Raw stack remains evidence; candidate equality must classify actor-specific stack paths separately.
    static object Diagnostic(Exception exception) => new
    {
        type = exception.GetType().AssemblyQualifiedName, message = exception.Message, hresult = exception.HResult,
        parameter = (exception as ArgumentException)?.ParamName, actualValue = exception is ArgumentOutOfRangeException range ? Actual(range.ActualValue) : null,
        stack = exception.StackTrace, inner = exception.InnerException is null ? null : Diagnostic(exception.InnerException),
        loaderExceptions = exception is ReflectionTypeLoadException load ? load.LoaderExceptions.Select(e => e is null ? null : Diagnostic(e)).ToArray() : null,
        aggregateExceptions = exception is AggregateException aggregate ? aggregate.InnerExceptions.Select(Diagnostic).ToArray() : null
    };
    static object Attempt(Func<object?> action) { try { return new { result = action(), error = (object?)null }; } catch (Exception e) { return new { result = (object?)null, error = Diagnostic(e) }; } }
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
    sealed class Rows(int expectedScenarioCount = 2, bool factorSnapshots = false)
    {
        const int MaxInnerJsonBytes = 15000000;
        public readonly List<object> Values = [];
        readonly HashSet<string> ids = new(StringComparer.Ordinal);
        readonly SnapshotStore snapshots = new();
        public void Add(string id, Func<object?> action)
        {
            if (Values.Count >= expectedScenarioCount || Values.Count >= 10000)
                throw new InvalidOperationException("V475 source scenario count exceeded before observation: " + id);
            if (!ids.Add(id)) throw new InvalidOperationException("Duplicate observation ID: " + id);
            // Serialization here freezes this row before a later scenario can run. This is
            // also an explicit guarantee against future mutable collection capture changes.
            var observation = JsonSerializer.SerializeToElement(Attempt(action));
            object? result = factorSnapshots ? snapshots.Capture(observation.GetProperty("result")) : observation.GetProperty("result").Clone();
            Values.Add(new { id, result, error = observation.GetProperty("error").Clone() });
        }
        public string Json()
        {
            if (Values.Count != expectedScenarioCount)
                throw new InvalidOperationException("V475 source scenario count mismatch: " + Values.Count.ToString(CultureInfo.InvariantCulture));
            var output = Values.ToArray();
            if (factorSnapshots)
            {
                const string tableId = "corpus/immutable-snapshots";
                if (!ids.Add(tableId)) throw new InvalidOperationException("Duplicate snapshot table ID.");
                output = output.Concat(new object[] { new { id = tableId, result = new {
                    encoding = "rpf-public-observation-object-dag-v1", scenarioCount = expectedScenarioCount,
                    indexBase = 1, referenceProperty = "$snapshot", snapshotCount = snapshots.Count,
                    entries = snapshots.Entries() }, error = (object?)null } }).ToArray();
            }
            if (output.Length > 10000) throw new InvalidOperationException("V475 source outer row bound exceeded.");
            // Refuse the entire result before CallerHost wraps .result as a JSON string.
            // Never truncate, sample away, suppress or silently replace an actual value.
            var json = JsonSerializer.Serialize(output);
            var bytes = Encoding.UTF8.GetByteCount(json);
            if (bytes > MaxInnerJsonBytes)
                throw new InvalidOperationException("V475 inner JSON UTF-8 byte budget exceeded: " + bytes.ToString(CultureInfo.InvariantCulture) + " > " + MaxInnerJsonBytes.ToString(CultureInfo.InvariantCulture));
            return json;
        }
    }
}

// SPDX-License-Identifier: MIT
using System.Reflection;
using System.Text.Json;
using System.Windows;
using System.Windows.Xps.Packaging;

// Compiled against genuine REF once; this source must never be compiled against candidates.
public static class EventCarrierExercise
{
    private static void Require(bool value, string message)
    { if (!value) throw new InvalidOperationException(message); }
    private static long Bits(double value) => BitConverter.DoubleToInt64Bits(value);
    private static void Equal(Size expected, Size actual)
    { Require(Bits(expected.Width) == Bits(actual.Width) && Bits(expected.Height) == Bits(actual.Height), "Size component bits changed."); }

    // Exactly nine selected genuine MemberRefs: two payload constructors, three getters,
    // two delegate constructors and two Invoke members. Runtime calls use these typed helpers.
    public static AutoResizedEventArgs Auto(Size value) => new AutoResizedEventArgs(size: value);
    public static Size ReadAuto(AutoResizedEventArgs value) => value.Size;
    public static PackagingProgressEventArgs Packaging(PackagingAction action, int count) => new PackagingProgressEventArgs(action: action, numberCompleted: count);
    public static PackagingAction ReadAction(PackagingProgressEventArgs value) => value.Action;
    public static int ReadCount(PackagingProgressEventArgs value) => value.NumberCompleted;
    private static AutoResizedEventHandler AutoHandler(Receiver receiver) => new AutoResizedEventHandler(receiver.Auto);
    private static PackagingProgressEventHandler PackagingHandler(Receiver receiver) => new PackagingProgressEventHandler(receiver.Packaging);
    private static void InvokeAuto(AutoResizedEventHandler callback, object sender, AutoResizedEventArgs args) => callback.Invoke(sender, args);
    private static void InvokePackaging(PackagingProgressEventHandler callback, object sender, PackagingProgressEventArgs args) => callback.Invoke(sender, args);

    private sealed class Receiver
    {
        public object? Sender;
        public EventArgs? Args;
        public int Calls;
        public void Auto(object sender, AutoResizedEventArgs e) { Sender = sender; Args = e; Calls++; }
        public void Packaging(object sender, PackagingProgressEventArgs e) { Sender = sender; Args = e; Calls++; }
    }

    public static string Run()
    {
        Size[] sizes = [default, new Size(12.5, 0.125), Size.Empty,
            new Size(double.NaN, double.PositiveInfinity), new Size(double.PositiveInfinity, double.NaN),
            new Size(-0.0, double.Epsilon), new Size(double.Epsilon, -0.0)];
        var sizeObservations = new List<object>();
        var receiver = new Receiver(); var auto = AutoHandler(receiver); var packaging = PackagingHandler(receiver);
        object[] senders = [new object(), null!];
        foreach (var size in sizes)
        {
            var payload = Auto(size); var actual = ReadAuto(payload); Equal(size, actual);
            foreach (var sender in senders)
            {
                var before = receiver.Calls; InvokeAuto(auto, sender, payload);
                Require(receiver.Calls == before + 1 && ReferenceEquals(receiver.Sender, sender) && ReferenceEquals(receiver.Args, payload), "Auto callback identity/count changed.");
            }
            sizeObservations.Add(new { widthBits = Bits(actual.Width), heightBits = Bits(actual.Height), callbacks = 2 });
        }
        var original = new Size(13, 17); var snapshot = Auto(original); original.Width = 99;
        var copy = ReadAuto(snapshot); copy.Height = 101; Equal(new Size(13, 17), ReadAuto(snapshot));
        int[] actionValues = [int.MinValue, -1, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, int.MaxValue];
        int[] counts = [int.MinValue, -1, 0, 1, int.MaxValue];
        var packagingObservations = new List<object>();
        foreach (var action in actionValues)
        foreach (var count in counts)
        {
            var payload = Packaging((PackagingAction)action, count);
            Require((int)ReadAction(payload) == action && ReadCount(payload) == count, "Unrestricted action/count changed.");
            foreach (var sender in senders)
            {
                var before = receiver.Calls; InvokePackaging(packaging, sender, payload);
                Require(receiver.Calls == before + 1 && ReferenceEquals(receiver.Sender, sender) && ReferenceEquals(receiver.Args, payload), "Packaging callback identity/count changed.");
            }
            packagingObservations.Add(new { action = (int)ReadAction(payload), count = ReadCount(payload), callbacks = 2 });
        }
        var first = Packaging(PackagingAction.ResourceAdded, 4); var second = Packaging(PackagingAction.FontAdded, 5);
        Require(ReadAction(first) == PackagingAction.ResourceAdded && ReadCount(first) == 4 && ReadAction(second) == PackagingAction.FontAdded && ReadCount(second) == 5, "Payload instances share state.");
        Type[] types = [typeof(Size), typeof(AutoResizedEventArgs), typeof(AutoResizedEventHandler), typeof(PackagingAction), typeof(PackagingProgressEventArgs), typeof(PackagingProgressEventHandler)];
        return JsonSerializer.Serialize(new
        {
            passed = true, sizeCases = sizes.Length, packagingCases = packagingObservations.Count, callbackCalls = receiver.Calls,
            copySnapshotPassed = true, independentPayloadsPassed = true,
            observations = types.Select(t => new { name = t.FullName, owner = t.Assembly.FullName, path = t.Assembly.Location, mvid = t.Assembly.ManifestModule.ModuleVersionId }).ToArray(),
            owners = types.Select(t => t.Assembly).Distinct().Select(a => new { identity = a.FullName, path = a.Location, mvid = a.ManifestModule.ModuleVersionId }).ToArray(),
            sizes = sizeObservations, packaging = packagingObservations,
            boundary = "Direct managed payload/delegate calls only. No event producer, window, package, Windows execution, rendering, printing or backend behavior is claimed."
        });
    }
}

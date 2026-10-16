using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Markup;
namespace InitializationCost;
public static class Journal
{
    public static int Roots;
    public static int ParentBegins;
    public static int ParentEnds;
    public static int LeafBegins;
    public static int LeafEnds;
    public static int VisualBegins;
    public static int VisualEnds;
    public static void Reset() { Roots = ParentBegins = ParentEnds = LeafBegins = LeafEnds = VisualBegins = VisualEnds = 0; }
}
public partial class SuccessDictionary : ResourceDictionary
{
    public SuccessDictionary() { Journal.Roots++; InitializeComponent(); }
}
public sealed class Parent : ISupportInitialize, IAddChild
{
    public object? Child { get; private set; }
    public void AddChild(object value) => Child = value;
    public void AddText(string text) => throw new InvalidOperationException(text);
    public void BeginInit() => Journal.ParentBegins++;
    public void EndInit() => Journal.ParentEnds++;
}
public sealed class Leaf : ISupportInitialize
{
    public void BeginInit() => Journal.LeafBegins++;
    public void EndInit() => Journal.LeafEnds++;
}
public sealed class Visual : System.Windows.Controls.TextBlock
{
    public override void BeginInit() { Journal.VisualBegins++; base.BeginInit(); }
    public override void EndInit() { Journal.VisualEnds++; base.EndInit(); }
}
public static class Adapter
{
    private const int Warmup = 128;
    private const int Samples = 512;
    private static object?[] _escaped = Array.Empty<object>();
    public static int Measure()
    {
        var mode = Environment.GetEnvironmentVariable("RPF_INITIALIZATION_COST_MODE") ?? throw new InvalidOperationException("Mode missing.");
        var output = Environment.GetEnvironmentVariable("RPF_INITIALIZATION_OBSERVATION") ?? throw new InvalidOperationException("Output missing.");
        var template = (DataTemplate)new SuccessDictionary()["row"];
        _escaped = new object?[Samples];
        for (var index = 0; index < Warmup; index++) _escaped[index] = Construct(mode, template);
        Journal.Reset();
        var before = GC.GetAllocatedBytesForCurrentThread();
        var started = Stopwatch.GetTimestamp();
        for (var index = 0; index < Samples; index++) _escaped[index] = Construct(mode, template);
        var ended = Stopwatch.GetTimestamp();
        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        var retained = 0;
        foreach (var value in _escaped) if (value is not null) retained++;
        var callbacksValid = mode switch
        {
            "tree" => Journal.Roots == Samples && Journal.ParentBegins == Samples && Journal.ParentEnds == Samples &&
                Journal.LeafBegins == Samples && Journal.LeafEnds == Samples && Journal.VisualBegins == 0 && Journal.VisualEnds == 0,
            "factory" => Journal.Roots == 0 && Journal.ParentBegins == 0 && Journal.ParentEnds == 0 &&
                Journal.LeafBegins == 0 && Journal.LeafEnds == 0 && Journal.VisualBegins == Samples && Journal.VisualEnds == Samples,
            "positive" => Journal.Roots == 0 && Journal.ParentBegins == 0 && Journal.ParentEnds == 0 &&
                Journal.LeafBegins == 0 && Journal.LeafEnds == 0 && Journal.VisualBegins == 0 && Journal.VisualEnds == 0,
            _ => false,
        };
        using var file = new FileStream(output, FileMode.CreateNew, FileAccess.Write);
        JsonSerializer.Serialize(file, new { mode, warmup = Warmup, samples = Samples, bytes, bytesPerObject = (double)bytes / Samples,
            ticks = ended - started, frequency = Stopwatch.Frequency, retained, callbacksValid,
            roots = Journal.Roots, parentBegins = Journal.ParentBegins, parentEnds = Journal.ParentEnds,
            leafBegins = Journal.LeafBegins, leafEnds = Journal.LeafEnds, visualBegins = Journal.VisualBegins, visualEnds = Journal.VisualEnds,
            thread = Environment.CurrentManagedThreadId }, new JsonSerializerOptions { WriteIndented = true });
        return callbacksValid && retained == Samples && (mode != "positive" || bytes >= Samples * 4096L) ? 31 : -1;
    }
    private static object Construct(string mode, DataTemplate template) => mode switch
    {
        "tree" => new SuccessDictionary(),
        "factory" => template.LoadContent(),
        "positive" => new byte[4096],
        _ => throw new ArgumentOutOfRangeException(nameof(mode)),
    };
}

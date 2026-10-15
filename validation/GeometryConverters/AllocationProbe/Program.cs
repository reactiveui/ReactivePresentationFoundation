using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Windows;

internal static class Program
{
    private const int Iterations = 8192;
    private static object? sink;

    private static int Main(string[] args)
    {
        if (args.Length != 1 || File.Exists(args[0]))
        {
            throw new ArgumentException("Supply a new JSON output path.");
        }

        var thickness = new ThicknessConverter();
        var radius = new CornerRadiusConverter();
        object boxedThickness = new Thickness(1, 2, 3, 4);
        object boxedRadius = new CornerRadius(1, 2, 3, 4);
        var results = new[]
        {
            Measure("thickness-boxing-control", static () => new Thickness(1, 2, 3, 4)),
            Measure("corner-radius-boxing-control", static () => new CornerRadius(1, 2, 3, 4)),
            Measure("thickness-two-token", () => Parse(thickness, "1,2")),
            Measure("thickness-four-token", () => Parse(thickness, "1,2,3,4")),
            Measure("thickness-four-token-units", () => Parse(thickness, "1in,2.54cm,72pt,96px")),
            Measure("corner-radius-one-token", () => Parse(radius, "1")),
            Measure("corner-radius-four-token", () => Parse(radius, "1,2,3,4")),
            Measure("thickness-preboxed-format", () => Format(thickness, boxedThickness)),
            Measure("corner-radius-preboxed-format", () => Format(radius, boxedRadius)),
        };
        File.WriteAllText(args[0], JsonSerializer.Serialize(new
        {
            iterations = Iterations,
            scope = "Observed RPF allocations/timing only; parsing must box its 32-byte value result. Formatting uses values boxed before measurement.",
            results,
        }, new JsonSerializerOptions { WriteIndented = true }));
        return results.All(static result => result.allocatedBytes > 0) ? 0 : 1;
    }

    private static object Parse(TypeConverter converter, string input) =>
        converter.ConvertFrom(null, CultureInfo.InvariantCulture, input) ?? throw new InvalidOperationException();

    private static object Format(TypeConverter converter, object input) =>
        converter.ConvertTo(null, CultureInfo.InvariantCulture, input, typeof(string)) ?? throw new InvalidOperationException();

    private static Measurement Measure(string label, Func<object> operation)
    {
        for (var i = 0; i < Iterations; i++)
        {
            sink = operation();
        }

        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var timestamp = Stopwatch.GetTimestamp();
        for (var i = 0; i < Iterations; i++)
        {
            sink = operation();
        }

        var elapsedTicks = Stopwatch.GetTimestamp() - timestamp;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
        var result = sink ?? throw new InvalidOperationException();
        var observation = result switch
        {
            Thickness value => $"{value.Left},{value.Top},{value.Right},{value.Bottom}",
            CornerRadius value => $"{value.TopLeft},{value.TopRight},{value.BottomRight},{value.BottomLeft}",
            string text => text,
            _ => throw new InvalidOperationException(),
        };
        return new(label, allocated, elapsedTicks, Stopwatch.Frequency, result.GetType().FullName!, observation);
    }

    private sealed record Measurement(string label, long allocatedBytes, long elapsedTicks, long timestampFrequency, string resultType, string result);
}

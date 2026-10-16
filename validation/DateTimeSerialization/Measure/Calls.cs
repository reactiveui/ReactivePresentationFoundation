// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics;
using System.Windows.Markup;

/// <summary>Measures actual public date serialization calls with explicit non-null discovery.</summary>
public static class RefreshAuthorityCalls
{
    private static object? _sink;

    /// <summary>Runs first-operation and warmed allocation/CPU observations on one physical thread.</summary>
    /// <param name="name">The requested operation.</param>
    /// <returns>The measured observations.</returns>
    public static object Measure(string name)
    {
        const string text = "2026-10-16T12:34:56.1234567Z";
        var serializer = new DateTimeValueSerializer();
        object value = new DateTime(2026, 10, 16, 12, 34, 56, DateTimeKind.Utc).AddTicks(1234567);
        var descriptor = TypeDescriptor.GetProperties(typeof(DateHost))[nameof(DateHost.Value)] ?? throw new InvalidOperationException();
        Action operation = name switch
        {
            "construct" => () => _sink = new DateTimeValueSerializer(),
            "lookup" => () => _sink = ValueSerializer.GetSerializerFor(typeof(DateTime)) ?? throw new InvalidOperationException("Missing date serializer."),
            "property-lookup" => () => _sink = ValueSerializer.GetSerializerFor(descriptor) ?? throw new InvalidOperationException("Missing property date serializer."),
            "can-from-valid" => () => { if (!serializer.CanConvertFromString(text, null)) throw new InvalidOperationException(); },
            "can-from-invalid" => () => { if (!serializer.CanConvertFromString("invalid", null)) throw new InvalidOperationException(); },
            "can-to" => () => { if (!serializer.CanConvertToString(value, null)) throw new InvalidOperationException(); },
            "parse" => () => _sink = serializer.ConvertFromString(text, null),
            "format" => () => _sink = serializer.ConvertToString(value, null),
            "roundtrip" => () => _sink = serializer.ConvertFromString(serializer.ConvertToString(value, null), null),
            "positive-allocation" => () => _sink = new byte[4096],
            _ => throw new ArgumentException(name),
        };
        _ = Stopwatch.GetTimestamp();
        var before = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        operation();
        var coldTicks = Stopwatch.GetTimestamp() - start;
        var coldBytes = GC.GetAllocatedBytesForCurrentThread() - before;
        for (var index = 0; index < 1024; index++) operation();
        var thread = Environment.CurrentManagedThreadId;
        before = GC.GetAllocatedBytesForCurrentThread();
        start = Stopwatch.GetTimestamp();
        for (var index = 0; index < 4096; index++) operation();
        var ticks = Stopwatch.GetTimestamp() - start;
        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        return new { name, coldBytes, coldTicks, iterations = 4096, bytesPerOperation = bytes / 4096d, elapsedTicks = ticks,
            frequency = Stopwatch.Frequency, sameThread = thread == Environment.CurrentManagedThreadId, sinkAlive = _sink is not null,
            sinkType = _sink?.GetType().FullName, sinkDateTicks = _sink is DateTime parsed ? (long?)parsed.Ticks : null, sinkText = _sink as string };
    }

    /// <summary>Provides a real DateTime property for factory discovery.</summary>
    public sealed class DateHost
    {
        /// <summary>Gets or sets the date.</summary>
        public DateTime Value { get; set; }
    }
}

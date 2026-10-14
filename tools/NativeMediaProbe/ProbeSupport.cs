// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;

namespace NativeMediaProbe;

/// <summary>Supplies independent CLI observations and bounded deadlines.</summary>
internal static class ProbeSupport
{
    /// <summary>The native clock's ticks per second.</summary>
    internal const double TicksPerSecond = 10_000_000;

    /// <summary>The native command/event polling interval.</summary>
    internal const int PollMilliseconds = 2;

    /// <summary>Rejects an actual unmet observation without relying on release-disabled assertions.</summary>
    /// <param name="condition">The actual condition.</param>
    /// <param name="message">The failure explanation.</param>
    internal static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Gets elapsed monotonic seconds.</summary>
    internal static double Now => (double)Stopwatch.GetTimestamp() / Stopwatch.Frequency;

    /// <summary>Gets process CPU seconds, including the managed CLI and sampler.</summary>
    internal static double Cpu
    {
        get
        {
            using var process = Process.GetCurrentProcess();
            return process.TotalProcessorTime.TotalSeconds;
        }
    }

    /// <summary>Reads Linux VmRSS without inventing non-Linux observations.</summary>
    /// <returns>Sampled resident bytes, or null when unavailable.</returns>
    internal static long? Rss()
    {
        const string path = "/proc/self/status";
        if (!File.Exists(path))
        {
            return null;
        }

        foreach (var line in File.ReadLines(path))
        {
            if (line.StartsWith("VmRSS:", StringComparison.Ordinal))
            {
                var parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                return checked(long.Parse(parts[1], CultureInfo.InvariantCulture) * 1024);
            }
        }

        return null;
    }

    /// <summary>Reads the actual whole-process Linux thread count.</summary>
    /// <returns>The sampled OS-thread count or null when unavailable.</returns>
    internal static int? Threads() => Directory.Exists("/proc/self/task") ? Directory.GetDirectories("/proc/self/task").Length : null;

    /// <summary>Computes the historical probes' order statistics without LINQ.</summary>
    /// <param name="values">The actual observed values.</param>
    /// <param name="averageMedian">Whether an even-sized median averages its middle pair, as native_perf did.</param>
    /// <returns>The original four output fields, or null for no samples.</returns>
    internal static object? Distribution(List<double> values, bool averageMedian = false)
    {
        const double Quantile = 0.95;
        if (values.Count == 0)
        {
            return null;
        }

        var ordered = values.ToArray();
        Array.Sort(ordered);
        var middle = ordered.Length / 2;
        var median = averageMedian && ordered.Length % 2 == 0 ? (ordered[middle - 1] + ordered[middle]) / 2 : ordered[middle];
        return new { min = ordered[0], median, p95 = ordered[Math.Min(ordered.Length - 1, (int)(ordered.Length * Quantile))], max = ordered[^1] };
    }

    /// <summary>Writes a genuine observation record to standard output.</summary>
    /// <param name="value">The actual result.</param>
    [SuppressMessage("Style", "SST1449", Justification = "This standalone native probe writes its actual observation protocol to standard output.")]
    internal static void Write(object value) => Console.WriteLine(JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true }));

    /// <summary>Computes the same IEEE/zlib CRC32 used by the persistent-lag historical probe.</summary>
    /// <param name="bytes">The independently leased pixel bytes.</param>
    /// <returns>The CRC32 checksum.</returns>
    internal static uint Crc32(ReadOnlySpan<byte> bytes)
    {
        const uint Polynomial = 0xedb88320;
        const int BitsPerByte = 8;
        var crc = uint.MaxValue;
        foreach (var value in bytes)
        {
            crc ^= value;
            for (var bit = 0; bit < BitsPerByte; bit++)
            {
                crc = (crc >> 1) ^ ((crc & 1) != 0 ? Polynomial : 0);
            }
        }

        return ~crc;
    }
}

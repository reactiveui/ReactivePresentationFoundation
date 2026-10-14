// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Globalization;
using System.Reflection;

namespace NativeMediaProbe;

/// <summary>Launches independently repeated fixture configurations in fresh managed processes without Python.</summary>
internal static class TraversalMatrix
{
    /// <summary>Preserves the 18-configuration traversal matrix and adds explicit fresh-process repeats.</summary>
    /// <param name="options">The actual library, fixture directory and output/deadline settings.</param>
    internal static void Run(Options options)
    {
        var output = Path.GetFullPath(options.Required("output-directory"));
        _ = Directory.CreateDirectory(output);
        var repeats = options.Int("repeats", 1);
        ProbeSupport.Require(repeats > 0, "Repeats must be positive.");
        var sampling = options.Int("sample-milliseconds", 5);
        var timeout = options.Double("timeout", 30);
        ProbeSupport.Require(sampling is >= 1 and <= 100 && timeout > 0, "Invalid matrix sample/deadline options.");
        var cases = new List<(string Fixture, int Threads)>();
        foreach (var extension in new[] { "mkv", "mp4" })
        {
            foreach (var geometry in new[] { "1280x720", "1920x1080", "3840x2160" })
            {
                foreach (var threads in new[] { 1, 2, 4 })
                {
                    cases.Add((Path.Combine(options.Fixture, $"{geometry}.{extension}"), threads));
                }
            }
        }

        var receipts = new List<object>();
        for (var repeat = 1; repeat <= repeats; repeat++)
        {
            // Rotate and reverse alternate orders; do not rank single repetitions.
            for (var step = 0; step < cases.Count; step++)
            {
                var position = (step + repeat - 1) % cases.Count;
                var item = cases[repeat % 2 == 0 ? cases.Count - 1 - position : position];
                var stem = $"{Path.GetFileName(item.Fixture)}-threads{item.Threads}-repeat{repeat}";
                var result = Path.Combine(output, $"{stem}.json");
                var identity = Path.Combine(output, $"{stem}-inputs.json");
                var start = StartInfo();
                foreach (var value in new[]
                {
                    "traversal", options.Library, item.Fixture, "--decode-threads", item.Threads.ToString(CultureInfo.InvariantCulture),
                    "--sample-milliseconds", sampling.ToString(CultureInfo.InvariantCulture), "--timeout", timeout.ToString(CultureInfo.InvariantCulture),
                    "--identity-output", identity,
                })
                {
                    start.ArgumentList.Add(value);
                }

                _ = start.Environment.Remove("RPF_MEDIA_PROFILE");
                _ = start.Environment.Remove("RPF_MEDIA_TEST_VIDEO_DELAY_MS");
                using var child = Process.Start(start) ?? throw new InvalidOperationException("Could not launch a fresh traversal process.");
                var stdout = child.StandardOutput.ReadToEndAsync();
                var stderr = child.StandardError.ReadToEndAsync();
                if (!child.WaitForExit(checked((int)Math.Ceiling((timeout + 70) * 1000))))
                {
                    child.Kill(entireProcessTree: true);
                    child.WaitForExit();
                    throw new TimeoutException("Fresh traversal exceeded open/measurement/retirement/process deadline.");
                }

                File.WriteAllText(result, stdout.GetAwaiter().GetResult());
                File.WriteAllText(Path.Combine(output, $"{stem}-stderr.log"), stderr.GetAwaiter().GetResult());
                receipts.Add(new { fixture = item.Fixture, decode_threads = item.Threads, repeat, exitCode = child.ExitCode, result, identity });
                ProbeSupport.Require(child.ExitCode == 0, $"Fresh traversal failed; preserve {result} and stderr.");
            }
        }

        ProbeSupport.Write(new { processes = receipts, limits = "Fresh managed CLI processes and varied repeated order; finish all builds/generation before isolated measurement. No historical Python/C# speed comparison inferred." });
    }

    /// <summary>Launches the already-built actual assembly/apphost, never dotnet-run compilation inside a measured child.</summary>
    /// <returns>The real child-process launch configuration.</returns>
    private static ProcessStartInfo StartInfo()
    {
        var executable = Environment.ProcessPath ?? throw new InvalidOperationException("Current executable path is unavailable.");
        var start = new ProcessStartInfo(executable) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        if (string.Equals(Path.GetFileNameWithoutExtension(executable), "dotnet", StringComparison.OrdinalIgnoreCase))
        {
            start.ArgumentList.Add(Assembly.GetExecutingAssembly().Location);
        }

        return start;
    }
}

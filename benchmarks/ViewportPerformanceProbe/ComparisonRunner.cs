// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ViewportPerformanceProbe;

/// <summary>Runs independent baseline/candidate child processes and summarizes only checked actual observations.</summary>
internal static partial class ComparisonRunner
{
    /// <summary>The stable backend JSON field.</summary>
    private const string BackendField = "backend";

    /// <summary>The stable native device-kind JSON field.</summary>
    private const string DeviceKindField = "device_kind";

    /// <summary>The stable software classification JSON field.</summary>
    private const string SoftwareField = "software_device";

    /// <summary>The stable runtime JSON field.</summary>
    private const string RuntimeField = "runtime";

    /// <summary>The two middle values used for an even-count median.</summary>
    private const int MedianDivisor = 2;

    /// <summary>The seven unchanged original workload names in their published order.</summary>
    private static readonly string[] Workloads = ["Idle", "IdlePoll", "NoopSnapshot", "Camera", "Transform", "GeometryBuffers", "Lease"];

    /// <summary>The two requested binary labels.</summary>
    private static readonly string[] Labels = ["baseline", "candidate"];

    /// <summary>The only environment selectors included in a publication receipt.</summary>
    private static readonly string[] EnvironmentSelectors = ["VK_ICD_FILENAMES", "VK_DRIVER_FILES", "WGPU_BACKEND", "DOTNET_GCServer"];

    /// <summary>The human-readable file-output options, used only in the parent process.</summary>
    private static readonly JsonSerializerOptions ComparisonJsonOptions = new() { WriteIndented = true };

    /// <summary>Executes the explicit bounded comparison without changing any child workload interval.</summary>
    /// <param name="args">The comparison flags after --compare.</param>
    /// <returns>The successful output path and actual fresh-process count.</returns>
    internal static async Task<JsonObject> Run(string[] args)
    {
        var options = ParseOptions(args);
        var baseline = CaptureBundle(options.BaselineProbe);
        var candidate = CaptureBundle(options.CandidateProbe);
        var dotnetHash = StableHash(options.Dotnet);
        var records = await CollectRecords(options, baseline, candidate, dotnetHash).ConfigureAwait(false);
        VerifyBundle(baseline);
        VerifyBundle(candidate);
        Require(records.Count == options.Repetitions * Workloads.Length * Labels.Length, "The actual fresh-process observation set is incomplete.");
        VerifyCompatibility(records);
        var result = CreateReport(options, baseline, candidate, dotnetHash, records);
        await PublishComparison(options.Output, result).ConfigureAwait(false);
        return new JsonObject { ["output"] = options.Output, ["fresh_processes"] = records.Count };
    }

    /// <summary>Collects the complete ordered actual child observations.</summary>
    /// <param name="options">The bounded requested settings.</param>
    /// <param name="baseline">The frozen baseline bundle.</param>
    /// <param name="candidate">The frozen candidate bundle.</param>
    /// <param name="dotnetHash">The expected host fingerprint.</param>
    /// <returns>Only verified actual child records.</returns>
    private static async Task<List<JsonObject>> CollectRecords(
        ComparisonOptions options,
        ComparisonBundle baseline,
        ComparisonBundle candidate,
        string dotnetHash)
    {
        var records = new List<JsonObject>();
        for (var repetition = 0; repetition < options.Repetitions; repetition++)
        {
            foreach (var workload in Workloads)
            {
                await CollectWorkload(options, baseline, candidate, dotnetHash, records, repetition, workload).ConfigureAwait(false);
            }
        }

        return records;
    }

    /// <summary>Runs both requested versions for one workload and independent repetition.</summary>
    /// <param name="options">The requested bounds.</param>
    /// <param name="baseline">The frozen baseline bundle.</param>
    /// <param name="candidate">The frozen candidate bundle.</param>
    /// <param name="dotnetHash">The frozen host fingerprint.</param>
    /// <param name="records">The verified observations accumulated so far.</param>
    /// <param name="repetition">The independent repetition index.</param>
    /// <param name="workload">The exact requested workload.</param>
    /// <returns>Completion after both actual children pass.</returns>
    private static async Task CollectWorkload(
        ComparisonOptions options,
        ComparisonBundle baseline,
        ComparisonBundle candidate,
        string dotnetHash,
        List<JsonObject> records,
        int repetition,
        string workload)
    {
        for (var ordinal = 0; ordinal < Labels.Length; ordinal++)
        {
            var side = repetition % Labels.Length == 0 ? ordinal : Labels.Length - 1 - ordinal;
            var label = Labels[side];
            var bundle = side == 0 ? baseline : candidate;
            VerifyBundle(bundle);
            Require(EqualFingerprint(StableHash(options.Dotnet), dotnetHash), "The requested executable provenance changed.");
            var execution = await ExecuteChild(options, bundle, workload, label, repetition, TimeProvider.System).ConfigureAwait(false);
            VerifyBundle(bundle);
            Require(EqualFingerprint(StableHash(options.Dotnet), dotnetHash), "The actual executable provenance changed during a child run.");
            records.Add(ValidateRecord(execution, options, bundle, workload, label, repetition));
            VerifyCompatibility(records);
        }
    }

    /// <summary>Projects raw observations into the original publication shape.</summary>
    /// <param name="options">The requested settings.</param>
    /// <param name="baseline">The frozen baseline bundle.</param>
    /// <param name="candidate">The frozen candidate bundle.</param>
    /// <param name="dotnetHash">The expected host fingerprint.</param>
    /// <param name="records">The complete verified actual observations.</param>
    /// <returns>The complete report with untouched raw measurement values.</returns>
    private static JsonObject CreateReport(
        ComparisonOptions options,
        ComparisonBundle baseline,
        ComparisonBundle candidate,
        string dotnetHash,
        List<JsonObject> records)
    {
        var raw = new JsonArray();
        foreach (var record in records)
        {
            raw.Add(record);
        }

        var environment = new JsonObject();
        foreach (var name in EnvironmentSelectors)
        {
            environment[name] = Environment.GetEnvironmentVariable(name);
        }

        return new JsonObject
        {
            ["comparison_schema"] = "rpf-viewport-provider-comparison-v1",
            ["definition"] = "One public-scene real-provider workload per fresh process; warm native context; offscreen readbacks only.",
            ["host"] = new JsonObject
            {
                ["platform"] = RuntimeInformation.OSDescription,
                [RuntimeField] = RuntimeInformation.FrameworkDescription,
                ["process_architecture"] = RuntimeInformation.ProcessArchitecture.ToString(),
                ["available_processor_count"] = Environment.ProcessorCount,
                ["dotnet_executable"] = options.Dotnet,
                ["dotnet_executable_sha256"] = dotnetHash,
            },
            [nameof(environment)] = environment,
            ["parameters"] = new JsonObject
            {
                ["baseline_probe"] = options.BaselineProbe,
                ["candidate_probe"] = options.CandidateProbe,
                ["dotnet"] = options.Dotnet,
                ["output"] = options.Output,
                ["repetitions"] = options.Repetitions,
                ["frame_iterations"] = options.FrameIterations,
                ["fast_iterations"] = options.FastIterations,
                ["idle_milliseconds"] = options.IdleMilliseconds,
                ["process_timeout"] = options.ProcessTimeout,
            },
            ["binary_provenance_sha256"] = new JsonObject
            {
                [nameof(baseline)] = JsonSerializer.SerializeToNode(baseline.Hashes),
                [nameof(candidate)] = JsonSerializer.SerializeToNode(candidate.Hashes),
            },
            [nameof(raw)] = raw,
            ["summary"] = Summarize(records, options.Repetitions),
            ["limits"] = "Actual observations include instrumentation and waits. Use an otherwise idle fixed host and independent repeats; "
                + "no invented results, WPF baseline, displayed-image FPS, GPU time or statistical-significance claim. "
                + "Matching backend/device kind does not establish identical hardware/driver settings.",
        };
    }

    /// <summary>Requires a common reported runtime/backend/device classification for the compared process set.</summary>
    /// <param name="records">Only verified completed actual child records.</param>
    private static void VerifyCompatibility(List<JsonObject> records)
    {
        var first = records[0];
        foreach (var record in records)
        {
            Require(
                Unsigned(record, BackendField) == Unsigned(first, BackendField)
                && Unsigned(record, DeviceKindField) == Unsigned(first, DeviceKindField)
                && record[SoftwareField]!.GetValue<bool>() == first[SoftwareField]!.GetValue<bool>()
                && Text(record, RuntimeField) == Text(first, RuntimeField),
                "Compared observations report different runtimes/backends/device kinds; no compatible summary can be published.");
        }
    }

    /// <summary>Builds per-side medians without modifying the raw observation values.</summary>
    /// <param name="records">The checked actual child records.</param>
    /// <param name="repetitions">The required observations per workload/label.</param>
    /// <returns>The seven ordered comparison rows.</returns>
    private static JsonArray Summarize(List<JsonObject> records, int repetitions)
    {
        var rows = new JsonArray();
        foreach (var workload in Workloads)
        {
            var row = new JsonObject { ["workload"] = workload };
            foreach (var label in Labels)
            {
                var observations = new List<JsonObject>();
                foreach (var record in records)
                {
                    if (Text(record, "label") == label && Text(record, "workload") == workload)
                    {
                        observations.Add(record);
                    }
                }

                Require(observations.Count == repetitions, "Incomplete actual workload/version observations.");
                var completed = new JsonArray();
                var software = new JsonArray();
                var backends = new JsonArray();
                var kinds = new JsonArray();
                foreach (var observation in observations)
                {
                    completed.Add(Unsigned(Object(observation, "measurements"), "completed_images"));
                    software.Add(observation[SoftwareField]!.GetValue<bool>());
                    backends.Add(Unsigned(observation, BackendField));
                    kinds.Add(Unsigned(observation, DeviceKindField));
                }

                row[label] = new JsonObject
                {
                    ["wall_milliseconds_median"] = Median(observations, "wall_milliseconds"),
                    ["process_cpu_milliseconds_median"] = Median(observations, "process_cpu_milliseconds"),
                    ["owner_managed_allocated_bytes_median"] = Median(observations, "owner_managed_allocated_bytes"),
                    ["working_set_after_median"] = Median(observations, "working_set_after"),
                    ["completed_images"] = completed,
                    [SoftwareField] = software,
                    [BackendField] = backends,
                    [DeviceKindField] = kinds,
                };
            }

            row["same_reported_backend_and_device_kind"] = true;
            row["limits"] = "No WPF baseline, displayed-image FPS, GPU-time or statistical-significance claim.";
            rows.Add(row);
        }

        return rows;
    }

    /// <summary>Computes a median of already checked nonnegative observations.</summary>
    /// <param name="records">The actual workload/side observations.</param>
    /// <param name="measurement">The reported measurement name.</param>
    /// <returns>The median, retaining the original raw observations separately.</returns>
    private static double Median(List<JsonObject> records, string measurement)
    {
        var values = new double[records.Count];
        for (var index = 0; index < records.Count; index++)
        {
            values[index] = Nonnegative(Object(records[index], "measurements"), measurement);
        }

        Array.Sort(values);
        var midpoint = values.Length / MedianDivisor;
        return values.Length % MedianDivisor == 0 ? values[midpoint - 1] + ((values[midpoint] - values[midpoint - 1]) / MedianDivisor) : values[midpoint];
    }

    /// <summary>Writes a complete successful report atomically without overwriting older evidence.</summary>
    /// <param name="output">The new explicit output path.</param>
    /// <param name="result">The fully verified actual observation set.</param>
    /// <returns>Completion after the final report is visible.</returns>
    private static async Task PublishComparison(string output, JsonObject result)
    {
        _ = Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        var temporary = $"{output}.tmp-{Guid.NewGuid():N}";
        try
        {
            await using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, bufferSize: 4096, useAsync: true))
            {
                await JsonSerializer.SerializeAsync(stream, result, ComparisonJsonOptions).ConfigureAwait(false);
                await stream.FlushAsync().ConfigureAwait(false);
            }

            File.Move(temporary, output, overwrite: false);
        }
        finally
        {
            try
            {
                if (File.Exists(temporary))
                {
                    File.Delete(temporary);
                }
            }
            catch (IOException)
            {
                // A cleanup failure cannot replace the original failed write or final publication error.
            }
            catch (UnauthorizedAccessException)
            {
                // The incomplete temporary file is never reported as successful output.
            }
        }
    }
}

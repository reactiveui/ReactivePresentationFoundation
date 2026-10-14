// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ViewportPerformanceProbe;

/// <summary>Validates real child-probe contracts before retaining any comparison observation.</summary>
internal static partial class ComparisonRunner
{
    /// <summary>The actual serialized child schema.</summary>
    private const string ProbeSchema = "rpf-viewport-provider-microprobe-v1";

    /// <summary>The native-reported CPU/software device kind.</summary>
    private const uint SoftwareDeviceKind = 4;

    /// <summary>The independently defined original image size.</summary>
    private const int ImageDimension = 64;

    /// <summary>The maximum accepted JSON nesting depth.</summary>
    private const int MaximumJsonDepth = 32;

    /// <summary>The original changed-image warmup count.</summary>
    private const int FrameWarmup = 4;

    /// <summary>The original unchanged-operation warmup count.</summary>
    private const int FastWarmup = 64;

    /// <summary>The native Vulkan backend code.</summary>
    private const ulong VulkanBackend = 1;

    /// <summary>The native Metal backend code.</summary>
    private const ulong MetalBackend = 2;

    /// <summary>The native DX12 backend code.</summary>
    private const ulong DirectXBackend = 4;

    /// <summary>The original geometry mutation workload name.</summary>
    private const string GeometryWorkload = "GeometryBuffers";

    /// <summary>Identifies workloads that actually complete a changed native image per iteration.</summary>
    /// <param name="workload">The exact selected workload.</param>
    /// <returns>Whether each operation must yield a new checked image.</returns>
    private static bool IsChanging(string workload) => workload is "Camera" or "Transform" or GeometryWorkload;

    /// <summary>Parses exactly one result and verifies workload, parameters, binary identity and actual counters.</summary>
    /// <param name="execution">The successful bounded child result.</param>
    /// <param name="options">The requested comparison settings.</param>
    /// <param name="bundle">The unchanged explicit input bundle.</param>
    /// <param name="workload">The requested workload.</param>
    /// <param name="label">The requested binary label.</param>
    /// <param name="repetition">The independent repetition index.</param>
    /// <returns>A verified observed record without inventing measurement values.</returns>
    private static JsonObject ValidateRecord(ChildExecution execution, ComparisonOptions options, ComparisonBundle bundle, string workload, string label, int repetition)
    {
        var record = ParseRecord(execution.Stdout.Text);
        ValidateRequest(record, options, workload, label);
        ValidateOwnershipAndProvenance(record, execution, bundle);
        var backend = Unsigned(record, BackendField);
        var kind = Unsigned(record, DeviceKindField);
        ValidateDevice(record, backend, kind);
        var measurements = Object(record, "measurements");
        var expectedCompletions = IsChanging(workload) ? (ulong)options.FrameIterations : 0;
        ValidateMeasurements(record, measurements, expectedCompletions);
        ValidateLatencies(measurements, expectedCompletions);
        ValidateNativeCounters(record, measurements, workload, backend, kind, expectedCompletions);
        record[nameof(repetition)] = repetition;
        record["launch_utc_unix_seconds"] = execution.LaunchUnixSeconds;
        record["launch_to_exit_seconds_excluded_from_interval"] = execution.LaunchToExitSeconds;
        record["native_stderr"] = execution.Stderr.Text;
        record["native_stderr_characters"] = execution.Stderr.Characters;
        record["native_stderr_clipped"] = execution.Stderr.Clipped;
        record["stdout_characters"] = execution.Stdout.Characters;
        record["child_exit_code"] = execution.ExitCode;
        return record;
    }

    /// <summary>Parses exactly one bounded result and rejects duplicate object keys.</summary>
    /// <param name="stdout">The bounded actual stdout text.</param>
    /// <returns>The actual parsed report.</returns>
    private static JsonObject ParseRecord(string stdout)
    {
        string? json = null;
        using var lines = new StringReader(stdout);
        while (lines.ReadLine() is { } line)
        {
            if (!line.StartsWith('{'))
            {
                continue;
            }

            Require(json is null, "The actual probe emitted more than one JSON result.");
            json = line;
        }

        Require(json is not null, $"The actual probe emitted no JSON result: {Clip(stdout)}");
        var record = JsonNode.Parse(json!, documentOptions: new JsonDocumentOptions { MaxDepth = MaximumJsonDepth }) as JsonObject
            ?? throw new InvalidOperationException("The actual probe result must be a JSON object.");

        // Materialize the property map so duplicate names cannot hide a conflicting label/hash.
        _ = record.Count;
        return record;
    }

    /// <summary>Checks the requested workload identity and bounded operation parameters.</summary>
    /// <param name="record">The actual report.</param>
    /// <param name="options">The requested bounds.</param>
    /// <param name="workload">The requested workload.</param>
    /// <param name="label">The requested side.</param>
    private static void ValidateRequest(JsonObject record, ComparisonOptions options, string workload, string label)
    {
        Require(Text(record, "schema") == ProbeSchema, "Unexpected actual probe schema.");
        Require(Text(record, nameof(label)) == label && Text(record, nameof(workload)) == workload, "Probe workload/label did not match the request.");
        var iterations = IsChanging(workload) ? options.FrameIterations : options.FastIterations;
        Require(Integer(record, nameof(iterations)) == iterations && Integer(record, "image_dimension") == ImageDimension, "Probe parameters did not match the request.");
        var operationWarmup = IsChanging(workload) ? FrameWarmup : FastWarmup;
        var warmup = workload == "Idle" ? 0 : operationWarmup;
        Require(Integer(record, "warmup_operations") == warmup, "Probe warmup did not match the common workload definition.");
    }

    /// <summary>Checks actual ownership, successful retirement and loaded module provenance.</summary>
    /// <param name="record">The actual report.</param>
    /// <param name="execution">The actual successful child.</param>
    /// <param name="bundle">The original frozen bundle.</param>
    private static void ValidateOwnershipAndProvenance(JsonObject record, ChildExecution execution, ComparisonBundle bundle)
    {
        Require(Integer(record, "owner_managed_thread_count") == 1 && Integer(record, "owner_managed_thread_id") > 0, "Actual work did not report one valid owner thread.");
        Require(record["retirement_drain_verified_on_successful_exit"]?.GetValue<bool>() == true && execution.ExitCode == 0, "Successful actual actor drain was not verified.");
        Require(
            string.Equals(Text(record, "adapter_sha256"), bundle.Hashes[bundle.Adapter], StringComparison.OrdinalIgnoreCase)
            && string.Equals(Text(record, "native_sha256"), bundle.Hashes[bundle.Native], StringComparison.OrdinalIgnoreCase),
            "Loaded adapter/native provenance changed.");
    }

    /// <summary>Checks native-reported device and software classification.</summary>
    /// <param name="record">The actual report.</param>
    /// <param name="backend">The actual native backend.</param>
    /// <param name="kind">The actual native device kind.</param>
    private static void ValidateDevice(JsonObject record, ulong backend, ulong kind)
    {
        Require(backend is VulkanBackend or MetalBackend or DirectXBackend && kind <= SoftwareDeviceKind, "Unknown actual native backend/device kind.");
        Require(record["software_device"]?.GetValue<bool>() == (kind == SoftwareDeviceKind), "Software-device label conflicts with the actual device kind.");
        var description = kind == SoftwareDeviceKind ? "native-reported CPU/software device" : "native-reported non-CPU device";
        Require(Text(record, "backend_label") == description, "Backend description conflicts with software-device classification.");
        Require(Text(record, "runtime").Length > 0, "The actual child runtime must be reported.");
    }

    /// <summary>Checks actual interval observations and owner/actor counts.</summary>
    /// <param name="record">The actual report.</param>
    /// <param name="measurements">The actual interval.</param>
    /// <param name="expectedCompletions">The requested acquired-image count.</param>
    private static void ValidateMeasurements(JsonObject record, JsonObject measurements, ulong expectedCompletions)
    {
        Require(Integer(measurements, "provider_actor_threads_before") == 1 && Integer(measurements, "provider_actor_threads_after") == 1, "Actual provider actor was not continuously active.");
        Require(Unsigned(measurements, "completed_images") == expectedCompletions, "Unexpected actual completion count.");
        Require(Integer(measurements, "process_threads_before") > 0 && Integer(measurements, "process_threads_after") > 0, "Actual OS thread observations are invalid.");
        Require(Unsigned(measurements, "last_sequence") != 0, "The actual image sequence is absent.");
        _ = Nonnegative(measurements, "wall_milliseconds");
        _ = Nonnegative(measurements, "process_cpu_milliseconds");
        _ = NonnegativeInteger(measurements, "owner_managed_allocated_bytes");
        _ = NonnegativeInteger(measurements, "process_managed_allocated_bytes_approximate");
        _ = NonnegativeInteger(measurements, "working_set_before");
        _ = NonnegativeInteger(measurements, "working_set_after");
        _ = NonnegativeInteger(record, "process_peak_working_set_since_start");
    }

    /// <summary>Checks every actual latency and the requested completion-array size.</summary>
    /// <param name="measurements">The actual interval.</param>
    /// <param name="expectedCompletions">The requested acquired-image count.</param>
    private static void ValidateLatencies(JsonObject measurements, ulong expectedCompletions)
    {
        var completions = measurements["completion_milliseconds"] as JsonArray
            ?? throw new InvalidOperationException("Missing actual completion observations.");
        Require((ulong)completions.Count == expectedCompletions, "Completion latency count does not match actual images.");
        foreach (var completion in completions)
        {
            var value = completion?.GetValue<double>() ?? throw new InvalidOperationException("Missing completion latency.");
            Require(double.IsFinite(value) && value >= 0, "Invalid completion latency.");
        }
    }

    /// <summary>Checks cumulative render/upload changes while treating submitted_frames as live ownership, not throughput.</summary>
    /// <param name="record">The actual probe report.</param>
    /// <param name="measurements">The actual bounded interval observations.</param>
    /// <param name="workload">The requested workload.</param>
    /// <param name="backend">The reported backend.</param>
    /// <param name="kind">The reported device kind.</param>
    /// <param name="completed">The actual expected acquired images.</param>
    private static void ValidateNativeCounters(JsonObject record, JsonObject measurements, string workload, ulong backend, ulong kind, ulong completed)
    {
        var before = Object(record, "native_before");
        var after = Object(record, "native_after");
        var generation = Unsigned(before, "device_generation");
        Require(generation != 0 && Unsigned(after, "device_generation") == generation, "Native generation changed inside the actual interval.");
        Require(
            Unsigned(before, BackendField) == backend && Unsigned(after, BackendField) == backend
            && Unsigned(before, DeviceKindField) == kind && Unsigned(after, DeviceKindField) == kind,
            "Native endpoint backend/device did not match the report.");
        var renderedBefore = Unsigned(before, "rendered_frames");
        var renderedAfter = Unsigned(after, "rendered_frames");
        Require(
            renderedAfter >= renderedBefore && renderedAfter - renderedBefore == completed
            && Unsigned(record, "rendered_frames_delta") == completed,
            "Cumulative actual rendered images do not match completions.");
        var uploadedBefore = Unsigned(before, "mesh_upload_bytes");
        var uploadedAfter = Unsigned(after, "mesh_upload_bytes");
        Require(uploadedAfter >= uploadedBefore, "Cumulative mesh transfer counter decreased.");
        var transferred = uploadedAfter - uploadedBefore;
        Require(Unsigned(record, "mesh_upload_bytes_delta") == transferred, "Actual mesh-transfer delta did not match endpoints.");
        Require(workload == GeometryWorkload ? transferred != 0 : transferred == 0, "Geometry transfers did not match the actual workload.");
        _ = Unsigned(before, "submitted_frames");
        _ = Unsigned(after, "submitted_frames");
        _ = Unsigned(before, "resident_bytes");
        _ = Unsigned(after, "resident_bytes");
        var initialRevision = Unsigned(measurements, "initial_mesh_revision");
        var finalRevision = Unsigned(measurements, "final_mesh_revision");
        Require(initialRevision != 0 && (workload == GeometryWorkload ? finalRevision > initialRevision : finalRevision == initialRevision), "Actual mesh revisions did not match the workload.");
    }

    /// <summary>Reads one required JSON object without accepting a missing or wrong-typed field.</summary>
    /// <param name="record">The containing object.</param>
    /// <param name="name">The required field.</param>
    /// <returns>The actual object.</returns>
    private static JsonObject Object(JsonObject record, string name) => record[name] as JsonObject
        ?? throw new InvalidOperationException($"Missing actual object: {name}");

    /// <summary>Reads one actual string field.</summary>
    /// <param name="record">The containing object.</param>
    /// <param name="name">The required field.</param>
    /// <returns>The actual value.</returns>
    private static string Text(JsonObject record, string name) => record[name]?.GetValue<string>()
        ?? throw new InvalidOperationException($"Missing actual string: {name}");

    /// <summary>Reads one actual signed integer field.</summary>
    /// <param name="record">The containing object.</param>
    /// <param name="name">The required field.</param>
    /// <returns>The actual value.</returns>
    private static long Integer(JsonObject record, string name) => record[name]?.GetValue<long>()
        ?? throw new InvalidOperationException($"Missing actual integer: {name}");

    /// <summary>Reads one actual unsigned counter field without truncation.</summary>
    /// <param name="record">The containing object.</param>
    /// <param name="name">The required field.</param>
    /// <returns>The actual value.</returns>
    private static ulong Unsigned(JsonObject record, string name) => record[name]?.GetValue<ulong>()
        ?? throw new InvalidOperationException($"Missing actual unsigned counter: {name}");

    /// <summary>Reads one finite nonnegative timing observation.</summary>
    /// <param name="record">The containing object.</param>
    /// <param name="name">The required field.</param>
    /// <returns>The actual finite observation.</returns>
    private static double Nonnegative(JsonObject record, string name)
    {
        var value = record[name]?.GetValue<double>() ?? throw new InvalidOperationException($"Missing actual measurement: {name}");
        Require(double.IsFinite(value) && value >= 0, $"Invalid actual measurement: {name}");
        return value;
    }

    /// <summary>Reads a nonnegative integral byte observation.</summary>
    /// <param name="record">The containing object.</param>
    /// <param name="name">The required field.</param>
    /// <returns>The actual observation.</returns>
    private static long NonnegativeInteger(JsonObject record, string name)
    {
        var value = Integer(record, name);
        Require(value >= 0, $"Invalid actual byte observation: {name}");
        return value;
    }
}

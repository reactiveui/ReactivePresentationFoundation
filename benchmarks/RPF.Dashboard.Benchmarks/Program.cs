// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.IO;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Diagnosers;
using BenchmarkDotNet.Exporters.Json;
using BenchmarkDotNet.Filters;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Running;

namespace RPF.Dashboard.Benchmarks;

/// <summary>Runs isolated dashboard workloads with process-wide allocation traces.</summary>
internal static class Program
{
    /// <summary>Stores the warmup iteration count.</summary>
    private const int Warmups = 8;

    /// <summary>Stores the measured iteration count.</summary>
    private const int Iterations = 20;

    /// <summary>The preflight fleet size.</summary>
    private const int PreflightSensorCount = 16;

    /// <summary>The medium fleet size.</summary>
    private const int MediumSensorCount = 64;

    /// <summary>The large fleet size.</summary>
    private const int LargeSensorCount = 256;

    /// <summary>The dispatch and dashboard workload count.</summary>
    private const int OperationCount = 4;

    /// <summary>The frame capture operation outside benchmark measurement.</summary>
    private const int CaptureOperation = OperationCount;

    /// <summary>Executes selected benchmark cases.</summary>
    /// <param name="args">The BenchmarkDotNet arguments.</param>
    /// <returns>A failing exit code if no benchmark succeeded.</returns>
    private static int Main(string[] args)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("Dashboard comparison requires Windows.");
        }

        if (Array.IndexOf(args, "--preflight") >= 0)
        {
            Preflight();
            return 0;
        }

        if (IsPreflightCase(args))
        {
            PreflightCase(args[1], int.Parse(args[2], System.Globalization.CultureInfo.InvariantCulture));
            return 0;
        }

        var config = ManualConfig.Create(DefaultConfig.Instance)
            .AddJob(CreateJob())
            .AddFilter(new SimpleFilter(MatchesSelectedCase))
            .AddExporter(JsonExporter.Full)
            .AddDiagnoser(CreateProfiler());
        var summaries = BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args, config);
        var measured = false;
        foreach (var summary in summaries)
        {
            measured = true;
            if (summary.HasCriticalValidationErrors)
            {
                return 1;
            }

            foreach (var report in summary.Reports)
            {
                if (!report.Success)
                {
                    return 1;
                }
            }
        }

        return measured || IsInformationRequest(args) ? 0 : 1;
    }

    /// <summary>Configures the measured workload and an optional topology-derived CPU mask.</summary>
    /// <returns>The benchmark worker configuration.</returns>
    private static Job CreateJob()
    {
        var standard = CsProjCoreToolchain.NetCoreApp10_0;
        var toolchain = new Toolchain(standard.Name, new DashboardProjectGenerator(), standard.Builder, standard.Executor);
        var job = Job.Default.WithToolchain(toolchain).WithWarmupCount(Warmups).WithIterationCount(Iterations).WithGcServer(false);
        var affinity = Environment.GetEnvironmentVariable("RPF_BENCHMARK_AFFINITY");
        if (string.IsNullOrEmpty(affinity))
        {
            return job;
        }

        var mask = long.Parse(affinity, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(mask);
        return job.WithAffinity(new(mask));
    }

    /// <summary>Selects allocation or CPU profiling for the benchmark run.</summary>
    /// <returns>The requested profiler.</returns>
    private static EventPipeProfiler CreateProfiler()
    {
        var setting = Environment.GetEnvironmentVariable("RPF_BENCHMARK_PROFILE");
        if (setting is null)
        {
            return new(EventPipeProfile.GcVerbose);
        }

        if (!Enum.TryParse<EventPipeProfile>(setting, out var profile) || !Enum.IsDefined(profile))
        {
            throw new InvalidOperationException($"Unsupported benchmark profile '{setting}'.");
        }

        return new(profile);
    }

    /// <summary>Selects an explicitly requested backend and sensor workload for bounded comparisons.</summary>
    /// <param name="benchmark">The configured benchmark case.</param>
    /// <returns>Whether the case matches the optional environment selections.</returns>
    private static bool MatchesSelectedCase(BenchmarkCase benchmark)
    {
        var backend = Environment.GetEnvironmentVariable("RPF_BENCHMARK_BACKEND");
        var sensors = Environment.GetEnvironmentVariable("RPF_BENCHMARK_SENSORS");
        foreach (var parameter in benchmark.Parameters.Items)
        {
            var requested = parameter.Name == nameof(DashboardBenchmarks.Backend) ? backend : sensors;
            if (requested is not null && !string.Equals(Convert.ToString(parameter.Value, System.Globalization.CultureInfo.InvariantCulture), requested, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Recognizes a request that does not produce measurements.</summary>
    /// <param name="args">The process arguments.</param>
    /// <returns>Whether help or workload listing was requested.</returns>
    private static bool IsInformationRequest(string[] args) => Array.IndexOf(args, "--list") >= 0 || Array.IndexOf(args, "--help") >= 0;

    /// <summary>Recognizes an isolated preflight request.</summary>
    /// <param name="args">The process arguments.</param>
    /// <returns>Whether one case was requested.</returns>
    private static bool IsPreflightCase(string[] args) => args.Length == 3 && args[0] == "--preflight-case";

    /// <summary>Checks both application closures without taking performance measurements.</summary>
    private static void Preflight()
    {
        const string Report = "artifacts/dashboard-preflight.txt";
        _ = Directory.CreateDirectory("artifacts");
        File.WriteAllText(Report, string.Empty);
        foreach (var backend in new[] { "MicrosoftWpf", "Rpf" })
        {
            foreach (var sensorCount in new[] { PreflightSensorCount, MediumSensorCount, LargeSensorCount })
            {
                var start = new ProcessStartInfo("dotnet") { UseShellExecute = false, CreateNoWindow = true };
                start.ArgumentList.Add(typeof(Program).Assembly.Location);
                start.ArgumentList.Add("--preflight-case");
                start.ArgumentList.Add(backend);
                start.ArgumentList.Add(sensorCount.ToString(System.Globalization.CultureInfo.InvariantCulture));
                using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not launch preflight worker.");
                process.WaitForExit();
                if (process.ExitCode != 0)
                {
                    throw new InvalidOperationException($"Preflight failed for {backend}, {sensorCount} sensors.");
                }

                File.AppendAllText(Report, $"{backend}, {sensorCount} sensors, four 1280x800 content scenes: initialization, binding, layout and software render completed.{Environment.NewLine}");
            }
        }
    }

    /// <summary>Checks one process-isolated application and captures its scene.</summary>
    /// <param name="backend">The implementation under test.</param>
    /// <param name="sensorCount">The fleet size.</param>
    private static void PreflightCase(string backend, int sensorCount)
    {
        using var session = new DashboardSession(backend, sensorCount);
        for (var operation = 0; operation < OperationCount; operation++)
        {
            session.Invoke(operation);
        }

        session.Invoke(CaptureOperation);
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;

if (args is ["--alternating", var owner, var countText])
{
    var benchmark = new WpfEventGeneratorBenchmarks { Owner = owner };
    benchmark.Setup();
    for (var warmup = 0; warmup < 5; warmup++)
    {
        benchmark.Baseline();
        benchmark.Candidate();
    }

    Console.WriteLine("Round,Order,Variant,Milliseconds");
    var repetitions = int.Parse(countText, System.Globalization.CultureInfo.InvariantCulture);
    for (var round = 0; round < repetitions; round++)
    {
        for (var position = 0; position < 2; position++)
        {
            var candidate = ((round + position) & 1) != 0;
            var started = Stopwatch.GetTimestamp();
            if (candidate) { benchmark.Candidate(); } else { benchmark.Baseline(); }
            var elapsed = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            Console.WriteLine(FormattableString.Invariant($"{round},{position},{(candidate ? "candidate" : "baseline")},{elapsed:R}"));
        }
    }
}
else
{
    BenchmarkSwitcher.FromAssembly(typeof(WpfEventGeneratorBenchmarks).Assembly).Run(args);
}

/// <summary>Invokes the unchanged real MSBuild target, including its nested SDK file app.</summary>
[WarmupCount(5)]
[IterationCount(15)]
[InvocationCount(1)]
[InProcess]
public class WpfEventGeneratorBenchmarks
{
    private string _root = null!;
    private string _baseline = null!;
    private string _candidate = null!;

    /// <summary>Gets or sets a small or large real schema owner.</summary>
    [Params("RPF.WindowsBase", "RPF.PresentationFramework")]
    public string Owner { get; set; } = "RPF.WindowsBase";

    /// <summary>Snapshots are prepared outside measurements and retain warmed build caches.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _root = Environment.GetEnvironmentVariable("RPF_GENERATOR_BENCHMARK_ROOT")
            ?? throw new InvalidOperationException("Set RPF_GENERATOR_BENCHMARK_ROOT to the prepared snapshots directory.");
        var runtime = Environment.Version.Major;
        _baseline = Path.Combine(_root, $"net{runtime}", "baseline");
        _candidate = Path.Combine(_root, $"net{runtime}", "candidate");
        Run(_baseline);
        Run(_candidate);
        var baseline = File.ReadAllText(Path.Combine(_baseline, "obj", Owner, "WpfEventApi.g.cs"));
        var candidate = File.ReadAllText(Path.Combine(_candidate, "obj", Owner, "WpfEventApi.g.cs"));
        if (!string.Equals(baseline, candidate, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The generated sources differ.");
        }
    }

    /// <summary>Runs HEAD's generator target.</summary>
    [Benchmark(Baseline = true)]
    public void Baseline() => Run(_baseline);

    /// <summary>Runs the working generator target.</summary>
    [Benchmark]
    public void Candidate() => Run(_candidate);

    private void Run(string directory)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = directory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };
        start.ArgumentList.Add("msbuild");
        start.ArgumentList.Add(Owner + ".proj");
        start.ArgumentList.Add("-t:RPFGenerateWpfEventApi");
        start.ArgumentList.Add("-v:q");
        start.ArgumentList.Add("-nologo");
        start.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        // BenchmarkDotNet's build resolver exports its own SDK location. Each snapshot selects its own SDK.
        start.Environment.Remove("MSBuildSDKsPath");
        start.Environment.Remove("MSBUILD_EXE_PATH");
        start.Environment.Remove("MSBuildExtensionsPath");
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start dotnet.");
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(output.GetAwaiter().GetResult() + errors.GetAwaiter().GetResult());
        }
    }
}

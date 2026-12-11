// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Globalization;

namespace RPF.EnumRegistration.Benchmarks;

/// <summary>Times the first registration of sixty-four enums in a fresh process, which is what a module initializer pays once at startup.</summary>
internal static class ColdRegistrationRunner
{
    /// <summary>The label of the conversion registration.</summary>
    private const string Conversion = "conversion";

    /// <summary>The label of the typed value table.</summary>
    private const string Tables = "tables";

    /// <summary>The number of arguments of a command.</summary>
    private const int CommandLength = 3;

    /// <summary>The exit code of a command that was not understood.</summary>
    private const int UsageExitCode = 2;

    /// <summary>The microseconds in a millisecond.</summary>
    private const double MicrosecondsPerMillisecond = 1000;

    /// <summary>The normal quantile of a two-sided 95% interval.</summary>
    private const double NormalQuantile95 = 1.96;

    /// <summary>Gets the writer of the results.</summary>
    private static TextWriter Output => Console.Out;

    /// <summary>Runs one measurement (<c>cold once conversion|tables</c>) or a series (<c>cold series &lt;runs&gt;</c>).</summary>
    /// <param name="args">The command line.</param>
    /// <returns>The exit code.</returns>
    internal static int Run(string[] args)
    {
        if (args.Length >= CommandLength && string.Equals(args[1], "once", StringComparison.Ordinal))
        {
            return RunOnce(args[2]);
        }

        if (args.Length >= CommandLength && string.Equals(args[1], "series", StringComparison.Ordinal))
        {
            return RunSeries(int.Parse(args[2], CultureInfo.InvariantCulture));
        }

        Output.WriteLine("usage: cold once conversion|tables | cold series <runs>");
        return UsageExitCode;
    }

    /// <summary>Registers every enum once and prints the elapsed microseconds.</summary>
    /// <param name="variant">The registration to time.</param>
    /// <returns>The exit code.</returns>
    private static int RunOnce(string variant)
    {
        var start = Stopwatch.GetTimestamp();
        if (string.Equals(variant, Conversion, StringComparison.Ordinal))
        {
            RegistrationWorkload.RegisterConverters();
        }
        else
        {
            RegistrationWorkload.RegisterTables();
        }

        var elapsed = Stopwatch.GetElapsedTime(start);
        Output.WriteLine((elapsed.TotalMilliseconds * MicrosecondsPerMillisecond).ToString("F1", CultureInfo.InvariantCulture));
        return 0;
    }

    /// <summary>Starts a fresh process per sample, alternating the variants, and prints the mean with its 95% interval.</summary>
    /// <param name="runs">The number of processes per variant.</param>
    /// <returns>The exit code.</returns>
    private static int RunSeries(int runs)
    {
        var app = Environment.GetCommandLineArgs()[0];
        var conversion = new double[runs];
        var tables = new double[runs];
        for (var run = 0; run < runs; run++)
        {
            conversion[run] = Sample(app, Conversion);
            tables[run] = Sample(app, Tables);
        }

        Report(Conversion, conversion);
        Report(Tables, tables);
        return 0;
    }

    /// <summary>Starts one process and reads its elapsed microseconds.</summary>
    /// <param name="app">The assembly to start.</param>
    /// <param name="variant">The registration to time.</param>
    /// <returns>The microseconds the process reported.</returns>
    private static double Sample(string app, string variant)
    {
        var info = new ProcessStartInfo(Environment.ProcessPath!) { RedirectStandardOutput = true, UseShellExecute = false };
        info.ArgumentList.Add(app);
        info.ArgumentList.Add("cold");
        info.ArgumentList.Add("once");
        info.ArgumentList.Add(variant);
        using var process = Process.Start(info)!;
        var text = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return double.Parse(text.Trim(), CultureInfo.InvariantCulture);
    }

    /// <summary>Prints the mean and the 95% half-width of a series.</summary>
    /// <param name="variant">The registration that was timed.</param>
    /// <param name="samples">The microseconds per process.</param>
    private static void Report(string variant, double[] samples)
    {
        var mean = 0.0;
        for (var index = 0; index < samples.Length; index++)
        {
            mean += samples[index];
        }

        mean /= samples.Length;
        var squares = 0.0;
        for (var index = 0; index < samples.Length; index++)
        {
            var delta = samples[index] - mean;
            squares += delta * delta;
        }

        var error = NormalQuantile95 * Math.Sqrt(squares / (samples.Length - 1)) / Math.Sqrt(samples.Length);
        Output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{variant}: mean {mean:F1} us, 95% half-width {error:F1} us (n={samples.Length})"));
    }
}

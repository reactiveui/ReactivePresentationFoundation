// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;
using System.Text.Json;

namespace RPF.Validation.DecoratorContent;

/// <summary>Runs bounded real desktop sample observations.</summary>
internal static partial class Program
{
    /// <summary>The ordinary command argument count.</summary>
    private const int ArgumentCount = 1;

    /// <summary>The native command argument count, including the instrumented application path.</summary>
    private const int NativeArgumentCount = 2;

    /// <summary>The exact native supervisor command.</summary>
    private const string NativeMode = "native";

    /// <summary>Requires a real observed invariant.</summary>
    /// <param name="condition">The actual condition.</param>
    /// <param name="message">The concrete failure.</param>
    internal static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Writes a new machine-readable receipt.</summary>
    /// <param name="path">The fresh path.</param>
    /// <param name="value">The actual observations.</param>
    internal static void WriteReceipt(string path, object value)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
        JsonSerializer.Serialize(stream, value);
    }

    /// <summary>Attempts independent cleanup without replacing the first original error.</summary>
    /// <param name="operation">The cleanup action.</param>
    /// <param name="failure">The first original error.</param>
    internal static void Cleanup(Action operation, ref ExceptionDispatchInfo? failure)
    {
        try
        {
            operation();
        }
        catch (Exception error)
        {
            failure ??= ExceptionDispatchInfo.Capture(error);
        }
    }

    /// <summary>Runs exactly one observation mode.</summary>
    /// <param name="args">Mode and instrumented app path for native mode.</param>
    /// <returns>Zero only after the actual observation succeeds.</returns>
    [STAThread]
    private static async Task<int> Main(string[] args)
    {
        try
        {
            Require(args.Length >= ArgumentCount, "Supply a mode.");
            var directory = Directory.CreateTempSubdirectory("rpf-decorator-").FullName;
            await using var standardOutput = new StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true };
            await standardOutput.WriteLineAsync(directory);
            Require(args.Length == (args[0] == NativeMode ? NativeArgumentCount : ArgumentCount), "Unexpected command argument count.");
            return args[0] switch
            {
                "sample" => RunSample(directory),
                "dashboard" => RunDashboard(directory),
                "namescopes" => RunNameScopes(directory),
                NativeMode => await RunNativeAsync(directory, Path.GetFullPath(args[ArgumentCount])),
                _ => throw new ArgumentException("Unknown validation mode.", nameof(args)),
            };
        }
        catch (Exception error)
        {
            await using var output = new StreamWriter(Console.OpenStandardError());
            output.WriteLine(error);
            return 1;
        }
    }
}

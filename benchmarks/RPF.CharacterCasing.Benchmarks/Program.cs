// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace RPF.TextCasingObserver;

/// <summary>Measures actual retained TextBox committed-input operations without mirroring implementation.</summary>
internal static class Program
{
    /// <summary>The committed input payload shared by all cases.</summary>
    private const string Input = "Abg";

    /// <summary>The programmatic text restored before each replacement.</summary>
    private const string Reset = "seed";

    /// <summary>The number of discarded setup operations per mode.</summary>
    private const int WarmupOperations = 256;

    /// <summary>The operations in each independently recorded round.</summary>
    private const int Operations = 1000;

    /// <summary>The independently recorded rounds per casing mode.</summary>
    private const int Rounds = 5;

    /// <summary>The declared product assembly names checked against original runtime bytes.</summary>
    private static readonly string[] AssemblyNames = ["RPF.Core", "RPF.WindowsBase", "PresentationCore", "PresentationFramework", "System.Xaml"];

    /// <summary>The reusable JSON output settings.</summary>
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    /// <summary>The reviewed feature source paths guarded before and after all measurements.</summary>
    private static readonly string[] ProductSources =
    [
        "src/RPF.PresentationFramework/CharacterCasing.cs",
        "src/RPF.PresentationFramework/TextBox.cs",
        "src/RPF.Xaml.Compiler/AttributeEmitter.cs",
        "src/RPF.Xaml.Compiler/AttributeValues.cs",
        "src/RPF.Xaml.Compiler/Compiler.cs",
    ];

    /// <summary>Runs one independent process and writes only validated observations.</summary>
    /// <param name="args">Source root, tool root, original runtime output and output JSON path.</param>
    private static void Main(string[] args)
    {
        if (args.Length != 4)
        {
            throw new ArgumentException("Expected source root, tool root, runtime output and output JSON path.", nameof(args));
        }

        var previousCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            Execute(args);
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
    }

    /// <summary>Captures identities outside the timing windows, then observes all actual casing modes.</summary>
    /// <param name="args">Validated paths supplied by the caller.</param>
    private static void Execute(string[] args)
    {
        var ownerThread = Environment.CurrentManagedThreadId;
        var before = CaptureIdentities(args);
        var rows = new List<Measurement>();
        var cases = new[]
        {
            (Mode: CharacterCasing.Normal, Expected: Input),
            (Mode: CharacterCasing.Lower, Expected: "abg"),
            (Mode: CharacterCasing.Upper, Expected: "ABG"),
        };

        foreach (var item in cases)
        {
            var editor = new TextBox { CharacterCasing = item.Mode, MaxLength = 8 };
            editor.VerifyAccess();
            for (var warmup = 0; warmup < WarmupOperations; warmup++)
            {
                Commit(editor, item.Expected, ownerThread);
            }

            for (var round = 0; round < Rounds; round++)
            {
                var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
                var started = Stopwatch.GetTimestamp();
                for (var operation = 0; operation < Operations; operation++)
                {
                    Commit(editor, item.Expected, ownerThread);
                }

                var stopped = Stopwatch.GetTimestamp();
                var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
                rows.Add(new(item.Mode.ToString(), item.Expected, round, Operations, allocated, stopped - started));
            }

            editor.VerifyAccess();
        }

        var after = CaptureIdentities(args);
        if (!before.SequenceEqual(after))
        {
            throw new InvalidOperationException("Source, observer or runtime identities changed during observation.");
        }

        var result = new
        {
            schemaVersion = 1,
            scope = "Retained TextBox reset, SelectAll, fresh committed TextInput event, actual routed dispatch, and public-result assertions per operation; warmup, control creation, identity IO and JSON output excluded.",
            limitations = "Current-thread managed allocation and wall-clock elapsed only. Normal and conversion cases perform different work. No WPF/native/CPU/all-thread/zero-allocation or speed ranking is established.",
            framework = RuntimeInformation.FrameworkDescription,
            operatingSystem = RuntimeInformation.OSDescription,
            architecture = RuntimeInformation.ProcessArchitecture.ToString(),
            processId = Environment.ProcessId,
            ownerThread,
            culture = "InvariantCulture",
            input = Input,
            reset = Reset,
            maxLength = 8,
            operationsPerRound = Operations,
            roundsPerMode = Rounds,
            warmupOperationsPerMode = WarmupOperations,
            stopwatchFrequency = Stopwatch.Frequency,
            identitiesBefore = before,
            identitiesAfter = after,
            measurements = rows,
        };
        File.WriteAllText(args[3], JsonSerializer.Serialize(result, JsonOptions));
    }

    /// <summary>Performs and verifies a bounded real committed-input replacement on the owner's thread.</summary>
    /// <param name="editor">The retained real control.</param>
    /// <param name="expected">The independently specified final text.</param>
    /// <param name="ownerThread">The creating thread identity.</param>
    private static void Commit(TextBox editor, string expected, int ownerThread)
    {
        if (Environment.CurrentManagedThreadId != ownerThread)
        {
            throw new InvalidOperationException("The editor's owner thread changed.");
        }

        editor.Text = Reset;
        editor.SelectAll();
        var input = new TextCompositionEventArgs(Input) { RoutedEvent = UIElement.TextInputEvent };
        editor.RaiseEvent(input);
        if (editor.Text != expected || editor.CaretIndex != expected.Length || editor.SelectionLength != 0
            || !input.Handled || input.Text != Input)
        {
            throw new InvalidOperationException("Committed input did not preserve the expected public editing contract.");
        }
    }

    /// <summary>Guards product sources, this executable's source, and original/loaded assembly bytes and MVIDs.</summary>
    /// <param name="args">Source root, tool root and original runtime directory.</param>
    /// <returns>The deterministic public source and runtime identities.</returns>
    private static Identity[] CaptureIdentities(string[] args)
    {
        var identities = new List<Identity>();
        foreach (var relativePath in ProductSources)
        {
            identities.Add(Identify(Path.Combine(args[0], relativePath), false));
        }

        identities.Add(Identify(Path.Combine(args[1], "Program.cs"), false));
        identities.Add(Identify(Path.Combine(args[1], "CharacterCasingObserver.csproj"), false));
        identities.Add(Identify(Assembly.GetExecutingAssembly().Location, true));
        foreach (var name in AssemblyNames)
        {
            var loaded = Identify(Assembly.Load(new AssemblyName(name)).Location, true);
            var original = Identify(Path.Combine(args[2], name + ".dll"), true);
            if (loaded.Sha256 != original.Sha256 || loaded.Mvid != original.Mvid)
            {
                throw new InvalidOperationException("An ordinary assembly reference differs from the original completed runtime.");
            }

            identities.Add(original);
            identities.Add(loaded);
        }

        return identities.ToArray();
    }

    /// <summary>Reads the whole-file digest and optionally the public assembly module identifier.</summary>
    /// <param name="path">The guarded file path.</param>
    /// <param name="assembly">Whether to inspect public PE metadata.</param>
    /// <returns>The current immutable identity.</returns>
    private static Identity Identify(string path, bool assembly)
    {
        var fullPath = Path.GetFullPath(path);
        using var stream = File.OpenRead(fullPath);
        var sha256 = Convert.ToHexStringLower(SHA256.HashData(stream));
        string? mvid = null;
        if (assembly)
        {
            stream.Position = 0;
            using var reader = new PEReader(stream);
            var metadata = reader.GetMetadataReader();
            mvid = metadata.GetGuid(metadata.GetModuleDefinition().Mvid).ToString();
        }

        return new(fullPath, sha256, mvid);
    }

    /// <summary>Describes a source or public runtime module identity.</summary>
    /// <param name="Path">The full original or loaded path.</param>
    /// <param name="Sha256">The whole-file SHA-256.</param>
    /// <param name="Mvid">The public module identifier when applicable.</param>
    private sealed record Identity(string Path, string Sha256, string? Mvid);

    /// <summary>Retains exact elapsed ticks and allocated bytes for one validated batch.</summary>
    /// <param name="Mode">The configured casing mode.</param>
    /// <param name="Expected">The independently required result of every operation.</param>
    /// <param name="Round">The zero-based round.</param>
    /// <param name="Operations">The exact number of complete edit operations.</param>
    /// <param name="ManagedBytes">Current-thread managed bytes allocated in the batch.</param>
    /// <param name="ElapsedTicks">Wall-clock elapsed ticks at the captured frequency.</param>
    private sealed record Measurement(string Mode, string Expected, int Round, int Operations, long ManagedBytes, long ElapsedTicks);
}

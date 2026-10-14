// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Security.Cryptography;

namespace ViewportPerformanceProbe;

/// <summary>Compares actual bounded child-probe observations without entering the owner measurement interval.</summary>
internal static partial class ComparisonRunner
{
    /// <summary>The three repetitions used unless explicitly overridden.</summary>
    private const int DefaultRepetitions = 3;

    /// <summary>The maximum independent repetitions per workload and binary set.</summary>
    private const int MaximumRepetitions = 10;

    /// <summary>The changing-frame operation default.</summary>
    private const int DefaultFrameIterations = 32;

    /// <summary>The changing-frame operation bound.</summary>
    private const int MaximumFrameIterations = 128;

    /// <summary>The unchanged-operation default.</summary>
    private const int DefaultFastIterations = 4096;

    /// <summary>The unchanged-operation bound.</summary>
    private const int MaximumFastIterations = 100_000;

    /// <summary>The idle observation default in milliseconds.</summary>
    private const int DefaultIdleMilliseconds = 250;

    /// <summary>The idle observation bound in milliseconds.</summary>
    private const int MaximumIdleMilliseconds = 2000;

    /// <summary>The per-process timeout default in seconds.</summary>
    private const double DefaultProcessTimeout = 40;

    /// <summary>The per-process timeout bound in seconds.</summary>
    private const double MaximumProcessTimeout = 180;

    /// <summary>The argument count in one flag/value pair.</summary>
    private const int FlagArgumentCount = 2;

    /// <summary>The original frame-count flag.</summary>
    private const string FrameFlag = "--frame-iterations";

    /// <summary>The original unchanged-operation-count flag.</summary>
    private const string FastFlag = "--fast-iterations";

    /// <summary>The original idle-duration flag.</summary>
    private const string IdleFlag = "--idle-milliseconds";

    /// <summary>The accepted explicit comparison flags.</summary>
    private static readonly HashSet<string> AllowedFlags =
    [
        with(comparer: StringComparer.Ordinal),
        "--baseline-probe", "--candidate-probe", "--dotnet", "--output", "--repetitions",
        FrameFlag, FastFlag, IdleFlag, "--process-timeout",
    ];

    /// <summary>Parses only the explicit comparison flags and refuses duplicates or invalid bounds.</summary>
    /// <param name="args">The arguments after --compare.</param>
    /// <returns>The reviewed file inputs and bounded operation settings.</returns>
    private static ComparisonOptions ParseOptions(string[] args)
    {
        var flags = ReadFlags(args);
        var baseline = Path.GetFullPath(RequiredFlag(flags, "--baseline-probe"));
        var candidate = Path.GetFullPath(RequiredFlag(flags, "--candidate-probe"));
        var dotnet = ResolveExecutable(RequiredFlag(flags, "--dotnet"));
        var output = Path.GetFullPath(RequiredFlag(flags, "--output"));
        var repetitions = IntegerFlag(flags, "--repetitions", DefaultRepetitions);
        var frameIterations = IntegerFlag(flags, FrameFlag, DefaultFrameIterations);
        var fastIterations = IntegerFlag(flags, FastFlag, DefaultFastIterations);
        var idleMilliseconds = IntegerFlag(flags, IdleFlag, DefaultIdleMilliseconds);
        var timeout = flags.TryGetValue("--process-timeout", out var text)
            ? double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture)
            : DefaultProcessTimeout;
        ValidateBounds(repetitions, frameIterations, fastIterations, idleMilliseconds, timeout);
        Require(!File.Exists(output) && !Directory.Exists(output), "Comparison output already exists; choose a new output instead of overwriting evidence.");
        return new(baseline, candidate, dotnet, output, repetitions, frameIterations, fastIterations, idleMilliseconds, timeout);
    }

    /// <summary>Checks numeric bounds without starting a child.</summary>
    /// <param name="repetitions">The repeat count.</param>
    /// <param name="frames">The changed-frame count.</param>
    /// <param name="fast">The unchanged-operation count.</param>
    /// <param name="idle">The observation interval.</param>
    /// <param name="timeout">The finite child deadline.</param>
    private static void ValidateBounds(int repetitions, int frames, int fast, int idle, double timeout)
    {
        Require(repetitions is >= 1 and <= MaximumRepetitions, "Repetitions must be in 1..10.");
        Require(frames is >= 1 and <= MaximumFrameIterations, "Iteration bounds exceeded.");
        Require(fast is >= 1 and <= MaximumFastIterations, "Iteration bounds exceeded.");
        Require(idle is >= 1 and <= MaximumIdleMilliseconds, "Observation/process timeout bounds exceeded.");
        Require(double.IsFinite(timeout) && timeout is > 0 and <= MaximumProcessTimeout, "Observation/process timeout bounds exceeded.");
    }

    /// <summary>Admits known flags and rejects duplicate aliases.</summary>
    /// <param name="args">The explicit caller arguments.</param>
    /// <returns>The unique normalized flags.</returns>
    private static Dictionary<string, string> ReadFlags(string[] args)
    {
        var flags = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var index = 0; index < args.Length; index += FlagArgumentCount)
        {
            Require(index + 1 < args.Length, "Each comparison flag requires its value.");
            var flag = args[index] switch
            {
                "--frames" => FrameFlag,
                "--fast" => FastFlag,
                "--idle" => IdleFlag,
                _ => args[index],
            };
            Require(AllowedFlags.Contains(flag), $"Unknown comparison flag: {flag}");
            Require(flags.TryAdd(flag, args[index + 1]), $"Duplicate comparison flag: {flag}");
        }

        return flags;
    }

    /// <summary>Reads one mandatory nonempty path or executable argument.</summary>
    /// <param name="flags">The explicit flags.</param>
    /// <param name="name">The mandatory flag name.</param>
    /// <returns>The supplied argument.</returns>
    private static string RequiredFlag(Dictionary<string, string> flags, string name)
    {
        Require(flags.TryGetValue(name, out var value) && !string.IsNullOrWhiteSpace(value), $"Missing required comparison flag: {name}");
        return value!;
    }

    /// <summary>Reads an optional bounded integer argument.</summary>
    /// <param name="flags">The explicit flags.</param>
    /// <param name="name">The flag name.</param>
    /// <param name="fallback">The default value.</param>
    /// <returns>The parsed or default value.</returns>
    private static int IntegerFlag(Dictionary<string, string> flags, string name, int fallback) =>
        flags.TryGetValue(name, out var value) ? int.Parse(value, CultureInfo.InvariantCulture) : fallback;

    /// <summary>Resolves an actual executable path, including the legacy dotnet name on PATH, without a shell.</summary>
    /// <param name="argument">The executable path or name.</param>
    /// <returns>The actual existing executable file.</returns>
    private static string ResolveExecutable(string argument)
    {
        if (File.Exists(argument))
        {
            return Path.GetFullPath(argument);
        }

        if (!Path.IsPathRooted(argument) && argument.IndexOfAny([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar]) < 0)
        {
            var name = OperatingSystem.IsWindows() && !argument.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? $"{argument}.exe" : argument;
            foreach (var directory in (Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(Path.PathSeparator))
            {
                if (string.IsNullOrWhiteSpace(directory))
                {
                    continue;
                }

                var candidate = Path.Combine(directory.Trim('"'), name);
                if (File.Exists(candidate))
                {
                    return Path.GetFullPath(candidate);
                }
            }
        }

        throw new FileNotFoundException("The supplied dotnet executable does not exist.", argument);
    }

    /// <summary>Fingerprints every managed DLL, native module and probe runtime descriptor beside the actual probe.</summary>
    /// <param name="probe">The explicit probe assembly file.</param>
    /// <returns>The exact supplied bundle fingerprint set.</returns>
    private static ComparisonBundle CaptureBundle(string probe)
    {
        Require(File.Exists(probe) && string.Equals(Path.GetExtension(probe), ".dll", StringComparison.OrdinalIgnoreCase), $"An actual probe DLL is required: {probe}");
        var directory = Path.GetDirectoryName(probe)!;
        var native = Path.Combine(directory, NativeFileName());
        var adapter = Path.Combine(directory, "RPF.Viewport.Rust.dll");
        Require(File.Exists(adapter) && File.Exists(native), "The actual adapter/native library must be beside the supplied probe.");
        var paths = new SortedSet<string>(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal) { probe, native };
        foreach (var path in Directory.EnumerateFiles(directory))
        {
            if (IsBundleFile(path, probe))
            {
                _ = paths.Add(Path.GetFullPath(path));
            }
        }

        var hashes = new Dictionary<string, string>(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
        foreach (var path in paths)
        {
            hashes.Add(path, StableHash(path));
        }

        return new(probe, adapter, native, hashes);
    }

    /// <summary>Selects the genuine platform-specific adjacent native library.</summary>
    /// <returns>The required native file name.</returns>
    private static string NativeFileName()
    {
        if (OperatingSystem.IsWindows())
        {
            return "rpf_viewport_native.dll";
        }

        return OperatingSystem.IsMacOS() ? "librpf_viewport_native.dylib" : "librpf_viewport_native.so";
    }

    /// <summary>Includes every adjacent runtime binary and probe descriptor in the frozen bundle.</summary>
    /// <param name="path">The actual adjacent file.</param>
    /// <param name="probe">The supplied probe path.</param>
    /// <returns>Whether the file contributes to the original fingerprint set.</returns>
    private static bool IsBundleFile(string path, string probe) =>
        path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".so", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".dylib", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            || string.Equals(Path.GetFileName(path), Path.GetFileNameWithoutExtension(probe), OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal)
            || path.EndsWith(".deps.json", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".runtimeconfig.json", StringComparison.OrdinalIgnoreCase);

    /// <summary>Rejects new, removed or changed bundle inputs instead of refreshing provenance.</summary>
    /// <param name="bundle">The originally fingerprinted explicit bundle.</param>
    private static void VerifyBundle(ComparisonBundle bundle)
    {
        var observed = CaptureBundle(bundle.Probe);
        Require(observed.Hashes.Count == bundle.Hashes.Count, $"Bundle file set changed: {bundle.Probe}");
        foreach (var pair in bundle.Hashes)
        {
            Require(observed.Hashes.TryGetValue(pair.Key, out var value) && value == pair.Value, $"Bundle provenance changed: {pair.Key}");
        }
    }

    /// <summary>Hashes an existing binary/descriptor while rejecting an ordinary concurrent rewrite.</summary>
    /// <param name="path">The actual input file.</param>
    /// <returns>The lower-case SHA256 fingerprint.</returns>
    private static string StableHash(string path)
    {
        var before = new FileInfo(path);
        Require(before.Exists, $"Missing actual input file: {path}");
        var length = before.Length;
        var changed = before.LastWriteTimeUtc;
        using var stream = File.OpenRead(path);
        var hash = Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
        before.Refresh();
        Require(before.Exists && before.Length == length && before.LastWriteTimeUtc == changed, $"Input changed while hashing: {path}");
        return hash;
    }

    /// <summary>Compares complete SHA256 bytes without short-circuiting hash equality.</summary>
    /// <param name="actual">The actual captured hexadecimal digest.</param>
    /// <param name="expected">The original frozen hexadecimal digest.</param>
    /// <returns>Whether all digest bytes match.</returns>
    private static bool EqualFingerprint(string actual, string expected) =>
        CryptographicOperations.FixedTimeEquals(Convert.FromHexString(actual), Convert.FromHexString(expected));

    /// <summary>Rejects a mismatch without inventing a comparison observation.</summary>
    /// <param name="condition">The required actual observation.</param>
    /// <param name="message">The failure detail.</param>
    private static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Stores explicit comparison inputs and bounded settings.</summary>
    /// <param name="BaselineProbe">The actual baseline DLL.</param>
    /// <param name="CandidateProbe">The actual candidate DLL.</param>
    /// <param name="Dotnet">The resolved executable file.</param>
    /// <param name="Output">The new report file.</param>
    /// <param name="Repetitions">The independent repeat count.</param>
    /// <param name="FrameIterations">The changed-image count per child.</param>
    /// <param name="FastIterations">The unchanged-operation count per child.</param>
    /// <param name="IdleMilliseconds">The idle interval parameter.</param>
    /// <param name="ProcessTimeout">The exit/pipe timeout in seconds.</param>
    private sealed record ComparisonOptions(
        string BaselineProbe,
        string CandidateProbe,
        string Dotnet,
        string Output,
        int Repetitions,
        int FrameIterations,
        int FastIterations,
        int IdleMilliseconds,
        double ProcessTimeout);

    /// <summary>Stores immutable expected binary fingerprints.</summary>
    /// <param name="Probe">The exact probe path.</param>
    /// <param name="Adapter">The adjacent adapter path.</param>
    /// <param name="Native">The adjacent native module path.</param>
    /// <param name="Hashes">The originally captured complete file fingerprint set.</param>
    private sealed record ComparisonBundle(string Probe, string Adapter, string Native, Dictionary<string, string> Hashes);
}

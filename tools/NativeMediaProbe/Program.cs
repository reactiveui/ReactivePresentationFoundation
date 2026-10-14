// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text.Json;

namespace NativeMediaProbe;

/// <summary>Runs the independent real-media CLI without Python or production adapter implementation dependencies.</summary>
internal static class Program
{
    /// <summary>Runs one explicit command and reports a genuine failing status for unmet assertions.</summary>
    /// <param name="args">The command, library/fixture paths and explicit options.</param>
    /// <returns>Zero only after actual requested checks complete.</returns>
    [SuppressMessage("Style", "SST1449", Justification = "This native verification CLI reports the actual unmet observation to its invoking process.")]
    private static int Main(string[] args)
    {
        try
        {
            var options = new Options(args);
            if (options.Command == "fixtures")
            {
                FixtureGenerator.Run(options);
                return 0;
            }

            if (options.Command == "traversal-matrix")
            {
                TraversalMatrix.Run(options);
                return 0;
            }

            var native = new NativeApi(options.Library);
            var capabilities = native.Capabilities();
            ProbeSupport.Require(capabilities.AvformatMajor != 0 && capabilities.AvcodecMajor != 0 && capabilities.AvutilMajor != 0, "Real FFmpeg capability versions were absent.");
            WriteIdentity(native, options, capabilities);
            switch (options.Command)
            {
                case "budget":
                    ProbeSupport.Write(BudgetProbe.Run(native, options));
                    break;
                case "correctness":
                    CorrectnessProbe.Run(native, options);
                    break;
                case "late-preview":
                    CorrectnessProbe.LatePreview(native, options.Fixture);
                    break;
                case "hook-diagnostic":
                    ProbeSupport.Write(LatePreviewProcess.DiagnoseRuntimeMutation());
                    break;
                case "traversal":
                    ProbeSupport.Write(TraversalProbe.Run(native, options));
                    break;
                case "perf":
                    ProbeSupport.Write(PerformanceProbe.Run(native, options));
                    break;
                default:
                    throw new ArgumentException("Unknown subcommand. Use budget, correctness, late-preview, traversal, traversal-matrix, perf or fixtures.");
            }

            GC.KeepAlive(native);
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }

    /// <summary>Writes optional actual library/fixture/capability identities separately from the historical output protocol.</summary>
    /// <param name="native">The real loaded input.</param>
    /// <param name="options">The explicit inputs and optional identity output.</param>
    /// <param name="capabilities">The real native capability fields.</param>
    private static void WriteIdentity(NativeApi native, Options options, CapabilitiesPacket capabilities)
    {
        if (!options.Has("identity-output"))
        {
            return;
        }

        var fixtures = new List<object>();
        string[] paths = File.Exists(options.Fixture) ? [options.Fixture] : Directory.GetFiles(options.Fixture);
        Array.Sort(paths, StringComparer.Ordinal);
        foreach (var path in paths)
        {
            using var stream = File.OpenRead(path);
            fixtures.Add(new { path = Path.GetFullPath(path), bytes = stream.Length, sha256 = Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant() });
        }

        var value = new
        {
            command = options.Command, library = native.LibraryPath, library_sha256 = native.LibrarySha256,
            fixture_inputs = fixtures,
            capabilities = new
            {
                byte_size = capabilities.ByteSize, abi_version = capabilities.Version,
                flags = capabilities.Flags, avformat_major = capabilities.AvformatMajor, avcodec_major = capabilities.AvcodecMajor,
                avutil_major = capabilities.AvutilMajor, swscale_major = capabilities.SwscaleMajor, swresample_major = capabilities.SwresampleMajor,
            },
            measurement_scope = "Native protocol with managed CLI/CLR overhead; historical Python measurements remain separately attributed.",
        };
        File.WriteAllText(options.Required("identity-output"), JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true }));
    }
}

/// <summary>Parses explicit CLI inputs without importing a legacy Python binding.</summary>
internal sealed class Options
{
    /// <summary>The user-supplied option values.</summary>
    private readonly Dictionary<string, string> _values = new(StringComparer.Ordinal);

    /// <summary>Initializes a new instance of the <see cref="Options"/> class.</summary>
    /// <param name="args">The command and explicit source inputs.</param>
    internal Options(string[] args)
    {
        ProbeSupport.Require(args.Length >= 2, "Usage: NativeMediaProbe fixtures DIRECTORY [--kind correctness|perf|budget|raw], or COMMAND LIBRARY FIXTURE [options].");
        Command = args[0];
        var fixtureOnly = Command == "fixtures";
        ProbeSupport.Require(fixtureOnly || args.Length >= 3, "A native command requires explicit LIBRARY and FIXTURE inputs.");
        Library = fixtureOnly ? string.Empty : Path.GetFullPath(args[1]);
        Fixture = Path.GetFullPath(args[fixtureOnly ? 1 : 2]);
        for (var index = fixtureOnly ? 2 : 3; index < args.Length; index++)
        {
            var key = args[index];
            ProbeSupport.Require(key.StartsWith("--", StringComparison.Ordinal), $"Unexpected argument {key}.");
            key = key[2..];
            var value = "true";
            if (key is not ("require-audio" or "check-late-preview"))
            {
                index = checked(index + 1);
                ProbeSupport.Require(index < args.Length, $"Option --{key} requires a value.");
                value = args[index];
            }

            ProbeSupport.Require(_values.TryAdd(key, value), $"Duplicate --{key} option.");
        }

        string[] allowed = Command switch
        {
            "fixtures" => ["kind", "ffmpeg"],
            "budget" => ["mode", "expect", "timeout", "stall-seconds", "default-source", "identity-output", "harness-directory"],
            "correctness" => ["require-audio", "check-late-preview", "identity-output"],
            "late-preview" => ["identity-output"],
            "hook-diagnostic" => ["identity-output"],
            "traversal" => ["decode-threads", "sample-milliseconds", "timeout", "identity-output", "harness-directory"],
            "traversal-matrix" => ["output-directory", "repeats", "sample-milliseconds", "timeout"],
            "perf" => ["players", "decode-threads", "codec", "identity-output"],
            _ => throw new ArgumentException("Unknown native media subcommand."),
        };
        var accepted = new HashSet<string>(allowed, StringComparer.Ordinal);
        foreach (var key in _values.Keys)
        {
            ProbeSupport.Require(accepted.Contains(key), $"--{key} is not an option of {Command}.");
        }
    }

    /// <summary>Gets the actual selected command.</summary>
    internal string Command { get; }

    /// <summary>Gets the actual explicit old/new library input.</summary>
    internal string Library { get; }

    /// <summary>Gets the actual explicit fixture path.</summary>
    internal string Fixture { get; }

    /// <summary>Reads an explicitly required option.</summary>
    /// <param name="key">The option name.</param>
    /// <returns>The actual option value.</returns>
    internal string Required(string key) => _values.TryGetValue(key, out var value) ? value : throw new ArgumentException($"--{key} is required.");

    /// <summary>Reads an option or its documented default.</summary>
    /// <param name="key">The option name.</param>
    /// <param name="fallback">The original default.</param>
    /// <returns>The selected actual option.</returns>
    internal string Value(string key, string fallback) => _values.GetValueOrDefault(key, fallback);

    /// <summary>Tests explicit option presence.</summary>
    /// <param name="key">The option.</param>
    /// <returns>Whether the caller supplied it.</returns>
    internal bool Has(string key) => _values.ContainsKey(key);

    /// <summary>Reads a boolean gate switch.</summary>
    /// <param name="key">The switch.</param>
    /// <returns>Whether the gate was requested.</returns>
    internal bool Flag(string key) => Has(key);

    /// <summary>Reads an invariant integer setting.</summary>
    /// <param name="key">The option.</param>
    /// <param name="fallback">The original default.</param>
    /// <returns>The supplied integer.</returns>
    internal int Int(string key, int fallback) => Has(key) ? int.Parse(Required(key), CultureInfo.InvariantCulture) : fallback;

    /// <summary>Reads a finite invariant duration setting.</summary>
    /// <param name="key">The option.</param>
    /// <param name="fallback">The original default.</param>
    /// <returns>The supplied finite number.</returns>
    internal double Double(string key, double fallback)
    {
        var value = Has(key) ? double.Parse(Required(key), CultureInfo.InvariantCulture) : fallback;
        ProbeSupport.Require(double.IsFinite(value), $"--{key} must be finite.");
        return value;
    }
}

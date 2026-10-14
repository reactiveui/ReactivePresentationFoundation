#:property TargetFramework=net10.0
#:property TreatWarningsAsErrors=true
// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Rpf.Tools.InitializationRuntimeFreeze;

/// <summary>Defines root-owned capture of current benchmark outputs and distinct authored source/config identities.</summary>
internal static class Program
{
    /// <summary>The unchanged definition required for the separately named final phase.</summary>
    private const string MeasurementSourceSha256 = "f79291c20ccb1a1e42f364c3d68b41f7dc9ee790d0518a68788d181a67bc8bb1";

    /// <summary>Captures an exclusively named final runtime only after root has completed its actual strict benchmark rebuild.</summary>
    private static void Main()
    {
        var root = Directory.GetCurrentDirectory();
        var source = Path.Combine(root, "artifacts/viewport-controls-gate/source");
        var destination = Path.Combine(root, "artifacts/framework-initialization-measurement-final-runtime");
        Require(!Directory.Exists(destination), "The final runtime snapshot already exists; preserve it and use a separately reviewed name.");
        Require(HashFile(Path.Combine(source, "measure/Program.cs")) == MeasurementSourceSha256, "The final phase must use the same measured C# definition.");
        var sourceRecords = CaptureSources(source);
        var binaries = Path.Combine(source, "measure/bin/Release/net10.0");
        var captured = CaptureRuntime(binaries);
        _ = Directory.CreateDirectory(destination);
        var runtimeRecords = WriteRuntime(destination, captured);
        VerifySources(source, sourceRecords);
        VerifyRuntime(binaries, captured);
        WriteReceipt(destination, sourceRecords, runtimeRecords, TimeProvider.System);
    }

    /// <summary>Captures every authored input in the original five-project benchmark closure and owned configuration roots.</summary>
    /// <param name="source">The exact current root-owned gate.</param>
    /// <returns>The actual dynamic source/config identity records.</returns>
    private static JsonArray CaptureSources(string source)
    {
        var records = new JsonArray();
        foreach (var relative in new[]
        {
            "src/RPF.Core", "src/RPF.WindowsBase", "src/RPF.System.Xaml", "src/RPF.PresentationCore", "src/RPF.PresentationFramework", "measure", "schema", "build",
        })
        {
            foreach (var file in Directory.EnumerateFiles(Path.Combine(source, relative), "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
            {
                var parts = Path.GetRelativePath(source, file).Split(Path.DirectorySeparatorChar);
                if (parts.Any(static part => part is "bin" or "obj" or "artifacts" or "target" or ".git"))
                {
                    continue;
                }

                records.Add((JsonNode)Identity(file));
            }
        }

        foreach (var name in new[]
        {
            ".editorconfig", "Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props", "global.json", "src/Directory.Build.props", "tools/GenerateWpfEventApi.cs",
        })
        {
            records.Add((JsonNode)Identity(Path.Combine(source, name)));
        }

        return records;
    }

    /// <summary>Captures actual complete output bytes before writing the distinct snapshot.</summary>
    /// <param name="binaries">The strict-rebuilt benchmark output directory.</param>
    /// <returns>The actual output names and bytes, with no fixed file-count assumption.</returns>
    private static List<(string Relative, byte[] Bytes)> CaptureRuntime(string binaries)
    {
        Require(File.Exists(Path.Combine(binaries, "FrameworkInitializationMeasurements.dll")), "The actual benchmark output is missing.");
        var captured = new List<(string Relative, byte[] Bytes)>();
        foreach (var file in Directory.EnumerateFiles(binaries, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            captured.Add((Path.GetRelativePath(binaries, file), File.ReadAllBytes(file)));
        }

        Require(captured.Count != 0, "The actual benchmark output contains no files.");
        return captured;
    }

    /// <summary>Writes exactly captured output bytes and records their separate actual snapshot identities.</summary>
    /// <param name="destination">The exclusively named final runtime directory.</param>
    /// <param name="captured">The actual output image retained before writes.</param>
    /// <returns>The actual dynamic deployed file identities.</returns>
    private static JsonArray WriteRuntime(string destination, List<(string Relative, byte[] Bytes)> captured)
    {
        var records = new JsonArray();
        foreach (var file in captured)
        {
            var path = Path.Combine(destination, file.Relative);
            _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read))
            {
                output.Write(file.Bytes);
            }

            records.Add((JsonNode)Identity(path));
        }

        return records;
    }

    /// <summary>Rejects authored input drift during the snapshot operation.</summary>
    /// <param name="source">The authored source/config root.</param>
    /// <param name="records">The original exact source identity capture.</param>
    private static void VerifySources(string source, JsonArray records)
    {
        Require(JsonNode.DeepEquals(records, CaptureSources(source)), "Authored input paths or bytes changed during final runtime freeze.");
    }

    /// <summary>Rejects output additions, removals or changed bytes during the freeze.</summary>
    /// <param name="binaries">The root-owned output directory.</param>
    /// <param name="captured">The original exact output bytes.</param>
    private static void VerifyRuntime(string binaries, List<(string Relative, byte[] Bytes)> captured)
    {
        var paths = Directory.EnumerateFiles(binaries, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal).ToArray();
        Require(paths.Length == captured.Count, "Output paths changed during final runtime freeze.");
        for (var index = 0; index < paths.Length; index++)
        {
            var file = captured[index];
            Require(Path.GetRelativePath(binaries, paths[index]) == file.Relative, "Output paths changed during final runtime freeze.");
            var expected = Convert.ToHexString(SHA256.HashData(file.Bytes)).ToLowerInvariant();
            Require(HashFile(paths[index]) == expected, "Output bytes changed during final runtime freeze: " + paths[index]);
        }
    }

    /// <summary>Records actual counts and clock without rewriting any older phase or claiming source hashes alone prove a build.</summary>
    /// <param name="destination">The distinct final runtime directory.</param>
    /// <param name="sources">The actual source/config identities.</param>
    /// <param name="runtime">The actual copied output identities.</param>
    /// <param name="timeProvider">The caller-supplied genuine receipt clock.</param>
    private static void WriteReceipt(string destination, JsonArray sources, JsonArray runtime, TimeProvider timeProvider)
    {
        var receipt = new JsonObject
        {
            ["scope"] = "Final current initialization benchmark snapshot after metadata and protected raw-visual repair. " +
                "Source and actual output identities remain distinct; strict build evidence is separately supplied by root.",
            ["frozenUtc"] = timeProvider.GetUtcNow().ToString("O"),
            ["measurementSourceSha256"] = MeasurementSourceSha256,
            ["sourceIdentityCount"] = sources.Count,
            ["runtimeFileCount"] = runtime.Count,
            ["sourceFingerprintsStableDuringFreeze"] = true,
            ["outputFingerprintsStableDuringFreeze"] = true,
            ["sourceInputs"] = sources,
            ["actualRuntimeFiles"] = runtime,
        };
        var path = Path.Combine(destination, "composition-receipt.json");
        using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        using var writer = new Utf8JsonWriter(output, new() { Indented = true });
        receipt.WriteTo(writer);
    }

    /// <summary>Captures actual file length and content hash.</summary>
    /// <param name="path">The actual file.</param>
    /// <returns>The exact identity record.</returns>
    private static JsonObject Identity(string path)
    {
        using var input = File.OpenRead(path);
        return new()
        {
            ["path"] = path,
            ["bytes"] = input.Length,
            ["sha256"] = Convert.ToHexString(SHA256.HashData(input)).ToLowerInvariant(),
        };
    }

    /// <summary>Hashes actual source bytes for read-only guard checks.</summary>
    /// <param name="path">The actual input path.</param>
    /// <returns>The lowercase SHA-256.</returns>
    private static string HashFile(string path)
    {
        using var input = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(input)).ToLowerInvariant();
    }

    /// <summary>Rejects an unmet concrete freeze prerequisite.</summary>
    /// <param name="condition">The actual prerequisite.</param>
    /// <param name="message">The concrete failure.</param>
    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}

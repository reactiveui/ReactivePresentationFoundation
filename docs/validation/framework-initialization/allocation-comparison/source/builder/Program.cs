// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;

namespace FrameworkInitializationBaselineBuilder;

/// <summary>Freezes a guarded owned-source baseline without borrowing generated or compiled gate output.</summary>
internal static class Program
{
    private const string RootProject = "src/RPF.PresentationFramework/RPF.PresentationFramework.csproj";
    private const string OutputContainer = "artifacts/framework-initialization-measurement-baseline";
    private const string ExplicitManifest = "artifacts/framework-initialization-contract-stage/manifest.json";
    private static readonly JsonSerializerOptions ReceiptOptions = new() { WriteIndented = true };

    /// <summary>Accepts repository root, reviewed input-guard JSON and its independently reviewed SHA256.</summary>
    private static int Main(string[] args)
    {
        try
        {
            if (args.Length != 3) throw new ArgumentException("Supply REPOSITORY_ROOT INPUT_GUARDS_JSON EXPECTED_INPUT_GUARDS_SHA256.", nameof(args));
            var root = Path.GetFullPath(args[0]);
            var guardBytes = File.ReadAllBytes(Path.GetFullPath(args[1]));
            Require(string.Equals(Hash(guardBytes), args[2], StringComparison.OrdinalIgnoreCase), "Input guard JSON differs from its independently reviewed SHA256.");
            using var guards = JsonDocument.Parse(guardBytes);
            var inputs = CaptureInputs(root, guards.RootElement.GetProperty("inputs"));
            var projects = Closure(inputs);
            VerifyInventory(root, projects, inputs);
            var overlays = VerifyOverlays(root, inputs, guards.RootElement.GetProperty("overlays"));
            var output = Compose(inputs, overlays);
            var target = OwnedPath(root, OutputContainer);
            Require(!Directory.Exists(target) && !File.Exists(target), "The baseline output container must be absent; no old source/logs/binaries may be reused or overwritten.");
            Publish(target, output, projects, guards.RootElement.GetProperty("baselineLabel").GetString()!, Hash(guardBytes), overlays);
            Console.WriteLine(JsonSerializer.Serialize(new { source = Path.Combine(target, "source"), manifest = Path.Combine(target, "source-manifest.json"), files = output.Count, guardedInputs = inputs.Count }));
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }

    /// <summary>Captures every exact reviewed byte before any filesystem write, avoiding copy-time input substitution.</summary>
    private static Dictionary<string, CapturedInput> CaptureInputs(string root, JsonElement guards)
    {
        var result = new Dictionary<string, CapturedInput>(StringComparer.Ordinal);
        foreach (var guard in guards.EnumerateArray())
        {
            var relative = guard.GetProperty("path").GetString() ?? throw new InvalidDataException("A guard has no path.");
            var path = OwnedPath(root, relative);
            Require((File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0, $"Symbolic/link input is outside this snapshot policy: {relative}");
            var bytes = File.ReadAllBytes(path);
            var expected = guard.GetProperty("sha256").GetString();
            Require(bytes.LongLength == guard.GetProperty("bytes").GetInt64() && Hash(bytes) == expected, $"Reviewed source input changed: {relative}");
            var kind = guard.GetProperty("kind").GetString() ?? throw new InvalidDataException("A guard has no kind.");
            Require(result.TryAdd(relative, new(bytes, kind)), $"Duplicate input guard: {relative}");
        }

        return result;
    }

    /// <summary>Walks genuine literal project references from actual captured project XML, including conditional edges conservatively.</summary>
    private static SortedSet<string> Closure(Dictionary<string, CapturedInput> inputs)
    {
        var projects = new SortedSet<string>(StringComparer.Ordinal);
        var pending = new Queue<string>();
        pending.Enqueue(RootProject);
        while (pending.TryDequeue(out var project))
        {
            if (!projects.Add(project)) continue;
            Require(project.StartsWith("src/RPF.", StringComparison.Ordinal), $"Unowned project reference: {project}");
            Require(inputs.TryGetValue(project, out var input) && input.Kind == "owned-project-source", $"Project XML was not reviewed: {project}");
            using var stream = new MemoryStream(input!.Bytes, writable: false);
            var xml = XDocument.Load(stream);
            foreach (var element in xml.Descendants())
            {
                if (element.Name.LocalName != "ProjectReference") continue;
                var include = element.Attribute("Include")?.Value ?? throw new InvalidDataException($"Missing project Include in {project}.");
                Require(!include.Contains('$', StringComparison.Ordinal) && !include.Contains('*', StringComparison.Ordinal) && !include.Contains(';', StringComparison.Ordinal), "Dynamic/wildcard project references require a new explicitly reviewed snapshot policy.");
                var full = Path.GetFullPath(include, Path.Combine(Path.GetPathRoot(Environment.CurrentDirectory)!, "snapshot", Path.GetDirectoryName(project)!));
                var relative = Path.GetRelativePath(Path.Combine(Path.GetPathRoot(Environment.CurrentDirectory)!, "snapshot"), full).Replace(Path.DirectorySeparatorChar, '/');
                Require(!relative.StartsWith("../", StringComparison.Ordinal), "Project reference escapes the reviewed source root.");
                pending.Enqueue(relative);
            }
        }

        string[] expected = ["src/RPF.Core/RPF.Core.csproj", "src/RPF.PresentationCore/RPF.PresentationCore.csproj", RootProject, "src/RPF.System.Xaml/RPF.System.Xaml.csproj", "src/RPF.WindowsBase/RPF.WindowsBase.csproj"];
        Require(projects.SetEquals(expected), "Actual project closure differs from the reviewed five-project framework baseline; refresh/review guards rather than expand silently.");
        return projects;
    }

    /// <summary>Rejects new unreviewed files as well as removed/changed files in each actual source directory.</summary>
    private static void VerifyInventory(string root, SortedSet<string> projects, Dictionary<string, CapturedInput> inputs)
    {
        var actual = new HashSet<string>(StringComparer.Ordinal);
        foreach (var project in projects)
        {
            var directory = OwnedPath(root, Path.GetDirectoryName(project)!.Replace(Path.DirectorySeparatorChar, '/'));
            Inventory(root, directory, actual);
        }

        var expected = new HashSet<string>(StringComparer.Ordinal);
        foreach (var input in inputs)
        {
            if (input.Value.Kind == "owned-project-source") _ = expected.Add(input.Key);
        }

        Require(actual.SetEquals(expected), "Owned source inventory changed; additions/removals require a fresh reviewed guard plan.");
    }

    /// <summary>Enumerates source only, excluding build outputs and external/generated tree roots.</summary>
    private static void Inventory(string root, string directory, HashSet<string> files)
    {
        foreach (var path in Directory.EnumerateFileSystemEntries(directory))
        {
            var attributes = File.GetAttributes(path);
            Require((attributes & FileAttributes.ReparsePoint) == 0, $"A source-tree link requires explicit review: {path}");
            if ((attributes & FileAttributes.Directory) != 0)
            {
                if (!ExcludedDirectory(Path.GetFileName(path))) Inventory(root, path, files);
            }
            else
            {
                _ = files.Add(Path.GetRelativePath(root, path).Replace(Path.DirectorySeparatorChar, '/'));
            }
        }
    }

    private static bool ExcludedDirectory(string name) => name.Equals("bin", StringComparison.OrdinalIgnoreCase) || name.Equals("obj", StringComparison.OrdinalIgnoreCase) ||
        name.Equals("artifacts", StringComparison.OrdinalIgnoreCase) || name.Equals("targets", StringComparison.OrdinalIgnoreCase) || name.Equals(".git", StringComparison.OrdinalIgnoreCase);

    /// <summary>Checks exactly the six explicit contracts against their own original/proposed manifest and actual published baseline.</summary>
    private static List<Overlay> VerifyOverlays(string root, Dictionary<string, CapturedInput> inputs, JsonElement requested)
    {
        Require(inputs.TryGetValue(ExplicitManifest, out var manifestInput), "The exact explicit-contract manifest was not reviewed.");
        using var manifest = JsonDocument.Parse(manifestInput!.Bytes);
        var records = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var record in manifest.RootElement.GetProperty("files").EnumerateArray()) records.Add(record.GetProperty("path").GetString()!, record);
        var result = new List<Overlay>();
        var unique = new HashSet<string>(StringComparer.Ordinal);
        foreach (var request in requested.EnumerateArray())
        {
            var target = request.GetProperty("path").GetString()!;
            var proposed = request.GetProperty("proposedInput").GetString()!;
            Require(unique.Add(target), "Duplicate explicit overlay.");
            Require(records.TryGetValue(target, out var record), "Unknown explicit overlay.");
            Require(target.StartsWith("src/", StringComparison.Ordinal), "Only the six explicit production sources may be overlaid; no tests/docs/browser/native/mobile sources.");
            _ = OwnedPath(root, target);
            Require(inputs.TryGetValue(proposed, out var input) && input.Kind == "explicit-overlay", $"Proposed explicit source was not reviewed: {proposed}");
            var before = record.GetProperty("originalSha256");
            var originalHash = before.ValueKind == JsonValueKind.Null ? null : before.GetString();
            Require(Hash(input!.Bytes) == record.GetProperty("proposedSha256").GetString(), $"Explicit manifest/proposed bytes mismatch: {target}");
            if (originalHash is null)
            {
                Require(!File.Exists(OwnedPath(root, target)), $"An additive explicit contract already exists in the live baseline: {target}");
            }
            else
            {
                Require(inputs.TryGetValue(target, out var original) && Hash(original.Bytes) == originalHash, $"Explicit overlay's original does not match the guarded published baseline: {target}");
            }

            result.Add(new(target, proposed, originalHash, Hash(input.Bytes), input.Bytes));
        }

        Require(result.Count == 6, "Exactly six explicit production sources are required.");
        return result;
    }

    /// <summary>Retains whole approved owned source and strict build inputs, applying only the six explicit overlays.</summary>
    private static SortedDictionary<string, byte[]> Compose(Dictionary<string, CapturedInput> inputs, List<Overlay> overlays)
    {
        var output = new SortedDictionary<string, byte[]>(StringComparer.Ordinal);
        foreach (var input in inputs)
        {
            if (input.Value.Kind is "owned-project-source" or "build-support") output.Add(input.Key, input.Value.Bytes);
        }

        foreach (var overlay in overlays) output[overlay.Path] = overlay.Bytes;
        return output;
    }

    /// <summary>Publishes a fresh source-only container atomically after every input/inventory/overlay guard has passed.</summary>
    private static void Publish(string target, SortedDictionary<string, byte[]> output, SortedSet<string> projects, string label, string guardHash, List<Overlay> overlays)
    {
        var staging = $"{target}.pending-{Guid.NewGuid():N}";
        _ = Directory.CreateDirectory(Path.Combine(staging, "source"));
        foreach (var file in output)
        {
            var path = OwnedPath(Path.Combine(staging, "source"), file.Key);
            _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, file.Value);
        }

        var files = new List<object>();
        long bytes = 0;
        foreach (var file in output)
        {
            bytes = checked(bytes + file.Value.LongLength);
            files.Add(new { path = file.Key, sha256 = Hash(file.Value), bytes = file.Value.LongLength });
        }

        var overlayRecords = new List<object>();
        foreach (var overlay in overlays) overlayRecords.Add(new { path = overlay.Path, proposedInput = overlay.ProposedInput, originalSha256 = overlay.OriginalSha256, proposedSha256 = overlay.ProposedSha256 });
        var manifest = new { baselineLabel = label, generatedUtc = DateTimeOffset.UtcNow, reviewedInputGuardsSha256 = guardHash, projects, count = files.Count, bytes, files, overlays = overlayRecords,
            scope = "Exact owned published live source plus six explicit contracts. No copied binaries/generated outputs/tests/browser/native/mobile/signing systems. Snapshot only; no build or measurement performed by this builder." };
        File.WriteAllText(Path.Combine(staging, "source-manifest.json"), JsonSerializer.Serialize(manifest, ReceiptOptions));
        Directory.Move(staging, target);
    }

    /// <summary>Rejects absolute or escaping relative paths; all byte operations remain under the designated owner root.</summary>
    private static string OwnedPath(string root, string relative)
    {
        Require(!Path.IsPathRooted(relative), "Guarded paths must be relative to their owner root.");
        var owner = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        var path = Path.GetFullPath(relative, owner);
        var owned = Path.GetRelativePath(owner, path);
        Require(owned != ".." && !owned.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal) && !Path.IsPathRooted(owned), "Guarded path escapes its owner root.");
        return path;
    }

    private static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }

    private sealed record CapturedInput(byte[] Bytes, string Kind);
    private sealed record Overlay(string Path, string ProposedInput, string? OriginalSha256, string ProposedSha256, byte[] Bytes);
}

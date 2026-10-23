// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.BuildTools;

/// <summary>Validates first-party adapter artifacts independently of the external Servo engine.</summary>
public static class ServoAdapterProvenance
{
    /// <summary>The bounded source input size.</summary>
    private const int MaximumSourceBytes = 4 * 1024 * 1024;

    /// <summary>The maximum number of crate entries.</summary>
    private const int MaximumEntries = 1024;

    /// <summary>The largest accepted manifest.</summary>
    private const int MaximumManifestBytes = 16 * 1024;

    /// <summary>The maximum manifest nesting.</summary>
    private const int MaximumManifestDepth = 8;

    /// <summary>The required manifest field count.</summary>
    private const int ManifestPropertyCount = 5;

    /// <summary>The library filename field.</summary>
    private const string NameProperty = "name";

    /// <summary>The strict source decoder.</summary>
    private static readonly UTF8Encoding SourceEncoding = new(false, true);

    /// <summary>Gets the adapter manifest filename.</summary>
    public static string ManifestName => "servo-adapter-manifest.json";

    /// <summary>Returns the adapter library name for a desktop RID.</summary>
    /// <param name="rid">The target RID.</param>
    /// <returns>The adapter filename.</returns>
    public static string LibraryName(string rid) => rid switch
    {
        "win-x64" or "win-arm64" => "rpf_servo.dll",
        "linux-x64" or "linux-arm64" => "librpf_servo.so",
        "osx-x64" or "osx-arm64" => "librpf_servo.dylib",
        _ => throw new ArgumentException($"Unsupported adapter RID: {rid}", nameof(rid))
    };

    /// <summary>Fingerprints bounded adapter and Native AOT build inputs, excluding generated outputs.</summary>
    /// <param name="repository">The repository root.</param>
    /// <returns>The normalized source digest.</returns>
    public static string ComputeSourceFingerprint(string repository)
    {
        ArgumentException.ThrowIfNullOrEmpty(repository);
        var root = Path.GetFullPath(repository);
        var files = SourceFiles(root);
        files.Sort(StringComparer.Ordinal);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        NativeAssetProvenance.AppendField(hash, "RPF Servo adapter source fingerprint v1"u8);
        foreach (var relative in files)
        {
            var path = Path.Combine(root, relative);
            NativeAssetProvenance.EnsureNoLinks(root, path);
            var text = SourceEncoding.GetString(NativeAssetProvenance.ReadBounded(path, MaximumSourceBytes))
                .Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
            NativeAssetProvenance.AppendField(hash, SourceEncoding.GetBytes(relative));
            NativeAssetProvenance.AppendField(hash, SourceEncoding.GetBytes(text));
        }

        return Convert.ToHexString(hash.GetHashAndReset());
    }

    /// <summary>Records an adapter build only if compilation inputs remain unchanged.</summary>
    /// <param name="repository">The repository root.</param>
    /// <param name="directory">The artifact directory.</param>
    /// <param name="rid">The target RID.</param>
    /// <param name="expectedSourceFingerprint">The digest captured before compilation.</param>
    public static void WriteManifest(string repository, string directory, string rid, string expectedSourceFingerprint)
    {
        ArgumentException.ThrowIfNullOrEmpty(directory);
        ArgumentException.ThrowIfNullOrEmpty(expectedSourceFingerprint);
        var fingerprint = ComputeSourceFingerprint(repository);
        if (!NativeAssetProvenance.MatchesDigest(fingerprint, expectedSourceFingerprint))
        {
            throw new InvalidDataException("Adapter source changed during compilation; rebuild before recording provenance.");
        }

        var name = LibraryName(rid);
        NativeBinaryHeader.Validate(Path.Combine(directory, name), rid);
        var digest = NativeAssetProvenance.BinaryDigest(directory, name);
        if (!NativeAssetProvenance.MatchesDigest(fingerprint, ComputeSourceFingerprint(repository)))
        {
            throw new InvalidDataException("Adapter source changed while recording provenance.");
        }

        NativeAssetProvenance.EnsureNoLinks(directory, directory);
        var temporary = Path.Combine(directory, $"{ManifestName}.{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var writer = new Utf8JsonWriter(stream))
            {
                writer.WriteStartObject();
                writer.WriteNumber("schemaVersion", 1);
                writer.WriteString(nameof(rid), rid);
                writer.WriteString("sourceSha256", fingerprint);
                writer.WriteString(NameProperty, name);
                writer.WriteString("sha256", digest);
                writer.WriteEndObject();
            }

            File.Move(temporary, Path.Combine(directory, ManifestName), overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    /// <summary>Rejects missing, stale, tampered, or wrong-architecture adapter artifacts.</summary>
    /// <param name="directory">The artifact directory.</param>
    /// <param name="rid">The expected RID.</param>
    /// <param name="sourceFingerprint">The current source digest.</param>
    public static void Validate(string directory, string rid, string sourceFingerprint)
    {
        ArgumentException.ThrowIfNullOrEmpty(directory);
        ArgumentException.ThrowIfNullOrEmpty(sourceFingerprint);
        var name = LibraryName(rid);
        var manifest = Path.Combine(directory, ManifestName);
        if (!File.Exists(manifest))
        {
            throw new InvalidDataException($"Adapter provenance manifest is missing: {manifest}");
        }

        NativeAssetProvenance.EnsureNoLinks(directory, manifest);
        try
        {
            using var document = JsonDocument.Parse(NativeAssetProvenance.ReadBounded(manifest, MaximumManifestBytes), new JsonDocumentOptions { MaxDepth = MaximumManifestDepth });
            ValidateManifest(document.RootElement, directory, rid, name, sourceFingerprint);
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException or KeyNotFoundException or FormatException or OverflowException)
        {
            throw new InvalidDataException($"Invalid adapter provenance manifest: {manifest}", error);
        }

        NativeBinaryHeader.Validate(Path.Combine(directory, name), rid);
    }

    /// <summary>Copies a validated adapter into isolated package inputs and validates the copy.</summary>
    /// <param name="source">The artifact directory.</param>
    /// <param name="destination">A new snapshot directory.</param>
    /// <param name="rid">The expected RID.</param>
    /// <param name="sourceFingerprint">The current source digest.</param>
    public static void Snapshot(string source, string destination, string rid, string sourceFingerprint)
    {
        ArgumentException.ThrowIfNullOrEmpty(destination);
        Validate(source, rid, sourceFingerprint);
        if (Directory.Exists(destination))
        {
            throw new InvalidDataException($"Adapter snapshot directory already exists: {destination}");
        }

        _ = Directory.CreateDirectory(destination);
        var name = LibraryName(rid);
        File.Copy(Path.Combine(source, name), Path.Combine(destination, name));
        File.Copy(Path.Combine(source, ManifestName), Path.Combine(destination, ManifestName));
        Validate(destination, rid, sourceFingerprint);
    }

    /// <summary>Collects bounded adapter and repository build inputs.</summary>
    /// <param name="root">The repository root.</param>
    /// <returns>The normalized relative paths.</returns>
    private static List<string> SourceFiles(string root)
    {
        var crate = Path.Combine(root, "native", "rpf-servo");
        foreach (var required in new[] { "Rpf.Servo.csproj", "src/Adapter.cs" })
        {
            if (!File.Exists(Path.Combine(crate, required)))
            {
                throw new InvalidDataException($"Adapter source input is missing: {required}");
            }
        }

        var files = new List<string>();
        foreach (var required in new[] { "Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props", "global.json" })
        {
            if (!File.Exists(Path.Combine(root, required)))
            {
                throw new InvalidDataException($"Adapter build input is missing: {required}");
            }

            files.Add(required);
        }

        var pending = new Stack<string>();
        pending.Push(crate);
        var entries = 0;
        while (pending.Count > 0)
        {
            var current = pending.Pop();
            NativeAssetProvenance.EnsureNoLinks(root, current);
            entries = AddSourceEntries(root, current, pending, files, entries);
        }

        return files;
    }

    /// <summary>Collects one directory without following links or build outputs.</summary>
    /// <param name="root">The repository root.</param>
    /// <param name="directory">The directory to inspect.</param>
    /// <param name="pending">The remaining directories.</param>
    /// <param name="files">The source paths.</param>
    /// <param name="entries">The inspected entry count.</param>
    /// <returns>The updated entry count.</returns>
    private static int AddSourceEntries(string root, string directory, Stack<string> pending, List<string> files, int entries)
    {
        foreach (var path in Directory.EnumerateFileSystemEntries(directory))
        {
            entries++;
            if (entries > MaximumEntries)
            {
                throw new InvalidDataException("Adapter source tree exceeds the provenance entry limit.");
            }

            NativeAssetProvenance.EnsureNoLinks(root, path);
            if (!Directory.Exists(path))
            {
                files.Add(Path.GetRelativePath(root, path).Replace('\\', '/'));
                continue;
            }

            if (Path.GetFileName(path) is not ("target" or "bin" or "obj" or "artifacts" or ".git"))
            {
                pending.Push(path);
            }
        }

        return entries;
    }

    /// <summary>Checks the manifest identity and artifact digest.</summary>
    /// <param name="value">The parsed manifest.</param>
    /// <param name="directory">The artifact directory.</param>
    /// <param name="rid">The expected target.</param>
    /// <param name="name">The expected filename.</param>
    /// <param name="sourceFingerprint">The current source digest.</param>
    private static void ValidateManifest(JsonElement value, string directory, string rid, string name, string sourceFingerprint)
    {
        if (value.ValueKind == JsonValueKind.Object && NativeAssetProvenance.PropertyCount(value) == ManifestPropertyCount &&
            value.GetProperty("schemaVersion").GetInt32() == 1 &&
            string.Equals(value.GetProperty(nameof(rid)).GetString(), rid, StringComparison.Ordinal) &&
            string.Equals(value.GetProperty(NameProperty).GetString(), name, StringComparison.Ordinal) &&
            NativeAssetProvenance.MatchesDigest(value.GetProperty("sourceSha256").GetString(), sourceFingerprint) &&
            NativeAssetProvenance.MatchesDigest(value.GetProperty("sha256").GetString(), NativeAssetProvenance.BinaryDigest(directory, name)))
        {
            return;
        }

        throw new InvalidDataException($"Adapter provenance does not match current source, binary, and RID: {directory}");
    }
}

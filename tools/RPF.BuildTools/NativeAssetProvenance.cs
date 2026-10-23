// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.BuildTools;

/// <summary>Records and checks native source and binary digests.</summary>
public static class NativeAssetProvenance
{
    /// <summary>The supported manifest schema version.</summary>
    private const int SchemaVersion = 1;

    /// <summary>The largest accepted manifest in bytes.</summary>
    private const int MaximumManifestBytes = 16 * 1024;

    /// <summary>The largest accepted source file in bytes.</summary>
    private const int MaximumSourceBytes = 4 * 1024 * 1024;

    /// <summary>The largest accepted binary in bytes.</summary>
    private const long MaximumBinaryBytes = 512L * 1024 * 1024;

    /// <summary>The largest accepted source tree entry count.</summary>
    private const int MaximumSourceEntries = 1024;

    /// <summary>The manifest source digest property.</summary>
    private const string SourceDigestProperty = "sourceSha256";

    /// <summary>The binary digest property.</summary>
    private const string DigestProperty = "sha256";

    /// <summary>The binary filename property.</summary>
    private const string NameProperty = "name";

    /// <summary>The number of hexadecimal characters in a SHA256 digest.</summary>
    private const int HashLength = 64;

    /// <summary>The strict UTF-8 source decoder.</summary>
    private static readonly UTF8Encoding SourceEncoding = new(false, true);

    /// <summary>Gets the native artifact manifest filename.</summary>
    public static string ManifestName => "native-manifest.json";

    /// <summary>Computes a normalized fingerprint of production native library sources and build configuration.</summary>
    /// <param name="repository">The repository directory.</param>
    /// <returns>The SHA256 fingerprint.</returns>
    public static string ComputeSourceFingerprint(string repository)
    {
        ArgumentException.ThrowIfNullOrEmpty(repository);
        var root = Path.GetFullPath(repository);
        var files = SourceFiles(root);
        files.Sort(StringComparer.Ordinal);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        AppendField(hash, "RPF native source fingerprint v1"u8);
        foreach (var relative in files)
        {
            var path = Path.Combine(root, relative);
            EnsureNoLinks(root, path);
            var text = SourceEncoding.GetString(ReadBounded(path, MaximumSourceBytes))
                .Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
            AppendField(hash, SourceEncoding.GetBytes(relative));
            AppendField(hash, SourceEncoding.GetBytes(text));
        }

        return Convert.ToHexString(hash.GetHashAndReset());
    }

    /// <summary>Writes provenance for the two production libraries.</summary>
    /// <param name="repository">The repository directory.</param>
    /// <param name="directory">The native artifact directory.</param>
    /// <param name="rid">The target runtime identifier.</param>
    public static void WriteManifest(string repository, string directory, string rid) =>
        WriteManifest(repository, directory, rid, ComputeSourceFingerprint(repository));

    /// <summary>Writes provenance if source inputs still match their pre-build fingerprint.</summary>
    /// <param name="repository">The repository directory.</param>
    /// <param name="directory">The native artifact directory.</param>
    /// <param name="rid">The target runtime identifier.</param>
    /// <param name="expectedSourceFingerprint">The source fingerprint captured before compilation.</param>
    public static void WriteManifest(string repository, string directory, string rid, string expectedSourceFingerprint)
    {
        ArgumentException.ThrowIfNullOrEmpty(repository);
        ArgumentException.ThrowIfNullOrEmpty(directory);
        ArgumentException.ThrowIfNullOrEmpty(rid);
        ArgumentException.ThrowIfNullOrEmpty(expectedSourceFingerprint);
        var fingerprint = ComputeSourceFingerprint(repository);
        if (!MatchesDigest(fingerprint, expectedSourceFingerprint))
        {
            throw new InvalidDataException("Native source changed during compilation; rebuild before writing provenance.");
        }

        var libraries = LibraryNames(rid);
        var digests = new string[libraries.Length];
        for (var index = 0; index < libraries.Length; index++)
        {
            digests[index] = BinaryDigest(directory, libraries[index]);
        }

        if (!MatchesDigest(fingerprint, ComputeSourceFingerprint(repository)))
        {
            throw new InvalidDataException("Native source changed while writing provenance; rebuild the native libraries.");
        }

        var manifest = Path.Combine(directory, ManifestName);
        var temporary = Path.Combine(directory, $"{ManifestName}.{Guid.NewGuid():N}.tmp");
        EnsureNoLinks(directory, directory);
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var writer = new Utf8JsonWriter(stream))
            {
                writer.WriteStartObject();
                writer.WriteNumber("schemaVersion", SchemaVersion);
                writer.WriteString(nameof(rid), rid);
                writer.WriteString(SourceDigestProperty, fingerprint);
                writer.WriteStartArray("files");
                for (var index = 0; index < libraries.Length; index++)
                {
                    writer.WriteStartObject();
                    writer.WriteString(NameProperty, libraries[index]);
                    writer.WriteString(DigestProperty, digests[index]);
                    writer.WriteEndObject();
                }

                writer.WriteEndArray();
                writer.WriteEndObject();
            }

            File.Move(temporary, manifest, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    /// <summary>Rejects missing, stale or inconsistent native provenance.</summary>
    /// <param name="directory">The native artifact directory.</param>
    /// <param name="rid">The expected runtime identifier.</param>
    /// <param name="sourceFingerprint">The expected source fingerprint.</param>
    public static void Validate(string directory, string rid, string sourceFingerprint)
    {
        ArgumentException.ThrowIfNullOrEmpty(directory);
        ArgumentException.ThrowIfNullOrEmpty(rid);
        ArgumentNullException.ThrowIfNull(sourceFingerprint);
        var libraries = LibraryNames(rid);
        var manifest = Path.Combine(directory, ManifestName);
        if (!File.Exists(manifest))
        {
            throw new InvalidDataException($"Native provenance manifest is missing: {manifest}");
        }

        EnsureNoLinks(directory, manifest);
        try
        {
            const int MaximumJsonDepth = 8;
            using var document = JsonDocument.Parse(ReadBounded(manifest, MaximumManifestBytes), new JsonDocumentOptions { MaxDepth = MaximumJsonDepth });
            var root = document.RootElement;
            ValidateManifestRoot(root, rid, sourceFingerprint, directory);
            ValidateFiles(root.GetProperty("files"), directory, libraries);
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException or KeyNotFoundException or FormatException or OverflowException)
        {
            throw new InvalidDataException($"Invalid native provenance manifest: {manifest}", error);
        }
    }

    /// <summary>Selects a complete valid artifact set from downloaded or local assets.</summary>
    /// <param name="downloadedDirectory">The downloaded artifact directory.</param>
    /// <param name="localDirectory">The local artifact directory.</param>
    /// <param name="rid">The expected runtime identifier.</param>
    /// <param name="sourceFingerprint">The expected source fingerprint.</param>
    /// <returns>The first complete valid artifact directory.</returns>
    public static string SelectDirectory(string downloadedDirectory, string localDirectory, string rid, string sourceFingerprint) =>
        SelectDirectoryCore(downloadedDirectory, localDirectory, rid, sourceFingerprint, null);

    /// <summary>Selects a complete artifact set passing provenance and binary format checks.</summary>
    /// <param name="downloadedDirectory">The downloaded artifact directory.</param>
    /// <param name="localDirectory">The local artifact directory.</param>
    /// <param name="rid">The expected runtime identifier.</param>
    /// <param name="sourceFingerprint">The expected source fingerprint.</param>
    /// <param name="validateBinary">Additional binary format validation.</param>
    /// <returns>The first complete valid artifact directory.</returns>
    public static string SelectDirectory(string downloadedDirectory, string localDirectory, string rid, string sourceFingerprint, Action<string, string> validateBinary)
    {
        ArgumentNullException.ThrowIfNull(validateBinary);
        return SelectDirectoryCore(downloadedDirectory, localDirectory, rid, sourceFingerprint, validateBinary);
    }

    /// <summary>Appends a length-prefixed field to the source fingerprint.</summary>
    /// <param name="hash">The accumulating hash.</param>
    /// <param name="value">The canonical field bytes.</param>
    internal static void AppendField(IncrementalHash hash, ReadOnlySpan<byte> value)
    {
        Span<byte> length = stackalloc byte[sizeof(long)];
        BinaryPrimitives.WriteInt64LittleEndian(length, value.Length);
        hash.AppendData(length);
        hash.AppendData(value);
    }

    /// <summary>Hashes a bounded regular production binary.</summary>
    /// <param name="directory">The artifact directory.</param>
    /// <param name="name">The validated production filename.</param>
    /// <returns>The binary SHA256 digest.</returns>
    internal static string BinaryDigest(string directory, string name)
    {
        var path = Path.Combine(directory, name);
        if (!File.Exists(path))
        {
            throw new InvalidDataException($"Native production binary is missing: {path}");
        }

        EnsureNoLinks(directory, path);
        using var stream = File.OpenRead(path);
        if (stream.Length is <= 0 or > MaximumBinaryBytes)
        {
            throw new InvalidDataException($"Native binary has an invalid size: {path}");
        }

        return Convert.ToHexString(SHA256.HashData(stream));
    }

    /// <summary>Reads a size-bounded provenance input.</summary>
    /// <param name="path">The input path.</param>
    /// <param name="maximum">The maximum accepted byte count.</param>
    /// <returns>The input bytes.</returns>
    internal static byte[] ReadBounded(string path, int maximum)
    {
        using var stream = File.OpenRead(path);
        if (stream.Length > maximum)
        {
            throw new InvalidDataException($"Native provenance input exceeds the byte limit: {path}");
        }

        var bytes = new byte[(int)stream.Length];
        stream.ReadExactly(bytes);
        if (stream.ReadByte() >= 0)
        {
            throw new InvalidDataException($"Native provenance input changed while being read: {path}");
        }

        return bytes;
    }

    /// <summary>Rejects path escapes and symbolic links in provenance inputs.</summary>
    /// <param name="directory">The containing directory.</param>
    /// <param name="path">The input path.</param>
    internal static void EnsureNoLinks(string directory, string path)
    {
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
        var current = Path.GetFullPath(path);
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (!string.Equals(current, root, comparison) && !current.StartsWith(root + Path.DirectorySeparatorChar, comparison))
        {
            throw new InvalidDataException($"Native provenance input escapes its directory: {path}");
        }

        while (true)
        {
            if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
            {
                throw new InvalidDataException($"Native provenance input contains a symbolic link: {current}");
            }

            if (string.Equals(current, root, comparison))
            {
                return;
            }

            current = Path.GetDirectoryName(current) ?? throw new InvalidDataException($"Native provenance input has no containing directory: {path}");
        }
    }

    /// <summary>Counts unique JSON object properties.</summary>
    /// <param name="element">The JSON object.</param>
    /// <returns>The unique property count.</returns>
    internal static int PropertyCount(JsonElement element)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in element.EnumerateObject())
        {
            if (!names.Add(property.Name))
            {
                throw new InvalidDataException("Native provenance contains duplicate JSON properties.");
            }
        }

        return names.Count;
    }

    /// <summary>Compares canonical SHA256 digests in constant time.</summary>
    /// <param name="actual">The recorded or computed digest.</param>
    /// <param name="expected">The expected digest.</param>
    /// <returns>Whether both digests are valid and equal.</returns>
    internal static bool MatchesDigest(string? actual, string expected)
    {
        if (actual is null || !IsDigest(actual) || !IsDigest(expected))
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(Convert.FromHexString(actual), Convert.FromHexString(expected));
    }

    /// <summary>Checks manifest identity and source provenance.</summary>
    /// <param name="root">The manifest object.</param>
    /// <param name="rid">The expected RID.</param>
    /// <param name="sourceFingerprint">The expected source digest.</param>
    /// <param name="directory">The artifact directory.</param>
    private static void ValidateManifestRoot(JsonElement root, string rid, string sourceFingerprint, string directory)
    {
        const int ManifestPropertyCount = 4;
        if (root.ValueKind == JsonValueKind.Object && PropertyCount(root) == ManifestPropertyCount &&
            root.GetProperty("schemaVersion").GetInt32() == SchemaVersion &&
            string.Equals(root.GetProperty(nameof(rid)).GetString(), rid, StringComparison.Ordinal) &&
            MatchesDigest(root.GetProperty(SourceDigestProperty).GetString(), sourceFingerprint))
        {
            return;
        }

        throw new InvalidDataException($"Native provenance does not match the current source and RID: {directory}");
    }

    /// <summary>Checks the complete production library entries.</summary>
    /// <param name="files">The manifest file entries.</param>
    /// <param name="directory">The artifact directory.</param>
    /// <param name="libraries">The required production filenames.</param>
    private static void ValidateFiles(JsonElement files, string directory, string[] libraries)
    {
        if (files.ValueKind != JsonValueKind.Array || files.GetArrayLength() != libraries.Length)
        {
            throw new InvalidDataException($"Native provenance must contain both production libraries: {directory}");
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in files.EnumerateArray())
        {
            ValidateFile(file, directory, libraries, seen);
        }
    }

    /// <summary>Checks one production filename and digest.</summary>
    /// <param name="file">The manifest file entry.</param>
    /// <param name="directory">The artifact directory.</param>
    /// <param name="libraries">The required production filenames.</param>
    /// <param name="seen">The filenames already validated.</param>
    private static void ValidateFile(JsonElement file, string directory, string[] libraries, HashSet<string> seen)
    {
        const int BinaryPropertyCount = 2;
        if (file.ValueKind != JsonValueKind.Object || PropertyCount(file) != BinaryPropertyCount)
        {
            throw new InvalidDataException($"Invalid native provenance file entry: {directory}");
        }

        var name = file.GetProperty(NameProperty).GetString();
        var digest = file.GetProperty(DigestProperty).GetString();
        if (name is null || Array.IndexOf(libraries, name) < 0 || !seen.Add(name) || digest is null)
        {
            throw new InvalidDataException($"Native provenance contains an invalid production filename or digest: {directory}");
        }

        if (MatchesDigest(BinaryDigest(directory, name), digest))
        {
            return;
        }

        throw new InvalidDataException($"Native binary digest does not match provenance: {Path.Combine(directory, name)}");
    }

    /// <summary>Checks candidates without combining files from different directories.</summary>
    /// <param name="downloadedDirectory">The downloaded directory.</param>
    /// <param name="localDirectory">The local directory.</param>
    /// <param name="rid">The expected RID.</param>
    /// <param name="sourceFingerprint">The expected source digest.</param>
    /// <param name="validateBinary">The optional binary format check.</param>
    /// <returns>The selected directory.</returns>
    private static string SelectDirectoryCore(string downloadedDirectory, string localDirectory, string rid, string sourceFingerprint, Action<string, string>? validateBinary)
    {
        ArgumentException.ThrowIfNullOrEmpty(downloadedDirectory);
        ArgumentException.ThrowIfNullOrEmpty(localDirectory);
        var errors = new List<string>();
        foreach (var directory in new[] { downloadedDirectory, localDirectory })
        {
            try
            {
                ValidateCandidate(directory, rid, sourceFingerprint, validateBinary);

                return Path.GetFullPath(directory);
            }
            catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException)
            {
                errors.Add(error.Message);
            }
        }

        throw new InvalidDataException($"No complete valid native artifact set for {rid}. {string.Join(" ", errors)}");
    }

    /// <summary>Checks complete provenance before additional format validation.</summary>
    /// <param name="directory">The artifact directory.</param>
    /// <param name="rid">The expected RID.</param>
    /// <param name="sourceFingerprint">The expected source digest.</param>
    /// <param name="validateBinary">The optional binary format check.</param>
    private static void ValidateCandidate(string directory, string rid, string sourceFingerprint, Action<string, string>? validateBinary)
    {
        Validate(directory, rid, sourceFingerprint);
        if (validateBinary is null)
        {
            return;
        }

        foreach (var name in LibraryNames(rid))
        {
            validateBinary(Path.Combine(directory, name), rid);
        }
    }

    /// <summary>Enumerates bounded source inputs using normalized relative paths.</summary>
    /// <param name="root">The repository directory.</param>
    /// <returns>The relative source paths.</returns>
    private static List<string> SourceFiles(string root)
    {
        var files = new List<string>();
        var entries = 0;
        foreach (var name in new[] { "Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props", "global.json", "native/rpf-native/Rpf.Native.csproj" })
        {
            if (!File.Exists(Path.Combine(root, name)))
            {
                throw new InvalidDataException($"Native source input is missing: {name}");
            }

            files.Add(name);
        }

        var geometrySource = Path.Combine(root, "native", "rpf-native", "src");
        if (!Directory.Exists(geometrySource))
        {
            throw new InvalidDataException($"Native source directory is missing: {geometrySource}");
        }

        entries = AddSourceTree(root, geometrySource, files, entries);
        foreach (var crate in new[] { "rpf-window" })
        {
            var directory = Path.Combine(root, "native", crate);
            foreach (var name in new[] { "Cargo.toml", "Cargo.lock" })
            {
                var path = Path.Combine(directory, name);
                if (!File.Exists(path))
                {
                    throw new InvalidDataException($"Native source input is missing: {path}");
                }

                files.Add(Path.GetRelativePath(root, path).Replace('\\', '/'));
            }

            var script = Path.Combine(directory, "build.rs");
            if (File.Exists(script))
            {
                files.Add(Path.GetRelativePath(root, script).Replace('\\', '/'));
            }

            var source = Path.Combine(directory, "src");
            if (!Directory.Exists(source))
            {
                throw new InvalidDataException($"Native source directory is missing: {source}");
            }

            entries = AddSourceTree(root, source, files, entries);
        }

        return files;
    }

    /// <summary>Adds a bounded crate source tree to the fingerprint inputs.</summary>
    /// <param name="root">The repository directory.</param>
    /// <param name="source">The crate source directory.</param>
    /// <param name="files">The collected relative paths.</param>
    /// <param name="entries">The source entries counted so far.</param>
    /// <returns>The cumulative source entry count.</returns>
    private static int AddSourceTree(string root, string source, List<string> files, int entries)
    {
        var pending = new Stack<string>();
        pending.Push(source);
        while (pending.Count > 0)
        {
            var current = pending.Pop();
            EnsureNoLinks(root, current);
            foreach (var path in Directory.EnumerateFileSystemEntries(current))
            {
                entries++;
                if (entries > MaximumSourceEntries)
                {
                    throw new InvalidDataException("Native source tree exceeds the provenance entry limit.");
                }

                EnsureNoLinks(root, path);
                if (Directory.Exists(path))
                {
                    pending.Push(path);
                }
                else
                {
                    files.Add(Path.GetRelativePath(root, path).Replace('\\', '/'));
                }
            }
        }

        return entries;
    }

    /// <summary>Selects the two production filenames for a supported RID.</summary>
    /// <param name="rid">The target runtime identifier.</param>
    /// <returns>The production filenames.</returns>
    private static string[] LibraryNames(string rid) => rid switch
    {
        "win-x64" or "win-arm64" => ["rpf_native.dll", "rpf_window.dll"],
        "linux-x64" or "linux-arm64" => ["librpf_native.so", "librpf_window.so"],
        "osx-x64" or "osx-arm64" => ["librpf_native.dylib", "librpf_window.dylib"],
        _ => throw new ArgumentException($"Unsupported native RID: {rid}", nameof(rid))
    };

    /// <summary>Checks the canonical uppercase SHA256 representation.</summary>
    /// <param name="digest">The digest text.</param>
    /// <returns>Whether the digest has the expected format.</returns>
    private static bool IsDigest(string? digest)
    {
        if (digest is not { Length: HashLength })
        {
            return false;
        }

        foreach (var character in digest)
        {
            if (character is not (>= '0' and <= '9') and not (>= 'A' and <= 'F'))
            {
                return false;
            }
        }

        return true;
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.BuildTools;

/// <summary>Shared digest and path-safety checks for native artifact provenance.</summary>
public static class NativeAssetProvenance
{
    /// <summary>The largest accepted binary in bytes.</summary>
    private const long MaximumBinaryBytes = 512L * 1024 * 1024;

    /// <summary>The number of hexadecimal characters in a SHA256 digest.</summary>
    private const int HashLength = 64;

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

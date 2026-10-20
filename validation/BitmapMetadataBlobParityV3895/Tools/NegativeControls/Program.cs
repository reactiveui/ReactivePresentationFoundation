// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
namespace BitmapMetadataBlob.NegativeControls;

/// <summary>Creates one deterministic BitmapMetadataBlob source mutation.</summary>
[SuppressMessage("StyleSharp", "SST1449", Justification = "The command-line mutator emits its retained receipt to standard output.")]
[SuppressMessage("Documentation", "SST1600", Justification = "The private exact-once helper is described by its deterministic mutation contract.")]
public static class Program
{
    /// <summary>The invalid command-line usage exit.</summary>
    private const int UsageErrorExitCode = 2;

    /// <summary>The direct constructor store anchor.</summary>
    private const string ConstructorStore = "_blob = blob;";

    /// <summary>The public clone expression anchor.</summary>
    private const string PublicClone = "public byte[] GetBlobValue() => (byte[])_blob.Clone();";

    /// <summary>The exact sealed mutation table.</summary>
    private static readonly Dictionary<string, Func<string, string>> Mutations =
        new(StringComparer.Ordinal)
        {
            ["sealed-type"] = static source => ReplaceOnce(source, "public class BitmapMetadataBlob", "public sealed class BitmapMetadataBlob"),
            ["renamed-parameter"] = static source => ReplaceOnce(source, "byte[] blob)", "byte[] value)")
                .Replace("<param name=\"blob\">", "<param name=\"value\">", StringComparison.Ordinal)
                .Replace(ConstructorStore, "_blob = value;", StringComparison.Ordinal),
            ["clone-on-input"] = static source => ReplaceOnce(source, ConstructorStore, "_blob = (byte[])blob.Clone();"),
            ["return-identity"] = static source => ReplaceOnce(source, PublicClone, "public byte[] GetBlobValue() => _blob;"),
            ["null-guard"] = static source => ReplaceOnce(
                source,
                ConstructorStore,
                "ArgumentNullException.ThrowIfNull(blob);\n        _blob = blob;"),
            ["null-as-empty"] = static source => ReplaceOnce(
                source,
                PublicClone,
                "public byte[] GetBlobValue() => _blob is null ? [] : (byte[])_blob.Clone();"),
            ["readonly-field"] = static source => ReplaceOnce(source, "private byte[] _blob;", "private readonly byte[] _blob;"),
            ["remove-internal-getter"] = static source => ReplaceOnce(
                source,
                "    /// <summary>Returns the exact stored array reference for trusted imaging internals.</summary>\n" +
                "    /// <returns>The stored byte array reference.</returns>\n" +
                "    internal byte[] InternalGetBlobValue() => _blob;\n",
                string.Empty),
            ["internal-clone"] = static source => ReplaceOnce(
                source,
                "internal byte[] InternalGetBlobValue() => _blob;",
                "internal byte[] InternalGetBlobValue() => (byte[])_blob.Clone();"),
            ["extra-public-member"] = static source => ReplaceOnce(
                source,
                "public class BitmapMetadataBlob\n{",
                "public class BitmapMetadataBlob\n{\n    /// <summary>Gets an unintended public length.</summary>\n" +
                "    public int Length => _blob.Length;"),
            ["virtual-getter"] = static source => ReplaceOnce(
                source,
                "public byte[] GetBlobValue()",
                "public virtual byte[] GetBlobValue()"),
            ["nullable-contract"] = static source => ReplaceOnce(
                source,
                "#nullable disable annotations",
                "#nullable enable annotations")
                .Replace("private byte[] _blob;", "private byte[]? _blob;", StringComparison.Ordinal)
                .Replace("public BitmapMetadataBlob(byte[] blob)", "public BitmapMetadataBlob(byte[]? blob)", StringComparison.Ordinal)
                .Replace(PublicClone, "public byte[] GetBlobValue() => (byte[])_blob!.Clone();", StringComparison.Ordinal)
                .Replace(
                    "internal byte[] InternalGetBlobValue() => _blob;",
                    "internal byte[]? InternalGetBlobValue() => _blob;",
                    StringComparison.Ordinal),
            ["renamed-field"] = static source => source.Replace("_blob", "_value", StringComparison.Ordinal),
            ["emitted-suppression"] = static source => $"#define CODE_ANALYSIS\n{source}",
        };

    /// <summary>Runs the source mutator.</summary>
    /// <param name="args">Source path, output path, and mutation name.</param>
    /// <returns>Zero on success or two for invalid command-line usage.</returns>
    public static int Main(string[] args)
    {
        if (args.Length != 3)
        {
            Console.Error.WriteLine("Usage: NegativeControls SOURCE OUTPUT MUTATION");
            return UsageErrorExitCode;
        }

        var source = File.ReadAllText(args[0]);
        var mutation = args[2];
        if (!Mutations.TryGetValue(mutation, out var transform))
        {
            throw new ArgumentException($"Unknown mutation: {mutation}", nameof(args));
        }

        var output = transform(source);

        File.WriteAllText(args[1], output);
        Console.WriteLine($"mutation={mutation}; output={Path.GetFullPath(args[1])}");
        return 0;
    }

    private static string ReplaceOnce(string source, string oldValue, string newValue)
    {
        var first = source.IndexOf(oldValue, StringComparison.Ordinal);
        if (first < 0 || source.IndexOf(oldValue, first + oldValue.Length, StringComparison.Ordinal) >= 0)
        {
            throw new InvalidOperationException($"Expected exactly one mutation anchor: {oldValue}");
        }

        return string.Concat(source.AsSpan(0, first), newValue, source.AsSpan(first + oldValue.Length));
    }
}

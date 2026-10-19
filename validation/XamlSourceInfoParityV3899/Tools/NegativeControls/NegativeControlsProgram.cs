// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace XamlSourceInfoParityV3899.Negatives;

/// <summary>Creates exact single-source mutations used by the metadata, IL, and behavior gates.</summary>
public static class NegativeControlsProgram
{
    /// <summary>The exit code used for an invalid command invocation.</summary>
    private const int InvalidArgumentsExitCode = 2;

    /// <summary>The complete mutation factory inventory.</summary>
    private static readonly Dictionary<string, Func<string, string>> MutationFactories =
        new(StringComparer.Ordinal)
        {
            ["sealed-type"] = static source =>
                ReplaceOnce(source, "public class XamlSourceInfo", "public sealed class XamlSourceInfo"),
            ["renamed-parameter"] = static source => ReplaceOnce(
                source,
                "Uri sourceUri, int lineNumber, int linePosition",
                "Uri uri, int lineNumber, int linePosition")
                .Replace("SourceUri = sourceUri;", "SourceUri = uri;", StringComparison.Ordinal),
            ["nullable-uri"] = static source =>
                ReplaceOnce(source, "#nullable disable annotations", "#nullable enable annotations")
                    .Replace("Uri sourceUri", "Uri? sourceUri", StringComparison.Ordinal)
                    .Replace("public Uri SourceUri", "public Uri? SourceUri", StringComparison.Ordinal),
            ["reject-null"] = static source => ReplaceOnce(
                source,
                "SourceUri = sourceUri;",
                "ArgumentNullException.ThrowIfNull(sourceUri);\n        SourceUri = sourceUri;"),
            ["clamp-integers"] = static source => ReplaceOnce(
                source,
                "LineNumber = lineNumber;",
                "LineNumber = Math.Max(0, lineNumber);"),
            ["swapped-integers"] = static source => ReplaceOnce(
                source,
                "LineNumber = lineNumber;\n        LinePosition = linePosition;",
                "LineNumber = linePosition;\n        LinePosition = lineNumber;"),
            ["explicit-uri-storage"] = static source => ReplaceOnce(
                source,
                "public Uri SourceUri { get; private set; }",
                "private Uri _sourceUri;\n\n    public Uri SourceUri { get => _sourceUri; private set => _sourceUri = value; }"),
            ["missing-private-setter"] = static source => ReplaceOnce(
                source,
                "public int LineNumber { get; private set; }",
                "public int LineNumber { get; }"),
            ["readonly-explicit-field"] = static source => ReplaceOnce(
                ReplaceOnce(
                    source,
                    "public int LinePosition { get; private set; }",
                    "private readonly int _linePosition;\n\n    public int LinePosition => _linePosition;"),
                "LinePosition = linePosition;",
                "_linePosition = linePosition;"),
            ["remove-debugger-display"] = static source => ReplaceOnce(
                source,
                "[DebuggerDisplay(\"{line={LineNumber}, offset={LinePosition}, uri={SourceUri}}\")]\n",
                string.Empty),
            ["changed-debugger-display"] = static source =>
                ReplaceOnce(source, "offset={LinePosition}", "position={LinePosition}"),
            ["extra-public-member"] = static source => ReplaceOnce(
                source,
                "public class XamlSourceInfo\n{",
                "public class XamlSourceInfo\n{\n    public int Extra => 1;"),
            ["emitted-suppression"] = static source => $"#define CODE_ANALYSIS\n{source}",
        };

    /// <summary>Writes one selected mutation to a new file.</summary>
    /// <param name="args">Canonical source, new output, and mutation name.</param>
    /// <returns>Zero on success, or two for invalid command syntax or mutation name.</returns>
    public static int Main(string[] args)
    {
        if (args.Length != 3)
        {
            return InvalidArgumentsExitCode;
        }

        var source = File.ReadAllText(args[0]);
        var output = CreateMutation(source, args[2]);
        if (output.Length == 0)
        {
            return InvalidArgumentsExitCode;
        }

        using var writer = new StreamWriter(
            new FileStream(args[1], FileMode.CreateNew, FileAccess.Write, FileShare.None));
        writer.Write(output);
        return 0;
    }

    /// <summary>Creates the named mutation from canonical source.</summary>
    /// <param name="source">The canonical source text.</param>
    /// <param name="mutation">The exact mutation name.</param>
    /// <returns>The mutated source, or an empty string for an unknown mutation.</returns>
    private static string CreateMutation(string source, string mutation)
    {
        return MutationFactories.TryGetValue(mutation, out var factory)
            ? factory(source)
            : string.Empty;
    }

    /// <summary>Replaces exactly one ordinal source anchor.</summary>
    /// <param name="source">The source text.</param>
    /// <param name="oldValue">The unique anchor.</param>
    /// <param name="newValue">The replacement text.</param>
    /// <returns>The mutated source text.</returns>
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

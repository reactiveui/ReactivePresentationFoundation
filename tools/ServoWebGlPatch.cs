// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Tools;

/// <summary>Applies the reviewed WebGL framebuffer unified diff to the pinned Servo checkout.</summary>
internal static class ServoWebGlPatch
{
    /// <summary>The reviewed unified diff in the repository's Servo module directory.</summary>
    internal const string PatchFile = "engine-webgl.patch";

    /// <summary>The prefix of a file header naming the original path.</summary>
    private const string OriginalPrefix = "--- a/";

    /// <summary>The prefix of a hunk header.</summary>
    private const string HunkPrefix = "@@ -";

    /// <summary>The binding generator configuration.</summary>
    private const string BindingConfiguration = "components/script_bindings/codegen/Bindings.conf";

    /// <summary>Makes script framebuffers weakly referenceable so shared attachments can be refreshed.</summary>
    /// <param name="relativePath">The checkout-relative source path.</param>
    /// <param name="text">The composed source text.</param>
    /// <returns>The transformed source.</returns>
    internal static string TransformBindings(string relativePath, string text)
    {
        const string Anchor = "'WebGLRenderingContext': {";
        if (!string.Equals(relativePath.Replace('\\', '/'), BindingConfiguration, StringComparison.Ordinal))
        {
            return text;
        }

        var index = text.IndexOf(Anchor, StringComparison.Ordinal);
        if (index < 0 || text.IndexOf(Anchor, index + Anchor.Length, StringComparison.Ordinal) >= 0)
        {
            throw new InvalidDataException($"The WebGL binding anchor is missing or duplicated: {Anchor}");
        }

        return text.Insert(index, "'WebGLFramebuffer': {\n    'weakReferenceable': True,\n},\n\n");
    }

    /// <summary>Splits a unified diff into the files it changes.</summary>
    /// <param name="patch">The unified diff text.</param>
    /// <returns>The checkout-relative paths and their diff lines.</returns>
    internal static List<(string Path, List<string> Lines)> Split(string patch)
    {
        var sections = new List<(string Path, List<string> Lines)>();
        List<string>? current = null;
        var parts = patch.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var count = parts.Length > 0 && parts[^1].Length == 0 ? parts.Length - 1 : parts.Length;
        for (var i = 0; i < count; i++)
        {
            var line = parts[i];
            if (line.StartsWith(OriginalPrefix, StringComparison.Ordinal))
            {
                current = [];
                sections.Add((line[OriginalPrefix.Length..], current));
            }
            else if (current is not null && !line.StartsWith("+++ b/", StringComparison.Ordinal))
            {
                current.Add(line);
            }
        }

        return sections;
    }

    /// <summary>Applies every hunk of one file exactly where its context is expected.</summary>
    /// <param name="path">The checkout-relative path, used in failure messages.</param>
    /// <param name="text">The pinned source text.</param>
    /// <param name="section">The diff lines for the file.</param>
    /// <returns>The changed source text.</returns>
    internal static string Apply(string path, string text, List<string> section)
    {
        var lines = new List<string>(text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'));
        var delta = 0;
        var index = 0;
        while (index < section.Count)
        {
            if (!section[index].StartsWith(HunkPrefix, StringComparison.Ordinal))
            {
                index++;
                continue;
            }

            var start = ParseStart(section[index]);
            var oldLines = new List<string>();
            var newLines = new List<string>();
            index++;
            while (index < section.Count && !section[index].StartsWith(HunkPrefix, StringComparison.Ordinal))
            {
                ReadBodyLine(section[index], oldLines, newLines);
                index++;
            }

            var position = oldLines.Count == 0 ? start + delta : start - 1 + delta;
            VerifyContext(path, lines, oldLines, position, start);
            lines.RemoveRange(position, oldLines.Count);
            lines.InsertRange(position, newLines);
            delta += newLines.Count - oldLines.Count;
        }

        return string.Join('\n', lines);
    }

    /// <summary>Reads the first original line number from a hunk header.</summary>
    /// <param name="header">The hunk header.</param>
    /// <returns>The one-based original start line.</returns>
    private static int ParseStart(string header)
    {
        var digits = header.AsSpan(HunkPrefix.Length);
        var end = 0;
        while (end < digits.Length && char.IsAsciiDigit(digits[end]))
        {
            end++;
        }

        return int.Parse(digits[..end], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>Classifies one hunk body line.</summary>
    /// <param name="line">The body line.</param>
    /// <param name="oldLines">The lines expected in the pinned source.</param>
    /// <param name="newLines">The lines present after the change.</param>
    private static void ReadBodyLine(string line, List<string> oldLines, List<string> newLines)
    {
        if (line.Length == 0)
        {
            oldLines.Add(string.Empty);
            newLines.Add(string.Empty);
            return;
        }

        var kind = line[0];
        if (kind == '-')
        {
            oldLines.Add(line[1..]);
        }
        else if (kind == '+')
        {
            newLines.Add(line[1..]);
        }
        else if (kind != '\\')
        {
            oldLines.Add(line[1..]);
            newLines.Add(line[1..]);
        }
    }

    /// <summary>Requires the pinned source to contain the hunk's original lines at its position.</summary>
    /// <param name="path">The checkout-relative path.</param>
    /// <param name="lines">The source lines.</param>
    /// <param name="oldLines">The expected original lines.</param>
    /// <param name="position">The zero-based expected position.</param>
    /// <param name="start">The hunk's one-based start, for diagnostics.</param>
    private static void VerifyContext(string path, List<string> lines, List<string> oldLines, int position, int start)
    {
        if (position < 0 || position + oldLines.Count > lines.Count)
        {
            throw new InvalidDataException($"The WebGL patch hunk at line {start} of {path} is outside the pinned source.");
        }

        for (var i = 0; i < oldLines.Count; i++)
        {
            if (!string.Equals(lines[position + i], oldLines[i], StringComparison.Ordinal))
            {
                throw new InvalidDataException($"The WebGL patch hunk at line {start} of {path} does not match the pinned source: {oldLines[i]}");
            }
        }
    }
}

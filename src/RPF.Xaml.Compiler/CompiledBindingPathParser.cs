// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Parses member names and constant integer or string index arguments.</summary>
/// <param name="syntax">The source diagnostics.</param>
/// <param name="attribute">The markup location.</param>
internal sealed class CompiledBindingPathParser(XamlSyntax syntax, XamlAttribute attribute)
{
    /// <summary>Tokenizes the deliberately limited compiled-path grammar.</summary>
    /// <param name="path">The source path.</param>
    /// <returns>The member and bracket tokens.</returns>
    internal string[] Parse(string path)
    {
        var tokens = new List<string>();
        var offset = 0;
        for (; offset < path.Length; offset++)
        {
            tokens.Add(tokens.Count == 0 && path[offset] == '[' ? Index(path, ref offset) : Member(path, ref offset));
            while (offset < path.Length && path[offset] == '[')
            {
                tokens.Add(Index(path, ref offset));
            }

            if (offset < path.Length && (path[offset] != '.' || offset == path.Length - 1))
            {
                throw InvalidPath();
            }
        }

        return tokens.ToArray();
    }

    /// <summary>Skips insignificant whitespace surrounding an index argument.</summary>
    /// <param name="path">The path text.</param>
    /// <param name="offset">The current position.</param>
    private static void SkipWhitespace(string path, ref int offset)
    {
        while (offset < path.Length && char.IsWhiteSpace(path[offset]))
        {
            offset++;
        }
    }

    /// <summary>Reads one checked CLR member name.</summary>
    /// <param name="path">The path text.</param>
    /// <param name="offset">The member position.</param>
    /// <returns>The member identifier.</returns>
    private string Member(string path, ref int offset)
    {
        var start = offset;
        while (offset < path.Length && (char.IsLetterOrDigit(path[offset]) || path[offset] == '_'))
        {
            offset++;
        }

        var member = path[start..offset];
        return XamlSyntax.IsIdentifier(member) ? member : throw InvalidPath();
    }

    /// <summary>Reads and safely quotes one constant index argument.</summary>
    /// <param name="path">The path text.</param>
    /// <param name="offset">The opening bracket position.</param>
    /// <returns>The C# bracket token.</returns>
    private string Index(string path, ref int offset)
    {
        offset++;
        SkipWhitespace(path, ref offset);
        if (offset >= path.Length)
        {
            throw InvalidPath();
        }

        var start = offset;
        var argument = path[offset] is '\'' or '"' ? StringArgument(path, ref offset) : IntegerArgument(path, ref offset);
        SkipWhitespace(path, ref offset);
        if (offset == start || offset >= path.Length || path[offset] != ']')
        {
            throw InvalidPath();
        }

        offset++;
        return $"[{argument}]";
    }

    /// <summary>Reads an integer constant.</summary>
    /// <param name="path">The path text.</param>
    /// <param name="offset">The argument position.</param>
    /// <returns>The normalized constant.</returns>
    private string IntegerArgument(string path, ref int offset)
    {
        var start = offset;
        if (offset < path.Length && path[offset] == '-')
        {
            offset++;
        }

        while (offset < path.Length && char.IsAsciiDigit(path[offset]))
        {
            offset++;
        }

        return int.TryParse(path.AsSpan(start, offset - start), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value)
            ? value.ToString(CultureInfo.InvariantCulture)
            : throw InvalidPath();
    }

    /// <summary>Reads a quoted key without interpreting it as C# code.</summary>
    /// <param name="path">The path text.</param>
    /// <param name="offset">The quote position.</param>
    /// <returns>The escaped C# string literal.</returns>
    private string StringArgument(string path, ref int offset)
    {
        var quote = path[offset];
        offset++;
        var start = offset;
        while (offset < path.Length && path[offset] != quote)
        {
            offset++;
        }

        if (offset == path.Length)
        {
            throw InvalidPath();
        }

        var result = XamlSyntax.Quote(path[start..offset]);
        offset++;
        return result;
    }

    /// <summary>Creates the source-located grammar diagnostic.</summary>
    /// <returns>The compilation failure.</returns>
    private InvalidDataException InvalidPath() => syntax.Error(attribute, "x:Bind supports dotted properties, fields and constant integer/string indexers; calls and expressions are unsupported.");
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Globalization/BamlResourceContent.cs.
using System.Text;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>Escapes and parses the localizable content of elements, in which a child element is a placeholder.</summary>
internal static class BamlResourceContentUtil
{
    /// <summary>The initial number of parts of content.</summary>
    private const int InitialTokenCapacity = 8;

    /// <summary>The XML entities that content uses and the characters they stand for.</summary>
    private static readonly KeyValuePair<string, char>[] s_entities =
    [
        new("&quot;", '"'),
        new("&apos;", '\''),
        new("&amp;", '&'),
        new("&lt;", '<'),
        new("&gt;", '>'),
    ];

    /// <summary>Escapes the characters of a string that have a meaning in content.</summary>
    /// <param name="content">The string, or null.</param>
    /// <returns>The escaped string, or null.</returns>
    internal static string EscapeString(string content)
    {
        if (content is null)
        {
            return null;
        }

        StringBuilder builder = new(content.Length);
        foreach (var c in content)
        {
            _ = AppendEscaped(builder, c);
        }

        return builder.ToString();
    }

    /// <summary>Reverses <see cref="EscapeString"/>.</summary>
    /// <param name="content">The escaped string.</param>
    /// <returns>The string.</returns>
    internal static string UnescapeString(string content)
    {
        StringBuilder builder = new(content.Length);
        for (var i = 0; i < content.Length; i++)
        {
            if (content[i] == BamlConst.EscapeChar)
            {
                if (i + 1 >= content.Length)
                {
                    break;
                }

                i++;
                _ = builder.Append(content[i]);
            }
            else if (content[i] == '&')
            {
                i = AppendEntity(builder, content, i);
            }
            else
            {
                _ = builder.Append(content[i]);
            }
        }

        return builder.ToString();
    }

    /// <summary>Splits content into texts and the placeholders of child elements.</summary>
    /// <param name="input">The content.</param>
    /// <returns>The parts, or an empty array when the content is null or a placeholder is not closed or nested.</returns>
    internal static BamlStringToken[] ParseChildPlaceholder(string input)
    {
        if (input is null)
        {
            return [];
        }

        List<BamlStringToken> tokens = [with(capacity: InitialTokenCapacity)];
        var tokenStart = 0;
        var inPlaceHolder = false;
        for (var i = 0; i < input.Length; i++)
        {
            if (IsPlaceholderStart(input, i))
            {
                if (inPlaceHolder)
                {
                    return [];
                }

                inPlaceHolder = true;
                if (tokenStart < i)
                {
                    tokens.Add(new(BamlStringToken.TokenType.Text, UnescapeString(input[tokenStart..i])));
                    tokenStart = i;
                }
            }
            else if (inPlaceHolder && IsPlaceholderEnd(input, i))
            {
                tokens.Add(new(BamlStringToken.TokenType.ChildPlaceHolder, UnescapeString(input.Substring(tokenStart + 1, i - tokenStart - 1))));
                tokenStart = i + 1;
                inPlaceHolder = false;
            }
        }

        if (inPlaceHolder)
        {
            return [];
        }

        if (tokenStart < input.Length)
        {
            tokens.Add(new(BamlStringToken.TokenType.Text, UnescapeString(input[tokenStart..])));
        }

        return [.. tokens];
    }

    /// <summary>Determines whether a placeholder starts at a character.</summary>
    /// <param name="input">The content.</param>
    /// <param name="index">The index of the character.</param>
    /// <returns>Whether the character opens a placeholder.</returns>
    private static bool IsPlaceholderStart(string input, int index) =>
        input[index] == BamlConst.ChildStart && (index == 0 || input[index - 1] != BamlConst.EscapeChar);

    /// <summary>Determines whether a placeholder ends at a character.</summary>
    /// <param name="input">The content.</param>
    /// <param name="index">The index of the character.</param>
    /// <returns>Whether the character closes a placeholder.</returns>
    private static bool IsPlaceholderEnd(string input, int index) =>
        input[index] == BamlConst.ChildEnd && index > 0 && input[index - 1] != BamlConst.EscapeChar;

    /// <summary>Appends a character, escaped when it has a meaning in content.</summary>
    /// <param name="builder">The builder that receives the escaped character.</param>
    /// <param name="c">The character.</param>
    /// <returns>The builder that received the character.</returns>
    private static StringBuilder AppendEscaped(StringBuilder builder, char c)
    {
        if (c is BamlConst.ChildStart or BamlConst.ChildEnd or BamlConst.EscapeChar)
        {
            return builder.Append(BamlConst.EscapeChar).Append(c);
        }

        foreach (var entity in s_entities)
        {
            if (entity.Value == c)
            {
                return builder.Append(entity.Key);
            }
        }

        return builder.Append(c);
    }

    /// <summary>Appends the character that an entity stands for, or the ampersand when no entity starts at the index.</summary>
    /// <param name="builder">The builder that receives the character.</param>
    /// <param name="content">The escaped content.</param>
    /// <param name="index">The index of the ampersand.</param>
    /// <returns>The index of the last character that was consumed.</returns>
    private static int AppendEntity(StringBuilder builder, string content, int index)
    {
        foreach (var entity in s_entities)
        {
            if (string.CompareOrdinal(content, index, entity.Key, 0, entity.Key.Length) == 0)
            {
                _ = builder.Append(entity.Value);
                return index + entity.Key.Length - 1;
            }
        }

        _ = builder.Append('&');
        return index;
    }
}

#nullable restore annotations

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace System.Windows.Media;

/// <summary>Reads invariant collection components with strict comma and whitespace separators.</summary>
internal static class MediaCollectionTokens
{
    /// <summary>Provides the official localized tokenizer diagnostics.</summary>
    private static readonly System.Resources.ResourceManager s_resources = new(typeof(MediaCollectionTokens));

    /// <summary>Reads a required numeric component and consumes its following separator.</summary>
    /// <param name="text">The complete collection text.</param>
    /// <param name="index">The next component position.</param>
    /// <returns>The numeric component.</returns>
    internal static double Read(string text, ref int index)
    {
        if (index >= text.Length)
        {
            throw new InvalidOperationException(string.Format(CultureInfo.CurrentCulture, s_resources.GetString("TokenizerHelperPrematureStringTermination", CultureInfo.CurrentUICulture)!, text));
        }

        var start = index;
        while (index < text.Length && !char.IsWhiteSpace(text[index]) && text[index] != ',')
        {
            index++;
        }

        var token = text.AsSpan(start, index - start);
        var commas = ReadSeparators(text, ref index);
        if (token.IsEmpty || (commas != 0 && index == text.Length))
        {
            throw EmptyToken(text, index);
        }

        return double.Parse(token, System.Globalization.NumberStyles.Float | System.Globalization.NumberStyles.AllowThousands, System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>Consumes whitespace and comma separators after a component.</summary>
    /// <param name="text">The complete collection text.</param>
    /// <param name="index">The next separator position.</param>
    /// <returns>The number of comma separators consumed.</returns>
    private static int ReadSeparators(string text, ref int index)
    {
        var commas = 0;
        while (index < text.Length)
        {
            if (text[index] == ',')
            {
                commas++;
                index++;
                if (commas > 1)
                {
                    throw EmptyToken(text, index);
                }
            }
            else if (char.IsWhiteSpace(text[index]))
            {
                index++;
            }
            else
            {
                break;
            }
        }

        return commas;
    }

    /// <summary>Reports the post-separator position used by the official tokenizer.</summary>
    /// <param name="text">The complete collection text.</param>
    /// <param name="index">The position following the separators.</param>
    /// <returns>The localized empty-token exception.</returns>
    private static InvalidOperationException EmptyToken(string text, int index) => new(string.Format(
        CultureInfo.CurrentCulture,
        s_resources.GetString("TokenizerHelperEmptyToken", CultureInfo.CurrentUICulture)!,
        index,
        text));
}

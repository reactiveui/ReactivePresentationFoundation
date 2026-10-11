// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup;

/// <summary>Declares a pair of bracket characters for parsing markup extension arguments.</summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = true, Inherited = false)]
public sealed class MarkupExtensionBracketCharactersAttribute : Attribute
{
    /// <summary>Stores the opening bracket character.</summary>
    private readonly char _openingBracket;

    /// <summary>Stores the closing bracket character.</summary>
    private readonly char _closingBracket;

    /// <summary>Initializes a new instance of the <see cref="MarkupExtensionBracketCharactersAttribute"/> class.</summary>
    /// <param name="openingBracket">The opening bracket character.</param>
    /// <param name="closingBracket">The closing bracket character.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Explicit storage preserves WPF accessor metadata without compiler-generated attributes.")]
    public MarkupExtensionBracketCharactersAttribute(char openingBracket, char closingBracket)
    {
        _openingBracket = openingBracket;
        _closingBracket = closingBracket;
    }

    /// <summary>Gets the closing bracket character.</summary>
    public char ClosingBracket => _closingBracket;

    /// <summary>Gets the opening bracket character.</summary>
    public char OpeningBracket => _openingBracket;
}

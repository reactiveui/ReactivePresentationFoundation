// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.Baml.Tests;

/// <summary>A markup extension with a constructor of two arguments and a property whose value may contain commas, for the tests of the compiler of changed extensions.</summary>
public sealed class BamlTestPairExtension : MarkupExtension
{
    /// <summary>Initializes a new instance of the <see cref="BamlTestPairExtension"/> class.</summary>
    public BamlTestPairExtension()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="BamlTestPairExtension"/> class.</summary>
    /// <param name="first">The first value, which may be written in brackets.</param>
    /// <param name="second">The second value.</param>
    public BamlTestPairExtension(string first, string second)
    {
        First = first;
        Second = second;
    }

    /// <summary>Gets or sets the first value, which may be written in brackets so that it contains commas.</summary>
    [ConstructorArgument("first")]
    [MarkupExtensionBracketCharacters('[', ']')]
    public string? First { get; set; }

    /// <summary>Gets or sets the second value.</summary>
    [ConstructorArgument("second")]
    public string? Second { get; set; }

    /// <summary>Gets or sets a value that may be written in brackets so that it contains commas.</summary>
    [MarkupExtensionBracketCharacters('[', ']')]
    public string? Indexed { get; set; }

    /// <summary>Gets or sets a flag that has a binary form.</summary>
    public bool Flag { get; set; }

    /// <inheritdoc/>
    public override object ProvideValue(IServiceProvider serviceProvider) => First ?? string.Empty;
}

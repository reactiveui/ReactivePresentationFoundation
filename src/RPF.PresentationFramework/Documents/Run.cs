// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Stores a run of text sharing formatting.</summary>
public partial class Run : Inline
{
    /// <summary>Identifies the text.</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(nameof(Text), typeof(string), typeof(Run), new(string.Empty));

    /// <summary>Initializes a new instance of the <see cref = "Run"/> class.</summary>
    public Run()
    {
    }

    /// <summary>Initializes a new instance of the <see cref = "Run"/> class.</summary>
    /// <param name = "text">The text value.</param>
    public Run(string text) => Text = text;

    /// <summary>Gets or sets the run text.</summary>
    public string Text
    {
        get => (string?)GetValue(TextProperty) ?? string.Empty;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            SetValue(TextProperty, value);
        }
    }

    /// <summary>Gets the logical child elements.</summary>
    internal override IEnumerable<TextElement> Children => [];
}

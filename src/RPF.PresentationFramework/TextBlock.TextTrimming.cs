// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Exposes the text overflow trimming policy.</summary>
public partial class TextBlock
{
    /// <summary>Identifies the text overflow trimming policy.</summary>
    public static readonly DependencyProperty TextTrimmingProperty = DependencyProperty.Register(
        nameof(TextTrimming),
        typeof(TextTrimming),
        typeof(TextBlock),
        new FrameworkPropertyMetadata(TextTrimming.None, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender),
        static value => value is TextTrimming.None or TextTrimming.CharacterEllipsis or TextTrimming.WordEllipsis);

    /// <summary>Gets or sets the text overflow trimming policy.</summary>
    public TextTrimming TextTrimming { get => (TextTrimming)GetValue(TextTrimmingProperty)!; set => SetValue(TextTrimmingProperty, value); }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Provides paragraph-level flow content.</summary>
public abstract partial class Block : TextElement
{
    /// <summary>Identifies paragraph alignment.</summary>
    public static readonly DependencyProperty TextAlignmentProperty = DependencyProperty.RegisterAttached(
        nameof(TextAlignment),
        typeof(TextAlignment),
        typeof(Block),
        new FrameworkPropertyMetadata(
            TextAlignment.Left,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits),
        static value => value is TextAlignment.Left or TextAlignment.Right or TextAlignment.Center or TextAlignment.Justify);

    /// <summary>Gets or sets paragraph alignment.</summary>
    public TextAlignment TextAlignment { get => (TextAlignment)GetValue(TextAlignmentProperty)!; set => SetValue(TextAlignmentProperty, value); }

    /// <summary>Gets the logical child elements.</summary>
    internal abstract override IEnumerable<TextElement> Children { get; }
}

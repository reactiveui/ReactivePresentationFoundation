// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Defines a block's preference for clearing preceding floating content.</summary>
public abstract partial class Block
{
    /// <summary>Identifies the sides on which preceding floating content is cleared.</summary>
#nullable disable annotations
    public static readonly DependencyProperty ClearFloatersProperty = DependencyProperty.Register(
        nameof(ClearFloaters),
        typeof(WrapDirection),
        typeof(Block),
        new FrameworkPropertyMetadata(WrapDirection.None, FrameworkPropertyMetadataOptions.AffectsParentMeasure),
        IsValidClearFloaters);
#nullable restore annotations

    /// <summary>Gets or sets the sides on which preceding floating content is cleared.</summary>
    public WrapDirection ClearFloaters { get => (WrapDirection)GetValue(ClearFloatersProperty)!; set => SetValue(ClearFloatersProperty, value); }

    /// <summary>Checks the four native directions without accepting unnamed enum values.</summary>
    /// <param name="value">The requested clearing direction.</param>
    /// <returns>Whether the direction is a defined native value.</returns>
    private static bool IsValidClearFloaters(object value) => value is WrapDirection.None or WrapDirection.Left or WrapDirection.Right or WrapDirection.Both;
}

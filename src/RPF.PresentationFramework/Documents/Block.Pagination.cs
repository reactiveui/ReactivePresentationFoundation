// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Defines pagination preferences for flow blocks.</summary>
public abstract partial class Block
{
    /// <summary>Identifies whether a block requests a preceding page break.</summary>
#nullable disable annotations
    public static readonly DependencyProperty BreakPageBeforeProperty = DependencyProperty.Register(
        nameof(BreakPageBefore),
        typeof(bool),
        typeof(Block),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsParentMeasure));
#nullable restore annotations

    /// <summary>Identifies whether a block requests a preceding column break.</summary>
#nullable disable annotations
    public static readonly DependencyProperty BreakColumnBeforeProperty = DependencyProperty.Register(
        nameof(BreakColumnBefore),
        typeof(bool),
        typeof(Block),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsParentMeasure));
#nullable restore annotations

    /// <summary>Gets or sets whether a page break is requested before this block.</summary>
    public bool BreakPageBefore { get => (bool)GetValue(BreakPageBeforeProperty)!; set => SetValue(BreakPageBeforeProperty, value); }

    /// <summary>Gets or sets whether a column break is requested before this block.</summary>
    public bool BreakColumnBefore { get => (bool)GetValue(BreakColumnBeforeProperty)!; set => SetValue(BreakColumnBeforeProperty, value); }
}

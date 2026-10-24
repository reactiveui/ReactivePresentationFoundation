// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Documents;

/// <summary>Defines the document's inherited line-box sizing.</summary>
public partial class FlowDocument
{
    /// <summary>Identifies the height of each generated line box.</summary>
#nullable disable annotations
    public static readonly DependencyProperty LineHeightProperty = Block.LineHeightProperty.AddOwner(typeof(FlowDocument));

    /// <summary>Identifies how generated line boxes are stacked.</summary>
    public static readonly DependencyProperty LineStackingStrategyProperty = Block.LineStackingStrategyProperty.AddOwner(typeof(FlowDocument));
#nullable restore annotations

    /// <summary>Gets or sets the height of each generated line box.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double LineHeight { get => (double)GetValue(LineHeightProperty)!; set => SetValue(LineHeightProperty, value); }

    /// <summary>Gets or sets how generated line boxes are stacked.</summary>
    public LineStackingStrategy LineStackingStrategy { get => (LineStackingStrategy)GetValue(LineStackingStrategyProperty)!; set => SetValue(LineStackingStrategyProperty, value); }
}

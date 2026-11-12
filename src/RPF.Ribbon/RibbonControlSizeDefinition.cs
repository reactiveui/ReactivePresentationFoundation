// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Represents the ribbon control size definition.</summary>
public class RibbonControlSizeDefinition : Freezable
{
    /// <summary>Identifies the image size dependency property.</summary>
    public static readonly DependencyProperty ImageSizeProperty = DependencyProperty.Register(nameof(ImageSize), typeof(RibbonImageSize), typeof(RibbonControlSizeDefinition));

    /// <summary>Identifies the is collapsed dependency property.</summary>
    public static readonly DependencyProperty IsCollapsedProperty = DependencyProperty.Register(nameof(IsCollapsed), typeof(bool), typeof(RibbonControlSizeDefinition));

    /// <summary>Identifies the is label visible dependency property.</summary>
    public static readonly DependencyProperty IsLabelVisibleProperty = DependencyProperty.Register(nameof(IsLabelVisible), typeof(bool), typeof(RibbonControlSizeDefinition));

    /// <summary>Identifies the max width dependency property.</summary>
    public static readonly DependencyProperty MaxWidthProperty = DependencyProperty.Register(nameof(MaxWidth), typeof(RibbonControlLength), typeof(RibbonControlSizeDefinition));

    /// <summary>Identifies the min width dependency property.</summary>
    public static readonly DependencyProperty MinWidthProperty = DependencyProperty.Register(nameof(MinWidth), typeof(RibbonControlLength), typeof(RibbonControlSizeDefinition));

    /// <summary>Identifies the width dependency property.</summary>
    public static readonly DependencyProperty WidthProperty = DependencyProperty.Register(nameof(Width), typeof(RibbonControlLength), typeof(RibbonControlSizeDefinition));

    /// <summary>Gets or sets the image size.</summary>
    public RibbonImageSize ImageSize
    {
        get => (RibbonImageSize)GetValue(ImageSizeProperty);
        set => SetValue(ImageSizeProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether is collapsed applies.</summary>
    public bool IsCollapsed
    {
        get => (bool)GetValue(IsCollapsedProperty);
        set => SetValue(IsCollapsedProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether is label visible applies.</summary>
    public bool IsLabelVisible
    {
        get => (bool)GetValue(IsLabelVisibleProperty);
        set => SetValue(IsLabelVisibleProperty, value);
    }

    /// <summary>Gets or sets the max width.</summary>
    public RibbonControlLength MaxWidth
    {
        get => (RibbonControlLength)GetValue(MaxWidthProperty);
        set => SetValue(MaxWidthProperty, value);
    }

    /// <summary>Gets or sets the min width.</summary>
    public RibbonControlLength MinWidth
    {
        get => (RibbonControlLength)GetValue(MinWidthProperty);
        set => SetValue(MinWidthProperty, value);
    }

    /// <summary>Gets or sets the width.</summary>
    public RibbonControlLength Width
    {
        get => (RibbonControlLength)GetValue(WidthProperty);
        set => SetValue(WidthProperty, value);
    }

    /// <summary>Performs the create instance core operation.</summary>
    /// <returns>The freezable.</returns>
    protected override Freezable CreateInstanceCore() => throw new NotSupportedException("RibbonControlSizeDefinition.CreateInstanceCore is not implemented by RPF yet.");
}

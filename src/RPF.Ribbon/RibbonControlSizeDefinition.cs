// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonControlSizeDefinition.cs.
using MS.Internal;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Describes how a control inside a ribbon group looks at one size of the group: its image, its label and its width.</summary>
public class RibbonControlSizeDefinition : Freezable
{
    /// <summary>Identifies the <see cref="ImageSize"/> dependency property.</summary>
    public static readonly DependencyProperty ImageSizeProperty =
        DependencyProperty.Register(nameof(ImageSize), typeof(RibbonImageSize), typeof(RibbonControlSizeDefinition), new FrameworkPropertyMetadata(RibbonImageSize.Large));

    /// <summary>Identifies the <see cref="IsLabelVisible"/> dependency property.</summary>
    public static readonly DependencyProperty IsLabelVisibleProperty =
        DependencyProperty.Register(nameof(IsLabelVisible), typeof(bool), typeof(RibbonControlSizeDefinition), new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="IsCollapsed"/> dependency property.</summary>
    public static readonly DependencyProperty IsCollapsedProperty =
        DependencyProperty.Register(nameof(IsCollapsed), typeof(bool), typeof(RibbonControlSizeDefinition), new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="Width"/> dependency property.</summary>
    public static readonly DependencyProperty WidthProperty = DependencyProperty.Register(
        nameof(Width),
        typeof(RibbonControlLength),
        typeof(RibbonControlSizeDefinition),
        new FrameworkPropertyMetadata(RibbonControlLength.Auto),
        ValidateWidth);

    /// <summary>Identifies the <see cref="MinWidth"/> dependency property.</summary>
    public static readonly DependencyProperty MinWidthProperty = DependencyProperty.Register(
        nameof(MinWidth),
        typeof(RibbonControlLength),
        typeof(RibbonControlSizeDefinition),
        new FrameworkPropertyMetadata(new RibbonControlLength(0)),
        ValidateMinWidth);

    /// <summary>Identifies the <see cref="MaxWidth"/> dependency property.</summary>
    public static readonly DependencyProperty MaxWidthProperty = DependencyProperty.Register(
        nameof(MaxWidth),
        typeof(RibbonControlLength),
        typeof(RibbonControlSizeDefinition),
        new FrameworkPropertyMetadata(new RibbonControlLength(double.PositiveInfinity)),
        ValidateMaxWidth);

    /// <summary>The number of image sizes.</summary>
    private const int ImageSizeCount = 3;

    /// <summary>The number of shared definitions: one for each image size, with and without a label.</summary>
    private const int SharedCount = ImageSizeCount + ImageSizeCount;

    /// <summary>The shared definitions for each image size, with and without a label; each is created when it is first asked for.</summary>
    private static readonly RibbonControlSizeDefinition[] Shared = new RibbonControlSizeDefinition[SharedCount];

    /// <summary>Gets or sets the size of the image of the control.</summary>
    public RibbonImageSize ImageSize
    {
        get => (RibbonImageSize)GetValue(ImageSizeProperty);
        set => SetValue(ImageSizeProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the label of the control is shown.</summary>
    public bool IsLabelVisible
    {
        get => (bool)GetValue(IsLabelVisibleProperty);
        set => SetValue(IsLabelVisibleProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the control is left out.</summary>
    public bool IsCollapsed
    {
        get => (bool)GetValue(IsCollapsedProperty);
        set => SetValue(IsCollapsedProperty, value);
    }

    /// <summary>Gets or sets the width of the control: automatic, a number of units, or a share of the space that is left.</summary>
    /// <exception cref="ArgumentException">The width is infinite, zero or negative.</exception>
    public RibbonControlLength Width
    {
        get => (RibbonControlLength)GetValue(WidthProperty);
        set => SetValue(WidthProperty, value);
    }

    /// <summary>Gets or sets the smallest width of the control, in units.</summary>
    /// <exception cref="ArgumentException">The width is automatic, a share, infinite or negative.</exception>
    public RibbonControlLength MinWidth
    {
        get => (RibbonControlLength)GetValue(MinWidthProperty);
        set => SetValue(MinWidthProperty, value);
    }

    /// <summary>Gets or sets the largest width of the control, in units.</summary>
    /// <exception cref="ArgumentException">The width is automatic, a share or negative.</exception>
    public RibbonControlLength MaxWidth
    {
        get => (RibbonControlLength)GetValue(MaxWidthProperty);
        set => SetValue(MaxWidthProperty, value);
    }

    /// <summary>Gets the shared frozen definition with a large image and a label.</summary>
    internal static RibbonControlSizeDefinition LargeImageWithLabel => GetFrozenControlSizeDefinition(RibbonImageSize.Large, true);

    /// <summary>Gets the shared frozen definition with a small image and a label.</summary>
    internal static RibbonControlSizeDefinition SmallImageWithLabel => GetFrozenControlSizeDefinition(RibbonImageSize.Small, true);

    /// <summary>Gets the shared frozen definition with a label only.</summary>
    internal static RibbonControlSizeDefinition NoImageWithLabel => GetFrozenControlSizeDefinition(RibbonImageSize.Collapsed, true);

    /// <summary>Gets the shared frozen definition with a large image only.</summary>
    internal static RibbonControlSizeDefinition LargeImageWithoutLabel => GetFrozenControlSizeDefinition(RibbonImageSize.Large, false);

    /// <summary>Gets the shared frozen definition with a small image only.</summary>
    internal static RibbonControlSizeDefinition SmallImageWithoutLabel => GetFrozenControlSizeDefinition(RibbonImageSize.Small, false);

    /// <summary>Gets the shared frozen definition with neither an image nor a label.</summary>
    internal static RibbonControlSizeDefinition NoImageWithoutLabel => GetFrozenControlSizeDefinition(RibbonImageSize.Collapsed, false);

    /// <summary>Gets the shared frozen definition for an image size and a label.</summary>
    /// <param name="imageSize">The size of the image; any size but large and small counts as no image.</param>
    /// <param name="isLabelVisible">Whether the label is shown.</param>
    /// <returns>The definition, which is the same object for the same arguments.</returns>
    internal static RibbonControlSizeDefinition GetFrozenControlSizeDefinition(RibbonImageSize imageSize, bool isLabelVisible)
    {
        var size = imageSize is RibbonImageSize.Large or RibbonImageSize.Small ? imageSize : RibbonImageSize.Collapsed;
        var index = (int)size + (isLabelVisible ? 0 : ImageSizeCount);
        if (Volatile.Read(ref Shared[index]) is { } shared)
        {
            return shared;
        }

        var created = new RibbonControlSizeDefinition { ImageSize = size, IsLabelVisible = isLabelVisible };
        created.Freeze();
        return Interlocked.CompareExchange(ref Shared[index], created, null) ?? created;
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new RibbonControlSizeDefinition();

    /// <summary>Checks a width: any length but an infinite one and one that is zero or less.</summary>
    /// <param name="width">The width.</param>
    /// <returns>Whether the width can be set.</returns>
    private static bool ValidateWidth(object width)
    {
        var length = (RibbonControlLength)width;
        return !double.IsInfinity(length.Value) && !DoubleUtil.LessThanOrClose(length.Value, 0);
    }

    /// <summary>Checks a smallest width: a finite number of units that is not negative.</summary>
    /// <param name="minWidth">The width.</param>
    /// <returns>Whether the width can be set.</returns>
    private static bool ValidateMinWidth(object minWidth)
    {
        var length = (RibbonControlLength)minWidth;
        return !length.IsAuto && !length.IsStar && !double.IsInfinity(length.Value) && !DoubleUtil.LessThan(length.Value, 0);
    }

    /// <summary>Checks a largest width: a number of units that is not negative; infinity stands for no limit.</summary>
    /// <param name="maxWidth">The width.</param>
    /// <returns>Whether the width can be set.</returns>
    private static bool ValidateMaxWidth(object maxWidth)
    {
        var length = (RibbonControlLength)maxWidth;
        return !length.IsAuto && !length.IsStar && !DoubleUtil.LessThan(length.Value, 0);
    }
}

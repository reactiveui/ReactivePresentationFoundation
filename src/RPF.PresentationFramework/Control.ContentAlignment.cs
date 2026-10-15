// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Provides alignment for the default content presentation.</summary>
public partial class Control
{
    /// <summary>Identifies the horizontal alignment of control content.</summary>
    public static readonly DependencyProperty HorizontalContentAlignmentProperty = DependencyProperty.Register(
        nameof(HorizontalContentAlignment),
        typeof(HorizontalAlignment),
        typeof(Control),
        new FrameworkPropertyMetadata(HorizontalAlignment.Left, FrameworkPropertyMetadataOptions.None),
        static value => value is HorizontalAlignment.Left or HorizontalAlignment.Center or HorizontalAlignment.Right or HorizontalAlignment.Stretch);

    /// <summary>Identifies the vertical alignment of control content.</summary>
    public static readonly DependencyProperty VerticalContentAlignmentProperty = DependencyProperty.Register(
        nameof(VerticalContentAlignment),
        typeof(VerticalAlignment),
        typeof(Control),
        new FrameworkPropertyMetadata(VerticalAlignment.Top, FrameworkPropertyMetadataOptions.None),
        static value => value is VerticalAlignment.Top or VerticalAlignment.Center or VerticalAlignment.Bottom or VerticalAlignment.Stretch);

    /// <summary>Stores the immutable boxed horizontal leading value.</summary>
    private static readonly object HorizontalLeftBox = HorizontalAlignment.Left;

    /// <summary>Stores the immutable boxed horizontal centered value.</summary>
    private static readonly object HorizontalCenterBox = HorizontalAlignment.Center;

    /// <summary>Stores the immutable boxed horizontal trailing value.</summary>
    private static readonly object HorizontalRightBox = HorizontalAlignment.Right;

    /// <summary>Stores the immutable boxed horizontal filling value.</summary>
    private static readonly object HorizontalStretchBox = HorizontalAlignment.Stretch;

    /// <summary>Stores the immutable boxed vertical leading value.</summary>
    private static readonly object VerticalTopBox = VerticalAlignment.Top;

    /// <summary>Stores the immutable boxed vertical centered value.</summary>
    private static readonly object VerticalCenterBox = VerticalAlignment.Center;

    /// <summary>Stores the immutable boxed vertical trailing value.</summary>
    private static readonly object VerticalBottomBox = VerticalAlignment.Bottom;

    /// <summary>Stores the immutable boxed vertical filling value.</summary>
    private static readonly object VerticalStretchBox = VerticalAlignment.Stretch;

    /// <summary>Gets or sets the horizontal alignment of the default content.</summary>
    public HorizontalAlignment HorizontalContentAlignment
    {
        get => (HorizontalAlignment)GetValue(HorizontalContentAlignmentProperty)!;
        set => SetValue(HorizontalContentAlignmentProperty, value switch
        {
            HorizontalAlignment.Left => HorizontalLeftBox,
            HorizontalAlignment.Center => HorizontalCenterBox,
            HorizontalAlignment.Right => HorizontalRightBox,
            HorizontalAlignment.Stretch => HorizontalStretchBox,
            _ => value,
        });
    }

    /// <summary>Gets or sets the vertical alignment of the default content.</summary>
    public VerticalAlignment VerticalContentAlignment
    {
        get => (VerticalAlignment)GetValue(VerticalContentAlignmentProperty)!;
        set => SetValue(VerticalContentAlignmentProperty, value switch
        {
            VerticalAlignment.Top => VerticalTopBox,
            VerticalAlignment.Center => VerticalCenterBox,
            VerticalAlignment.Bottom => VerticalBottomBox,
            VerticalAlignment.Stretch => VerticalStretchBox,
            _ => value,
        });
    }

    /// <summary>Identifies the two owner content slot properties.</summary>
    /// <param name="property">The changed property.</param>
    /// <returns>Whether a default content adapter consumes the property.</returns>
    internal static bool IsContentAlignmentProperty(DependencyProperty property) =>
        property == HorizontalContentAlignmentProperty || property == VerticalContentAlignmentProperty;

    /// <summary>Arranges default content without changing the child's own alignment values.</summary>
    /// <param name="content">The current content visual.</param>
    /// <param name="contentBounds">The allocated content rectangle before padding.</param>
    internal void ArrangeDefaultContent(UIElement? content, in Rect contentBounds) =>
        ArrangeContentSlot(content, in contentBounds, HorizontalContentAlignment, VerticalContentAlignment);

    /// <summary>Arranges a content slot using the default presenter's selected axis policies.</summary>
    /// <param name="content">The child to arrange within the slot.</param>
    /// <param name="contentBounds">The space allocated before applying the control's padding.</param>
    /// <param name="horizontal">The selected content column policy.</param>
    /// <param name="vertical">The selected content row policy.</param>
    internal void ArrangeContentSlot(UIElement? content, in Rect contentBounds, HorizontalAlignment horizontal, VerticalAlignment vertical)
    {
        if (content is null)
        {
            return;
        }

        var padding = Padding;
        var width = Math.Max(0, contentBounds.Width - padding.Left - padding.Right);
        var height = Math.Max(0, contentBounds.Height - padding.Top - padding.Bottom);
        var contentWidth = horizontal == HorizontalAlignment.Stretch ? width : Math.Min(width, content.DesiredSize.Width);
        var contentHeight = vertical == VerticalAlignment.Stretch ? height : Math.Min(height, content.DesiredSize.Height);
        const double CenterDivisor = 2;
        var x = horizontal switch
        {
            HorizontalAlignment.Center => (width - contentWidth) / CenterDivisor,
            HorizontalAlignment.Right => width - contentWidth,
            _ => 0,
        };
        var y = vertical switch
        {
            VerticalAlignment.Center => (height - contentHeight) / CenterDivisor,
            VerticalAlignment.Bottom => height - contentHeight,
            _ => 0,
        };
        content.Arrange(new(contentBounds.X + padding.Left + x, contentBounds.Y + padding.Top + y, contentWidth, contentHeight));
    }
}

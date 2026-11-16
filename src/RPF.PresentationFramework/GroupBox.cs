// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>Displays a header above content enclosed by a border.</summary>
public partial class GroupBox : HeaderedContentControl
{
    /// <summary>The inset separating content from the border.</summary>
    private const double ContentInset = 8;

    /// <summary>The number of horizontal border insets.</summary>
    private const double HorizontalInsets = 2;

    /// <summary>Initializes the default group box focus behavior.</summary>
    static GroupBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(GroupBox), new FrameworkPropertyMetadata(typeof(GroupBox)));
        FocusableProperty.OverrideMetadata(typeof(GroupBox), new FrameworkPropertyMetadata(false));
        EventManager.RegisterClassHandler(typeof(GroupBox), AccessKeyManager.AccessKeyPressedEvent, new AccessKeyPressedEventHandler(OnAccessKeyPressed));
        DefaultControlStyle.Register(typeof(GroupBox), null, horizontalContentAlignment: HorizontalAlignment.Stretch, verticalContentAlignment: VerticalAlignment.Stretch);
    }

    /// <summary>Creates the automation peer for this group box.</summary>
    /// <returns>The peer.</returns>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.GroupBoxAutomationPeer(this);

    /// <summary>Measures the header and content with border spacing.</summary>
    /// <param name="constraint">The available space.</param>
    /// <returns>The required size.</returns>
    protected override Size MeasureOverride(Size constraint)
    {
        if (Template is not null)
        {
            return base.MeasureOverride(constraint);
        }

        var size = base.MeasureOverride(new(Math.Max(0, constraint.Width - (ContentInset * HorizontalInsets)), Math.Max(0, constraint.Height - ContentInset)));
        return new(size.Width + (ContentInset * HorizontalInsets), size.Height + ContentInset);
    }

    /// <summary>Arranges the header above inset content.</summary>
    /// <param name="arrangeBounds">The assigned space.</param>
    /// <returns>The size the element was given.</returns>
    protected override Size ArrangeOverride(Size arrangeBounds)
    {
        if (Template is not null)
        {
            return base.ArrangeOverride(arrangeBounds);
        }

        var width = Math.Max(0, arrangeBounds.Width - (ContentInset * HorizontalInsets));
        var headerHeight = Math.Min(arrangeBounds.Height, HeaderPresentation.DesiredSize.Height);
        HeaderPresentation.Arrange(new(ContentInset, 0, Math.Min(width, HeaderPresentation.DesiredSize.Width), headerHeight));
        ContentPresentation.Arrange(new(ContentInset, headerHeight, width, Math.Max(0, arrangeBounds.Height - headerHeight - ContentInset)));

        return arrangeBounds;
    }

    /// <summary>Draws the enclosing border without crossing the header.</summary>
    /// <param name="drawingContext">The retained drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        if (Template is not null)
        {
            return;
        }

        const double BorderWidth = 1;
        var top = HeaderPresentation.DesiredSize.Height / HorizontalInsets;
        var right = Math.Max(0, RenderSize.Width - BorderWidth);
        var bottom = Math.Max(top, RenderSize.Height - BorderWidth);
        drawingContext.DrawRectangle(Background, null, new(0, top, RenderSize.Width, Math.Max(0, RenderSize.Height - top)));
        drawingContext.DrawRectangle(Foreground, null, new(0, top, BorderWidth, Math.Max(0, bottom - top)));
        drawingContext.DrawRectangle(Foreground, null, new(right, top, BorderWidth, Math.Max(0, bottom - top)));
        drawingContext.DrawRectangle(Foreground, null, new(0, bottom, RenderSize.Width, BorderWidth));
        drawingContext.DrawRectangle(Foreground, null, new(0, top, Math.Min(ContentInset, RenderSize.Width), BorderWidth));
        var headerEnd = Math.Min(RenderSize.Width, ContentInset + HeaderPresentation.DesiredSize.Width);
        drawingContext.DrawRectangle(Foreground, null, new(headerEnd, top, Math.Max(0, RenderSize.Width - headerEnd), BorderWidth));
    }
}

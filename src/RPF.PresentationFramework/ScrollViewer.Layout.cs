// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ScrollViewer.cs.
using System.Windows.Controls.Primitives;
using System.Windows.Data;

namespace System.Windows.Controls;

/// <content>
/// The measure passes: the template is measured with the scroll bars the visibility settings ask for, measured again when an automatic
/// scroll bar has to appear, and once more when that leaves the other automatic scroll bar needed; a scroll bar never disappears within
/// one measure, which keeps automatic scroll bars from flip-flopping.
/// </content>
public partial class ScrollViewer
{
    /// <summary>Whether the template root is being measured a second or third time inside this measure.</summary>
    private bool _inChildInvalidateMeasure;

    /// <summary>Whether the last arrange left the measure invalid, so that a later scroll info change does not measure again.</summary>
    private bool _invalidatedMeasureFromArrange;

    /// <summary>Whether this viewer is being measured.</summary>
    private bool _measureInProgress;

    /// <summary>Whether this viewer is being arranged.</summary>
    private bool _arrangeInProgress;

    /// <summary>The templated parent whose scrolling properties the viewer is bound to.</summary>
    private DependencyObject? _boundTemplatedParent;

    /// <summary>Gets or sets a value indicating whether the template root is being measured again inside this measure.</summary>
    internal bool InChildInvalidateMeasure { get => _inChildInvalidateMeasure; set => _inChildInvalidateMeasure = value; }

    /// <summary>Gets or sets a value indicating whether the last arrange left the measure invalid.</summary>
    private bool InvalidatedMeasureFromArrange { get => _invalidatedMeasureFromArrange; set => _invalidatedMeasureFromArrange = value; }

    /// <summary>Measures the template, showing the automatic scroll bars the extent of the content needs.</summary>
    /// <param name="constraint">The available size.</param>
    /// <returns>The desired size of the template.</returns>
    protected override Size MeasureOverride(Size constraint)
    {
        _measureInProgress = true;
        try
        {
            var desiredSize = MeasureTemplate(constraint);

            // As in WPF, the scroll bars this measure showed or hid do not ask for another measure of the viewer.
            AbsorbMeasureInvalidationsDuringMeasure();
            return desiredSize;
        }
        finally
        {
            _measureInProgress = false;
        }
    }

    /// <summary>Arranges the template, remembering whether the arrange left the measure invalid.</summary>
    /// <param name="arrangeBounds">The size the viewer is given.</param>
    /// <returns>The arranged size.</returns>
    protected override Size ArrangeOverride(Size arrangeBounds)
    {
        _arrangeInProgress = true;
        try
        {
            var previouslyInvalidatedMeasureFromArrange = InvalidatedMeasureFromArrange;
            var size = base.ArrangeOverride(arrangeBounds);
            InvalidatedMeasureFromArrange = !previouslyInvalidatedMeasureFromArrange && !IsMeasureValid;
            return size;
        }
        finally
        {
            _arrangeInProgress = false;
        }
    }

    /// <summary>Tells whether the content overflows the viewport along an axis.</summary>
    /// <param name="scrollInfo">The scrolling component.</param>
    /// <param name="vertical">Whether the axis is vertical.</param>
    /// <returns>Whether the extent is greater than the viewport.</returns>
    private static bool Overflows(IScrollInfo scrollInfo, bool vertical) => vertical
        ? ScrollDoubleUtil.GreaterThan(scrollInfo.ExtentHeight, scrollInfo.ViewportHeight)
        : ScrollDoubleUtil.GreaterThan(scrollInfo.ExtentWidth, scrollInfo.ViewportWidth);

    /// <summary>Measures the template root once, and again while automatic scroll bars appear.</summary>
    /// <param name="constraint">The available size.</param>
    /// <returns>The desired size of the template root.</returns>
    private Size MeasureTemplate(Size constraint)
    {
        InChildInvalidateMeasure = false;
        BindToTemplatedParent();
        var verticalVisibility = VerticalScrollBarVisibility;
        var horizontalVisibility = HorizontalScrollBarVisibility;
        SetScrollBarVisibility(true, verticalVisibility == ScrollBarVisibility.Visible ? Visibility.Visible : Visibility.Collapsed);
        SetScrollBarVisibility(false, horizontalVisibility == ScrollBarVisibility.Visible ? Visibility.Visible : Visibility.Collapsed);
        if (ScrollInfo is { } current)
        {
            current.CanHorizontallyScroll = horizontalVisibility != ScrollBarVisibility.Disabled;
            current.CanVerticallyScroll = verticalVisibility != ScrollBarVisibility.Disabled;
        }

        // The first pass applies the template, whose scroll content presenter becomes the scrolling component.
        var desiredSize = base.MeasureOverride(constraint);
        if (VisualChildrenCount > 0 && GetVisualChild(0) is UIElement child && ScrollInfo is { } scrollInfo)
        {
            desiredSize = MeasureAutoScrollBars(child, scrollInfo, constraint, horizontalVisibility == ScrollBarVisibility.Auto, verticalVisibility == ScrollBarVisibility.Auto);
        }

        if (IsArrangeValid && InvalidatedMeasureFromArrange)
        {
            InvalidatedMeasureFromArrange = false;
        }

        return desiredSize;
    }

    /// <summary>Shows the automatic scroll bars the content overflows, measuring the template again for each change.</summary>
    /// <param name="child">The template root.</param>
    /// <param name="scrollInfo">The scrolling component.</param>
    /// <param name="constraint">The available size.</param>
    /// <param name="horizontalAuto">Whether the horizontal scroll bar is automatic.</param>
    /// <param name="verticalAuto">Whether the vertical scroll bar is automatic.</param>
    /// <returns>The desired size of the template root.</returns>
    private Size MeasureAutoScrollBars(UIElement child, IScrollInfo scrollInfo, Size constraint, bool horizontalAuto, bool verticalAuto)
    {
        if (!horizontalAuto && !verticalAuto)
        {
            return child.DesiredSize;
        }

        var makeHorizontalBarVisible = horizontalAuto && Overflows(scrollInfo, false);
        var makeVerticalBarVisible = verticalAuto && Overflows(scrollInfo, true);
        ShowScrollBars(child, constraint, makeHorizontalBarVisible, makeVerticalBarVisible);

        // A scroll bar that appeared takes room from the other axis, which may then overflow too.
        if (horizontalAuto && verticalAuto && makeHorizontalBarVisible != makeVerticalBarVisible)
        {
            ShowOtherScrollBar(child, scrollInfo, constraint, makeHorizontalBarVisible);
        }

        return child.DesiredSize;
    }

    /// <summary>Shows the other automatic scroll bar when the scroll bar that appeared made its axis overflow.</summary>
    /// <param name="child">The template root.</param>
    /// <param name="scrollInfo">The scrolling component.</param>
    /// <param name="constraint">The available size.</param>
    /// <param name="horizontalAppeared">Whether the horizontal scroll bar appeared, rather than the vertical one.</param>
    private void ShowOtherScrollBar(UIElement child, IScrollInfo scrollInfo, Size constraint, bool horizontalAppeared)
    {
        var makeHorizontalBarVisible2 = !horizontalAppeared && Overflows(scrollInfo, false);
        var makeVerticalBarVisible2 = horizontalAppeared && Overflows(scrollInfo, true);
        ShowScrollBars(child, constraint, makeHorizontalBarVisible2, makeVerticalBarVisible2);
    }

    /// <summary>Shows the scroll bars that have to appear and measures the template root again for them.</summary>
    /// <param name="child">The template root.</param>
    /// <param name="constraint">The available size.</param>
    /// <param name="horizontal">Whether the horizontal scroll bar appears.</param>
    /// <param name="vertical">Whether the vertical scroll bar appears.</param>
    private void ShowScrollBars(UIElement child, Size constraint, bool horizontal, bool vertical)
    {
        if (horizontal)
        {
            SetScrollBarVisibility(false, Visibility.Visible);
        }

        if (vertical)
        {
            SetScrollBarVisibility(true, Visibility.Visible);
        }

        if (!horizontal && !vertical)
        {
            return;
        }

        MeasureChildAgain(child, constraint);
    }

    /// <summary>Measures the template root again after a scroll bar appeared.</summary>
    /// <param name="child">The template root.</param>
    /// <param name="constraint">The available size.</param>
    private void MeasureChildAgain(UIElement child, Size constraint)
    {
        InChildInvalidateMeasure = true;
        child.InvalidateMeasure();
        child.Measure(constraint);
    }

    /// <summary>Records the computed visibility of a scroll bar and publishes it when it changed.</summary>
    /// <param name="vertical">Whether the scroll bar is the vertical one.</param>
    /// <param name="visibility">The visibility.</param>
    private void SetScrollBarVisibility(bool vertical, Visibility visibility)
    {
        if (vertical)
        {
            if (_scrollVisibilityY == visibility)
            {
                return;
            }

            _scrollVisibilityY = visibility;
            SetValue(ComputedVerticalScrollBarVisibilityPropertyKey, visibility);
            return;
        }

        if (_scrollVisibilityX == visibility)
        {
            return;
        }

        _scrollVisibilityX = visibility;
        SetValue(ComputedHorizontalScrollBarVisibilityPropertyKey, visibility);
    }

    /// <summary>
    /// Binds the scrolling properties of a viewer in a template to its templated parent, as WPF does before it applies the template of
    /// the viewer: the scroll bar visibilities, the content scrolling preference, deferred scrolling and the panning mode. A property the
    /// viewer already has a value for keeps it.
    /// </summary>
    private void BindToTemplatedParent()
    {
        if (TemplatedParent is not { } templatedParent || ReferenceEquals(_boundTemplatedParent, templatedParent))
        {
            return;
        }

        _boundTemplatedParent = templatedParent;
        BindToTemplatedParent(HorizontalScrollBarVisibilityProperty);
        BindToTemplatedParent(VerticalScrollBarVisibilityProperty);
        BindToTemplatedParent(CanContentScrollProperty);
        BindToTemplatedParent(IsDeferredScrollingEnabledProperty);
        BindToTemplatedParent(PanningModeProperty);
    }

    /// <summary>Binds a property of the viewer to the same property of its templated parent, unless the viewer has a value of its own.</summary>
    /// <param name="property">The property.</param>
    private void BindToTemplatedParent(DependencyProperty property)
    {
        if (HasNonDefaultValueSource(property))
        {
            return;
        }

        _ = SetBinding(property, new Binding { RelativeSource = RelativeSource.TemplatedParent, Path = new(property) });
    }
}

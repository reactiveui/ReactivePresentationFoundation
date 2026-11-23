// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ScrollViewer.cs.
namespace System.Windows.Controls;

/// <content>Keyboard, mouse wheel and mouse button input.</content>
public partial class ScrollViewer
{
    /// <summary>Whether the viewer scrolls on the mouse wheel.</summary>
    private bool _handlesMouseWheelScrolling = true;

    /// <summary>Gets the distance one mouse wheel step scrolls a scroll content presenter: the wheel scroll lines of the system, a line each.</summary>
    internal static double MouseWheelDelta => SystemParameters.WheelScrollLines * ScrollLineDelta;

    /// <summary>Gets or sets a value indicating whether the viewer scrolls on the mouse wheel; controls that scroll it themselves turn it off.</summary>
    internal bool HandlesMouseWheelScrolling { get => _handlesMouseWheelScrolling; set => _handlesMouseWheelScrolling = value; }

    /// <summary>Scrolls for a scrolling key: the arrows by a line, page up and down by a page, home and end to an edge.</summary>
    /// <param name="e">The key event.</param>
    internal void ScrollInDirection(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        var modifiers = e.KeyboardDevice.Modifiers;
        if ((modifiers & ModifierKeys.Alt) != 0)
        {
            return;
        }

        var controlDown = (modifiers & ModifierKeys.Control) != 0;
        var invertForRightToLeft = FlowDirection == FlowDirection.RightToLeft;
        Action? scroll = e.Key switch
        {
            Key.Left => invertForRightToLeft ? LineRight : LineLeft,
            Key.Right => invertForRightToLeft ? LineLeft : LineRight,
            Key.Up => LineUp,
            Key.Down => LineDown,
            Key.PageUp => PageUp,
            Key.PageDown => PageDown,
            Key.Home => controlDown ? ScrollToTop : ScrollToLeftEnd,
            Key.End => controlDown ? ScrollToBottom : ScrollToRightEnd,
            _ => null,
        };
        if (scroll is null)
        {
            return;
        }

        scroll();
        e.Handled = true;
    }

    /// <summary>
    /// Scrolls for the scrolling keys. An arrow key pressed in the content first moves the focus to the element in its direction when
    /// that element is in the viewport, and otherwise scrolls; a control whose template holds the viewer and that handles scrolling
    /// itself gets the keys instead.
    /// </summary>
    /// <param name="e">The key event.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (e.Handled || TemplatedParent is Control { HandlesScrolling: true })
        {
            return;
        }

        if (ReferenceEquals(e.OriginalSource, this))
        {
            ScrollInDirection(e);
            return;
        }

        if (e.Key is not (Key.Left or Key.Right or Key.Up or Key.Down))
        {
            ScrollInDirection(e);
            return;
        }

        if (GetTemplateChild(ScrollContentPresenterTemplateName) is not ScrollContentPresenter viewport)
        {
            ScrollInDirection(e);
            return;
        }

        MoveFocusOrScroll(e, viewport);
    }

    /// <summary>Scrolls by the mouse wheel through the scrolling component, and handles the wheel even when nothing scrolled.</summary>
    /// <param name="e">The wheel event.</param>
    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (e.Handled || !HandlesMouseWheelScrolling)
        {
            return;
        }

        if (ScrollInfo is { } scrollInfo)
        {
            ScrollByWheel(scrollInfo, e);
        }

        e.Handled = true;
    }

    /// <summary>Takes the keyboard focus when the viewer is clicked.</summary>
    /// <param name="e">The mouse event.</param>
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (Focus())
        {
            e.Handled = true;
        }

        base.OnMouseLeftButtonDown(e);
    }

    /// <summary>Scrolls the scrolling component by one wheel step in the direction of the wheel.</summary>
    /// <param name="scrollInfo">The scrolling component.</param>
    /// <param name="e">The wheel event.</param>
    private static void ScrollByWheel(Primitives.IScrollInfo scrollInfo, MouseWheelEventArgs e)
    {
        // RPF reports a horizontal wheel or tilt in the same event; WPF has no horizontal wheel handling in ScrollViewer.
        if (e.IsHorizontal)
        {
            if (e.Delta < 0)
            {
                scrollInfo.MouseWheelLeft();
            }
            else
            {
                scrollInfo.MouseWheelRight();
            }

            return;
        }

        if (e.Delta < 0)
        {
            scrollInfo.MouseWheelDown();
        }
        else
        {
            scrollInfo.MouseWheelUp();
        }
    }

    /// <summary>Gets the root of the visual tree of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The root, or null when the element is not a visual.</returns>
    private static Visual? GetVisualRoot(DependencyObject? element)
    {
        var visual = element as Visual;
        while (visual?.ParentVisual is { } parent)
        {
            visual = parent;
        }

        return visual;
    }

    /// <summary>Gets the bounds of an element in the coordinates of its visual root.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The bounds, or empty when the element is not a visual.</returns>
    private static Rect GetRectangle(DependencyObject element)
    {
        if (element is not UIElement visual)
        {
            return Rect.Empty;
        }

        var origin = ScrollMetrics.OffsetWithin(GetVisualRoot(visual)!, visual);
        return new(origin.X, origin.Y, visual.RenderSize.Width, visual.RenderSize.Height);
    }

    /// <summary>Moves the focus to the element in the direction of an arrow key when it is in the viewport, scrolling to reach it otherwise.</summary>
    /// <param name="e">The key event.</param>
    /// <param name="viewport">The scroll content presenter of the template.</param>
    private void MoveFocusOrScroll(KeyEventArgs e, ScrollContentPresenter viewport)
    {
        var direction = e.Key switch
        {
            Key.Left => FocusNavigationDirection.Left,
            Key.Right => FocusNavigationDirection.Right,
            Key.Up => FocusNavigationDirection.Up,
            _ => FocusNavigationDirection.Down,
        };
        var focusedElement = Keyboard.FocusedElement as DependencyObject;
        var predictedFocus = IsInViewport(viewport, focusedElement)
            ? focusedElement switch
            {
                UIElement element => element.PredictFocus(direction),
                ContentElement content => content.PredictFocus(direction),
                _ => null,
            }
            : viewport.PredictFocus(direction);
        if (predictedFocus is null)
        {
            ScrollInDirection(e);
            return;
        }

        if (IsInViewport(viewport, predictedFocus))
        {
            _ = ((IInputElement)predictedFocus).Focus();
            e.Handled = true;
            return;
        }

        ScrollInDirection(e);
        UpdateLayout();
        if (!IsInViewport(viewport, predictedFocus))
        {
            return;
        }

        _ = ((IInputElement)predictedFocus).Focus();
    }

    /// <summary>Tells whether an element is in the viewport: in its visual tree, or in a popup of it, and inside its bounds.</summary>
    /// <param name="scp">The scroll content presenter.</param>
    /// <param name="element">The element.</param>
    /// <returns>Whether the element intersects the viewport.</returns>
    private bool IsInViewport(ScrollContentPresenter scp, DependencyObject? element)
    {
        var baseRoot = GetVisualRoot(scp);
        var elementRoot = GetVisualRoot(element);
        while (!ReferenceEquals(baseRoot, elementRoot))
        {
            // An element in a popup is under the logical parent of the root of the popup.
            if (elementRoot is not FrameworkElement root || root.Parent is not { } parent)
            {
                return false;
            }

            element = parent;
            elementRoot = GetVisualRoot(element);
        }

        return element is not null && GetRectangle(scp).IntersectsWith(GetRectangle(element));
    }
}

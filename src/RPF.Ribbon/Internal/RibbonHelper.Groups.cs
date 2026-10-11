// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonHelper.cs.
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using MS.Internal;
using Microsoft.Windows.Controls;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Holds the behavior the ribbon controls share: the star layout and the drop down helpers of the ribbon groups.</summary>
internal static partial class RibbonHelper
{
    /// <summary>Determines whether an element is a star layout manager.</summary>
    /// <param name="d">The element.</param>
    /// <returns>Whether the element supports star layout.</returns>
    internal static bool IsISupportStarLayout(DependencyObject d) => d is ISupportStarLayout;

    /// <summary>Registers a star layout provider with the star layout manager among its visual ancestors, and withdraws it from the one it left.</summary>
    /// <param name="starLayoutProvider">The provider.</param>
    internal static void InitializeStarLayoutManager(DependencyObject starLayoutProvider)
    {
        var starLayoutManager = TreeHelper.FindVisualAncestor(starLayoutProvider, IsISupportStarLayout) as ISupportStarLayout;
        if (starLayoutProvider is not IContainsStarLayoutManager container)
        {
            return;
        }

        var provider = (IProvideStarLayoutInfoBase)starLayoutProvider;
        if (starLayoutManager is null)
        {
            container.StarLayoutManager?.UnregisterStarLayoutProvider(provider);
            container.StarLayoutManager = null;
            return;
        }

        if (!ReferenceEquals(starLayoutManager, container.StarLayoutManager))
        {
            container.StarLayoutManager?.UnregisterStarLayoutProvider(provider);
            starLayoutManager.RegisterStarLayoutProvider(provider);
            container.StarLayoutManager = starLayoutManager;
        }

        // A star layout provider measured outside its manager is only laid out correctly by the two pass drill of the manager, so the manager measures again.
        (starLayoutManager as UIElement)?.InvalidateMeasure();
    }

    /// <summary>Tells whether a title is the content tooltip of the first visual child of a control.</summary>
    /// <param name="visualChild">The first visual child of the control.</param>
    /// <param name="content">The content that is shown as the tooltip.</param>
    /// <returns>Whether the child has a ribbon tooltip titled with the content.</returns>
    internal static bool GetIsContentTooltip(FrameworkElement visualChild, object content) =>
        content is not null && visualChild?.ToolTip is RibbonToolTip ribbonToolTip && content.Equals(ribbonToolTip.Title);

    /// <summary>Shows the content of a control as the tooltip of its first visual child, or removes that tooltip.</summary>
    /// <param name="element">The control.</param>
    /// <param name="visualChild">The first visual child of the control.</param>
    /// <param name="content">The content that is shown as the tooltip.</param>
    /// <param name="value">Whether the tooltip is shown.</param>
    internal static void SetContentAsToolTip(FrameworkElement element, FrameworkElement visualChild, object content, bool value)
    {
        if (visualChild is null)
        {
            return;
        }

        if (!value || element.ToolTip is not null || content is null)
        {
            visualChild.ToolTip = null;
            return;
        }

        if (visualChild.ToolTip is RibbonToolTip current && current.Title == content.ToString())
        {
            return;
        }

        visualChild.ToolTip = new RibbonToolTip { Title = content.ToString() };
    }

    /// <summary>Tells whether a window handle belongs to the same dispatcher as an element.</summary>
    /// <param name="hwnd">The window handle.</param>
    /// <param name="element">The element.</param>
    /// <returns>Whether the window is one of the application.</returns>
    internal static bool IsOurWindow(IntPtr hwnd, DependencyObject element) =>
        hwnd != IntPtr.Zero && HwndSource.FromHwnd(hwnd) is { } hwndSource && ReferenceEquals(hwndSource.Dispatcher, element.Dispatcher);

    /// <summary>Tells whether the mouse is over an element.</summary>
    /// <param name="element">The element, or null.</param>
    /// <returns>Whether the position of the mouse lies in the element.</returns>
    internal static bool IsMousePhysicallyOver(UIElement element)
    {
        if (element is null)
        {
            return false;
        }

        var position = Mouse.GetPosition(element);
        return DoubleUtil.GreaterThan(position.X, 0.0)
            && DoubleUtil.GreaterThan(position.Y, 0.0)
            && DoubleUtil.LessThanOrClose(position.X, element.RenderSize.Width)
            && DoubleUtil.LessThanOrClose(position.Y, element.RenderSize.Height);
    }

    /// <summary>Tells whether the mouse capture is in an element or in one of its visual descendants.</summary>
    /// <param name="element">The element, or null.</param>
    /// <returns>Whether the capture is in the visual subtree.</returns>
    internal static bool IsCaptureInVisualSubtree(UIElement element) =>
        element is not null && Mouse.Captured is not null && (ReferenceEquals(Mouse.Captured, element) || TreeHelper.IsVisualAncestorOf(element, Mouse.Captured as DependencyObject));

    /// <summary>Gets the child of a popup.</summary>
    /// <param name="popup">The popup, or null.</param>
    /// <returns>The child, or null when there is no popup.</returns>
    internal static UIElement TryGetChild(Popup popup) => popup?.Child;

    /// <summary>Coerces a property of an element later, at the input priority.</summary>
    /// <param name="element">The element.</param>
    /// <param name="property">The property.</param>
    internal static void DelayCoerceProperty(DependencyObject element, DependencyProperty property) =>
        _ = element.Dispatcher.InvokeAsync(() => element.CoerceValue(property), DispatcherPriority.Input);

    /// <summary>Closes the drop down when the mouse capture is lost to something outside it, and takes the capture back when it is lost inside it.</summary>
    /// <param name="element">The element that hosts the drop down.</param>
    /// <param name="e">The event data.</param>
    /// <param name="getter">Gets whether the drop down is open.</param>
    /// <param name="setter">Opens or closes the drop down.</param>
    /// <param name="targetCapture">The element that takes the capture while the drop down is open.</param>
    /// <param name="targetFocus">The element that takes the focus while the drop down is open.</param>
    internal static void HandleLostMouseCapture(
        UIElement element,
        MouseEventArgs e,
        Func<bool> getter,
        Action<bool> setter,
        UIElement targetCapture,
        UIElement targetFocus)
    {
        if (!getter() || targetCapture is null)
        {
            return;
        }

        var capturedHwnd = IntPtr.Zero;
        var isOurWindowCaptured = false;
        if (Mouse.Captured is null)
        {
            // Losing the capture to a window of another application closes all the popups.
            capturedHwnd = GetNativeCapture();
            if (capturedHwnd != IntPtr.Zero && !(isOurWindowCaptured = IsOurWindow(capturedHwnd, element)))
            {
                element.RaiseEvent(new RibbonDismissPopupEventArgs());
                e.Handled = true;
                return;
            }
        }

        if (ReferenceEquals(e.OriginalSource, targetCapture))
        {
            HandleTargetLostCapture(e, setter, targetCapture, targetFocus, capturedHwnd, isOurWindowCaptured);
            return;
        }

        if (!IsAncestorOf(targetCapture, e.OriginalSource as DependencyObject))
        {
            return;
        }

        HandleDescendantLostCapture(e, setter, targetCapture, targetFocus);
    }

    /// <summary>Dismisses the popups the mouse is not over when the mouse is pressed outside the element that has the capture.</summary>
    /// <param name="sender">The element that handles the event.</param>
    /// <param name="e">The event data.</param>
    /// <param name="alternateCaptureHost">The element, besides the sender, whose subtree may hold the capture.</param>
    internal static void HandleClickThrough(object sender, MouseButtonEventArgs e, UIElement alternateCaptureHost)
    {
        if (e.ChangedButton is not (MouseButton.Left or MouseButton.Right))
        {
            return;
        }

        // The element with the leaf popup raises the event: the one whose subtree holds the capture.
        var element = sender as UIElement;
        if (!IsCaptureInVisualSubtree(element) && !IsCaptureInVisualSubtree(alternateCaptureHost))
        {
            return;
        }

        var source = Mouse.Captured as UIElement ?? element;
        source?.RaiseEvent(new RibbonDismissPopupEventArgs(RibbonDismissPopupMode.MousePhysicallyNotOver));
    }

    /// <summary>Closes a drop down when a request to dismiss the popups reaches it, unless the request is cancelled or the mouse is over it.</summary>
    /// <param name="e">The event data.</param>
    /// <param name="setter">Opens or closes the drop down.</param>
    /// <param name="cancelPredicate">Tells whether the source of the request keeps the drop down open.</param>
    /// <param name="mouseOverTarget">The element the mouse may be over.</param>
    /// <param name="alternateMouseOverTarget">The other element the mouse may be over.</param>
    internal static void HandleDismissPopup(
        RibbonDismissPopupEventArgs e,
        Action<bool> setter,
        Predicate<DependencyObject> cancelPredicate,
        UIElement mouseOverTarget,
        UIElement alternateMouseOverTarget)
    {
        if (cancelPredicate(e.OriginalSource as DependencyObject))
        {
            e.Handled = true;
            return;
        }

        // The mode always dismisses; the other modes spare a popup the mouse is over.
        if (e.DismissMode == RibbonDismissPopupMode.Always || (!IsMousePhysicallyOver(mouseOverTarget) && !IsMousePhysicallyOver(alternateMouseOverTarget)))
        {
            setter(false);
            return;
        }

        e.Handled = true;
    }

    /// <summary>Gives the focus and the capture to the elements of a drop down later, when it is still open.</summary>
    /// <param name="element">The element that hosts the drop down.</param>
    /// <param name="getter">Gets whether the drop down is open.</param>
    /// <param name="targetCapture">The element that takes the capture.</param>
    /// <param name="targetFocus">The element that takes the focus.</param>
    internal static void AsyncSetFocusAndCapture(UIElement element, Func<bool> getter, UIElement targetCapture, UIElement targetFocus) =>
        _ = element.Dispatcher.InvokeAsync(
            () =>
            {
                if (!getter())
                {
                    return;
                }

                if (targetFocus is { IsKeyboardFocusWithin: false })
                {
                    _ = targetFocus.Focus();
                }

                if (targetCapture is null || (Mouse.Captured is not null && IsCaptureInSubtree(targetCapture)))
                {
                    return;
                }

                _ = Mouse.Capture(targetCapture, CaptureMode.SubTree);
            },
            DispatcherPriority.Input);

    /// <summary>Moves the focus and the capture into a drop down that opens, and gives them up when it closes.</summary>
    /// <param name="element">The element that hosts the drop down.</param>
    /// <param name="getter">Gets whether the drop down is open.</param>
    /// <param name="targetCapture">The element that takes the capture.</param>
    /// <param name="targetFocus">The element that takes the focus.</param>
    internal static void HandleIsDropDownChanged(UIElement element, Func<bool> getter, UIElement targetCapture, UIElement targetFocus)
    {
        if (targetCapture is null && targetFocus is null)
        {
            return;
        }

        if (getter())
        {
            AsyncSetFocusAndCapture(element, getter, targetCapture, targetFocus);
            return;
        }

        RestoreFocusAndCapture(targetCapture, targetFocus);
    }

    /// <summary>Handles the keys that open and close a drop down.</summary>
    /// <param name="sender">The element that hosts the drop down.</param>
    /// <param name="e">The event data.</param>
    /// <param name="getter">Gets whether the drop down is open.</param>
    /// <param name="setter">Opens or closes the drop down.</param>
    /// <param name="targetFocusOnFalse">The element that takes the focus when a key closes the drop down, or null.</param>
    /// <param name="targetFocusContainerOnTrue">The element whose first focusable descendant takes the focus when F4 opens the drop down, or null.</param>
    internal static void HandleDropDownKeyDown(
        object sender,
        KeyEventArgs e,
        Func<bool> getter,
        Action<bool> setter,
        UIElement targetFocusOnFalse,
        UIElement targetFocusContainerOnTrue)
    {
        if (e.Key == Key.Escape)
        {
            HandleEscapeKeyDown(e, getter, setter, targetFocusOnFalse);
            return;
        }

        if (e.Key == Key.System)
        {
            HandleSystemKeyDown(sender, e, getter);
            return;
        }

        if (e.Key != Key.F4)
        {
            return;
        }

        HandleF4KeyDown(e, getter, setter, targetFocusOnFalse, targetFocusContainerOnTrue);
    }

    /// <summary>Gets the window that has the mouse capture on the native side.</summary>
    /// <returns>The window handle; zero where the operating system does not report one.</returns>
    private static IntPtr GetNativeCapture() => OperatingSystem.IsWindows() ? NativeMethods.GetCapture() : IntPtr.Zero;

    /// <summary>Takes the capture back, and the focus with it.</summary>
    /// <param name="targetCapture">The element that takes the capture.</param>
    /// <param name="targetFocus">The element that takes the focus.</param>
    /// <returns>Whether the element has the capture.</returns>
    private static bool ReacquireCapture(UIElement targetCapture, UIElement targetFocus)
    {
        var success = Mouse.Capture(targetCapture, CaptureMode.SubTree);
        if (success && targetFocus is { IsKeyboardFocusWithin: false })
        {
            _ = targetFocus.Focus();
        }

        return success;
    }

    /// <summary>Handles the loss of the capture of the element that takes it while a drop down is open.</summary>
    /// <param name="e">The event data.</param>
    /// <param name="setter">Opens or closes the drop down.</param>
    /// <param name="targetCapture">The element that takes the capture.</param>
    /// <param name="targetFocus">The element that takes the focus.</param>
    /// <param name="capturedHwnd">The window that has the capture on the native side.</param>
    /// <param name="isOurWindowCaptured">Whether that window is one of the application.</param>
    private static void HandleTargetLostCapture(
        MouseEventArgs e,
        Action<bool> setter,
        UIElement targetCapture,
        UIElement targetFocus,
        IntPtr capturedHwnd,
        bool isOurWindowCaptured)
    {
        if (Mouse.Captured is not null)
        {
            if (!IsAncestorOf(targetCapture, Mouse.Captured as DependencyObject))
            {
                setter(false);
            }

            return;
        }

        // Without an active source and a foreign capture the mouse left the window: take the capture and the focus back.
        if (Mouse.PrimaryDevice.ActiveSource is null && (capturedHwnd == IntPtr.Zero || isOurWindowCaptured))
        {
            if (!ReacquireCapture(targetCapture, targetFocus))
            {
                setter(false);
            }

            e.Handled = true;
            return;
        }

        setter(false);
    }

    /// <summary>Handles the loss of the capture of a descendant of the element that takes it while a drop down is open.</summary>
    /// <param name="e">The event data.</param>
    /// <param name="setter">Opens or closes the drop down.</param>
    /// <param name="targetCapture">The element that takes the capture.</param>
    /// <param name="targetFocus">The element that takes the focus.</param>
    private static void HandleDescendantLostCapture(MouseEventArgs e, Action<bool> setter, UIElement targetCapture, UIElement targetFocus)
    {
        if (Mouse.Captured is not null)
        {
            // A capture that moved out of the subtree closes the drop down.
            if (!IsCaptureInSubtree(targetCapture))
            {
                setter(false);
            }

            return;
        }

        if (!ReacquireCapture(targetCapture, targetFocus))
        {
            setter(false);
        }

        e.Handled = true;
    }

    /// <summary>Handles Escape, which closes the drop down.</summary>
    /// <param name="e">The event data.</param>
    /// <param name="getter">Gets whether the drop down is open.</param>
    /// <param name="setter">Opens or closes the drop down.</param>
    /// <param name="targetFocusOnFalse">The element that takes the focus when the key closes the drop down, or null.</param>
    private static void HandleEscapeKeyDown(KeyEventArgs e, Func<bool> getter, Action<bool> setter, UIElement targetFocusOnFalse)
    {
        if (!getter())
        {
            return;
        }

        setter(false);
        e.Handled = true;
        _ = targetFocusOnFalse?.Focus();
    }

    /// <summary>Handles the system keys that dismiss the popups: Alt and F10.</summary>
    /// <param name="sender">The element that hosts the drop down.</param>
    /// <param name="e">The event data.</param>
    /// <param name="getter">Gets whether the drop down is open.</param>
    private static void HandleSystemKeyDown(object sender, KeyEventArgs e, Func<bool> getter)
    {
        var isAlt = e.SystemKey is Key.LeftAlt or Key.RightAlt;
        if (!(KeyTipService.Current.State != KeyTipService.KeyTipState.Enabled && isAlt) && e.SystemKey != Key.F10)
        {
            return;
        }

        if (!getter() || sender is not UIElement element)
        {
            return;
        }

        element.RaiseEvent(new RibbonDismissPopupEventArgs());
        e.Handled = true;
    }

    /// <summary>Handles F4, which opens and closes the drop down.</summary>
    /// <param name="e">The event data.</param>
    /// <param name="getter">Gets whether the drop down is open.</param>
    /// <param name="setter">Opens or closes the drop down.</param>
    /// <param name="targetFocusOnFalse">The element that takes the focus when the key closes the drop down, or null.</param>
    /// <param name="targetFocusContainerOnTrue">The element whose first focusable descendant takes the focus when the key opens the drop down, or null.</param>
    private static void HandleF4KeyDown(KeyEventArgs e, Func<bool> getter, Action<bool> setter, UIElement targetFocusOnFalse, UIElement targetFocusContainerOnTrue)
    {
        if (getter())
        {
            setter(false);
            e.Handled = true;
            _ = targetFocusOnFalse?.Focus();
        }
        else
        {
            setter(true);
            if (targetFocusContainerOnTrue is not null)
            {
                _ = targetFocusContainerOnTrue.Dispatcher.InvokeAsync(
                    () => targetFocusContainerOnTrue.MoveFocus(new(FocusNavigationDirection.First)),
                    DispatcherPriority.Input);
            }

            e.Handled = true;
        }

        // The active key tip scope cannot be changed here, so the key tips are dismissed.
        KeyTipService.DismissKeyTips();
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/Hyperlink.cs.
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Navigation;
using MS.Internal.AppModel;
using Path = System.Windows.Shapes.Path;

#nullable disable annotations
namespace System.Windows.Documents;

/// <content>Navigation shared by hyperlinks and the elements that carry FixedPage.NavigateUri.</content>
public partial class Hyperlink
{
    /// <summary>Identifies the request of an element with a destination to show it in the status bar of the host, which bubbles up from the element.</summary>
    internal static readonly RoutedEvent RequestSetStatusBarEvent = EventManager.RegisterRoutedEvent("RequestSetStatusBar", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(Hyperlink));

    /// <summary>Marks that the primary button was pressed on an element and a release over it navigates.</summary>
    private static readonly DependencyProperty IsHyperlinkPressedProperty = DependencyProperty.Register(
        "IsHyperlinkPressed",
        typeof(bool),
        typeof(Hyperlink),
        new FrameworkPropertyMetadata(false));

    /// <summary>Applies a changed NavigateUri by wiring the pseudo-hyperlink elements.</summary>
    /// <param name="d">The element whose destination changed.</param>
    /// <param name="e">The change.</param>
    internal static void OnNavigateUriChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // Path, Canvas, Glyphs and FixedPage behave as pseudo-hyperlinks; Hyperlink has its own instance handlers for the keyboard and the button.
        if (d is not IInputElement element || e.NewValue is null || d is not (Path or Canvas or Glyphs or FixedPage or Hyperlink))
        {
            return;
        }

        SetUpNavigationEventHandlers(element);
        if (d is FrameworkElement frameworkElement)
        {
            frameworkElement.Cursor = Cursors.Hand;
        }
    }

    /// <summary>Accepts every proposed destination because the WPF spoofing countermeasure is off by default.</summary>
    /// <param name="d">The element whose destination is coerced.</param>
    /// <param name="value">The proposed destination.</param>
    /// <returns>The unchanged destination.</returns>
    internal static object CoerceNavigateUri(DependencyObject d, object value) => value;

    /// <summary>Resolves the destination of a clicked element and raises the navigation request.</summary>
    /// <param name="element">The element that carries the destination.</param>
    /// <param name="targetUri">The destination.</param>
    /// <param name="targetWindow">The target name.</param>
    internal static void RaiseNavigate(IInputElement element, Uri targetUri, string targetWindow)
    {
        if (targetUri is null)
        {
            return;
        }

        NavigateToUri(element, targetUri, targetWindow);
    }

    /// <summary>Hooks the keyboard and mouse handlers of an element that has a destination.</summary>
    /// <param name="element">The element.</param>
    private static void SetUpNavigationEventHandlers(IInputElement element)
    {
        // Hyperlink handles the keyboard and the button in its own overrides, so only the other elements get those handlers.
        if (element is not Hyperlink)
        {
            SetUpEventHandler(element, UIElement.KeyDownEvent, new KeyEventHandler(OnKeyDown));
            SetUpEventHandler(element, UIElement.MouseLeftButtonDownEvent, new MouseButtonEventHandler(OnMouseLeftButtonDown));
            SetUpEventHandler(element, UIElement.MouseLeftButtonUpEvent, new MouseButtonEventHandler(OnMouseLeftButtonUp));
        }

        SetUpEventHandler(element, UIElement.MouseEnterEvent, new MouseEventHandler(OnMouseEnter));
        SetUpEventHandler(element, UIElement.MouseLeaveEvent, new MouseEventHandler(OnMouseLeave));
    }

    /// <summary>Adds a handler once by removing any earlier registration first.</summary>
    /// <param name="element">The element.</param>
    /// <param name="routedEvent">The event.</param>
    /// <param name="handler">The handler.</param>
    private static void SetUpEventHandler(IInputElement element, RoutedEvent routedEvent, Delegate handler)
    {
        element.RemoveHandler(routedEvent, handler);
        element.AddHandler(routedEvent, handler);
    }

    /// <summary>Selects the destination property that matches the element kind.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The Hyperlink or the FixedPage destination property.</returns>
    private static DependencyProperty GetNavigateUriProperty(object element) => element is Hyperlink ? NavigateUriProperty : FixedPage.NavigateUriProperty;

    /// <summary>Navigates when the Enter key is pressed on an element with a destination.</summary>
    /// <param name="sender">The element.</param>
    /// <param name="e">The key data.</param>
    private static void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Handled || e.Key != Key.Enter)
        {
            return;
        }

        DispatchNavigation(sender);
        e.Handled = true;
    }

    /// <summary>Takes focus and capture and records the pressed state.</summary>
    /// <param name="sender">The element.</param>
    /// <param name="e">The mouse button data.</param>
    private static void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        var element = (IInputElement)sender;
        _ = element.Focus();
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            _ = Mouse.Capture(element);
            if (element.IsMouseCaptured)
            {
                ((DependencyObject)sender).SetValue(IsHyperlinkPressedProperty, true);
            }
        }

        e.Handled = true;
    }

    /// <summary>Releases capture and navigates when the release happens over the pressed element.</summary>
    /// <param name="sender">The element.</param>
    /// <param name="e">The mouse button data.</param>
    private static void OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        var element = (IInputElement)sender;
        var dp = (DependencyObject)sender;
        if (element.IsMouseCaptured)
        {
            element.ReleaseMouseCapture();
        }

        if ((bool)dp.GetValue(IsHyperlinkPressedProperty))
        {
            dp.SetValue(IsHyperlinkPressedProperty, false);
            if (element.IsMouseOver)
            {
                DispatchNavigation(sender);
            }
        }

        e.Handled = true;
    }

    /// <summary>Asks the host to show the destination of the element in its status bar.</summary>
    /// <param name="sender">The element.</param>
    /// <param name="e">The mouse data.</param>
    private static void OnMouseEnter(object sender, MouseEventArgs e)
    {
        var element = (IInputElement)sender;
        element.RaiseEvent(new RequestSetStatusBarEventArgs((Uri)((DependencyObject)sender).GetValue(GetNavigateUriProperty(element))));
    }

    /// <summary>Asks the host to clear its status bar when the pointer is no longer over the element.</summary>
    /// <param name="sender">The element.</param>
    /// <param name="e">The mouse data.</param>
    private static void OnMouseLeave(object sender, MouseEventArgs e)
    {
        if (!((IInputElement)sender).IsMouseOver)
        {
            ClearStatusBar(sender);
        }
    }

    /// <summary>Asks the host to clear its status bar.</summary>
    /// <param name="sender">The element that asked to show its destination.</param>
    private static void ClearStatusBar(object sender) => ((IInputElement)sender).RaiseEvent(RequestSetStatusBarEventArgs.Clear);

    /// <summary>Clicks a hyperlink, or navigates for the other elements.</summary>
    /// <param name="sender">The element.</param>
    private static void DispatchNavigation(object sender)
    {
        if (sender is Hyperlink hyperlink)
        {
            hyperlink.OnClick();
        }
        else
        {
            DoNavigation(sender);
        }
    }

    /// <summary>Reads the destination and target of an element and requests navigation.</summary>
    /// <param name="sender">The element.</param>
    private static void DoNavigation(object sender)
    {
        var element = (IInputElement)sender;
        var owner = (DependencyObject)sender;
        var inputUri = (Uri)owner.GetValue(GetNavigateUriProperty(element));
        var targetWindow = (string)owner.GetValue(TargetNameProperty);
        RaiseNavigate(element, inputUri, targetWindow);
    }

    /// <summary>Raises the request and, when nothing handles it, navigates the host's navigation service.</summary>
    /// <param name="sourceElement">The element that carries the destination.</param>
    /// <param name="targetUri">The destination.</param>
    /// <param name="targetWindow">The target name.</param>
    private static void NavigateToUri(IInputElement sourceElement, Uri targetUri, string targetWindow)
    {
        ((DependencyObject)sourceElement).VerifyAccess();

        // FixedPage keeps its original link resolution, which turns same-document links into fragments.
        if (sourceElement is not Hyperlink)
        {
            targetUri = FixedPage.GetLinkUri(sourceElement, targetUri);
        }

        var navigateArgs = new RequestNavigateEventArgs(targetUri, targetWindow) { Source = sourceElement };
        sourceElement.RaiseEvent(navigateArgs);
        if (navigateArgs.Handled)
        {
            // The status bar still shows the destination after navigation: it is cleared once the call stack is unwound.
            _ = ((DependencyObject)sourceElement).Dispatcher.BeginInvoke(() => ClearStatusBar(sourceElement), System.Windows.Threading.DispatcherPriority.Send);
            return;
        }

        if (targetUri is null)
        {
            return;
        }

        _ = NavigationService.GetNavigationService((DependencyObject)sourceElement)?.Navigate(targetUri);
    }
}

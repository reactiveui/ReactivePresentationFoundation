// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace System.Windows;

/// <summary>Provides WPF-compatible requests for revealing framework elements.</summary>
public partial class FrameworkElement
{
    /// <summary>Identifies the bubbling request to reveal a descendant.</summary>
#nullable disable annotations
    public static readonly RoutedEvent RequestBringIntoViewEvent =
#nullable restore annotations
        EventManager.RegisterRoutedEvent(
            nameof(RequestBringIntoView),
            RoutingStrategy.Bubble,
            typeof(RequestBringIntoViewEventHandler),
            typeof(FrameworkElement));

    /// <summary>Occurs when this element requests that its visual region become visible.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Pinned WPF metadata requires the canonical RequestBringIntoViewEventHandler delegate identity.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Pinned WPF metadata requires the canonical RequestBringIntoViewEventHandler delegate identity.")]
#nullable disable annotations
    public event RequestBringIntoViewEventHandler RequestBringIntoView
#nullable restore annotations
    {
        add => AddHandler(RequestBringIntoViewEvent, value);
        remove => RemoveHandler(RequestBringIntoViewEvent, value);
    }

    /// <summary>Requests that the complete element become visible within scrollable ancestors.</summary>
    public void BringIntoView() => BringIntoView(Rect.Empty);

    /// <summary>Requests that one element-relative rectangle become visible within scrollable ancestors.</summary>
    /// <param name="targetRectangle">The element-relative rectangle, or Empty for the complete element.</param>
    public void BringIntoView(Rect targetRectangle)
    {
        VerifyAccess();
        RaiseEvent(new RequestBringIntoViewEventArgs(this, targetRectangle) { RoutedEvent = RequestBringIntoViewEvent });
    }

    /// <inheritdoc/>
    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnGotKeyboardFocus(e);
        if (!ReferenceEquals(e.OriginalSource, this))
        {
            return;
        }

        BringIntoView();
    }
}

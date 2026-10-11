// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary>Provides button base behavior.</summary>
public class ButtonBase : ContentControl
{
    /// <summary>Stores the click event.</summary>
    public static readonly RoutedEvent ClickEvent = new(nameof(Click));

    /// <summary>Notifies subscribers when the routed click event reaches this button.</summary>
    public event EventHandler<RoutedEventArgs> Click { add => AddHandler(ClickEvent, value); remove => RemoveHandler(ClickEvent, value); }

    /// <summary>Observes click events using the routed-event subscription lifetime.</summary>
    /// <returns>The operation result.</returns>
    public IObservable<RoutedEventArgs> ObserveClick() => ObserveEvent(ClickEvent);
}

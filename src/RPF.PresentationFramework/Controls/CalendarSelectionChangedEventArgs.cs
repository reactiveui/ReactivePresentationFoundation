// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Adapts the calendar family's generic selection delegates to routed dispatch.</summary>
internal sealed class CalendarSelectionChangedEventArgs : SelectionChangedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="CalendarSelectionChangedEventArgs"/> class.</summary>
    /// <param name="routedEvent">The routedEvent value.</param>
    /// <param name="removedItems">The removedItems value.</param>
    /// <param name="addedItems">The addedItems value.</param>
    internal CalendarSelectionChangedEventArgs(RoutedEvent routedEvent, IList removedItems, IList addedItems)
        : base(routedEvent, removedItems, addedItems)
    {
    }

    /// <inheritdoc/>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        if (genericHandler is EventHandler<SelectionChangedEventArgs> handler)
        {
            handler(genericTarget, this);
        }
        else
        {
            base.InvokeEventHandler(genericHandler, genericTarget);
        }
    }
}

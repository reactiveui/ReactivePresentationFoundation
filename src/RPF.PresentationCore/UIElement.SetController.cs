// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace System.Windows;

/// <content>Lets another element answer for the position of this element in a set.</content>
public partial class UIElement
{
    /// <summary>Holds the controllers of the few elements that have one, without keeping either element alive.</summary>
    private static readonly ConditionalWeakTable<UIElement, WeakReference<UIElement>> SetControllers = [];

    /// <summary>
    /// Gets or sets the element UI Automation asks for the position of this element in its set and for the size of that set, when this
    /// element has neither. An item that is shown inside a container of its own, such as a control in a ribbon group, names that container.
    /// </summary>
    internal UIElement? PositionAndSizeOfSetController
    {
        get => SetControllers.TryGetValue(this, out var reference) && reference.TryGetTarget(out var controller) ? controller : null;
        set
        {
            _ = SetControllers.Remove(this);
            if (value is null)
            {
                return;
            }

            SetControllers.Add(this, new(value));
        }
    }
}

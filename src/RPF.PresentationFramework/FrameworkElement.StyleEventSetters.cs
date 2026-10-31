// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Attaches the handlers declared by the style applied to a framework element.</summary>
public partial class FrameworkElement
{
    /// <summary>Retains the event setters collected from the selected style.</summary>
    private readonly List<EventSetter> _styleEventSetters = [];

    /// <summary>Retains the event setters whose handlers are currently attached for the selected style.</summary>
    private readonly List<EventSetter> _attachedStyleEventSetters = [];

    /// <summary>Replaces the handlers attached by the selected style when its event setters change.</summary>
    private void ApplyStyleEventSetters()
    {
        if (_styleEventSetters.SequenceEqual(_attachedStyleEventSetters))
        {
            return;
        }

        foreach (var setter in _attachedStyleEventSetters)
        {
            RemoveHandler(setter.Event, setter.Handler);
        }

        _attachedStyleEventSetters.Clear();
        foreach (var setter in _styleEventSetters)
        {
            AddHandler(setter.Event, setter.Handler, setter.HandledEventsToo);
            _attachedStyleEventSetters.Add(setter);
        }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace RPF.Presentation.Tests;

/// <summary>A type that announces every change of its static properties through one event, as WPF's convention for static property bindings asks.</summary>
public static class StaticSharedEventHolder
{
    /// <summary>The title.</summary>
    private static string _title = string.Empty;

    /// <summary>The handlers of the event.</summary>
    private static EventHandler<PropertyChangedEventArgs>? _changed;

    /// <summary>Occurs when a static property changes.</summary>
    public static event EventHandler<PropertyChangedEventArgs>? StaticPropertyChanged
    {
        add
        {
            _changed += value;
            Listeners++;
        }

        remove
        {
            _changed -= value;
            Listeners--;
        }
    }

    /// <summary>Gets or sets the title.</summary>
    public static string Title
    {
        get => _title;
        set
        {
            _title = value;
            _changed?.Invoke(null, new(nameof(Title)));
        }
    }

    /// <summary>Gets the number of handlers of the event.</summary>
    public static int Listeners { get; private set; }
}

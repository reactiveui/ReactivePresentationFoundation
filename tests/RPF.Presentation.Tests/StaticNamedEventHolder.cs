// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>A type that announces the change of a static property through an event named after it, as WPF's convention for static property bindings allows.</summary>
public static class StaticNamedEventHolder
{
    /// <summary>The count.</summary>
    private static int _count;

    /// <summary>Occurs when the count changes.</summary>
    public static event EventHandler? CountChanged;

    /// <summary>Gets or sets the count.</summary>
    public static int Count
    {
        get => _count;
        set
        {
            _count = value;
            CountChanged?.Invoke(null, EventArgs.Empty);
        }
    }
}

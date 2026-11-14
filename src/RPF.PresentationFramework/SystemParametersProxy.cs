// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows;

/// <summary>
/// Mirrors the system parameters that can change in an object the triggers of the default styles can bind to. WPF's themes bind to the
/// static properties of <see cref="SystemParameters"/> by name; this object has the same values as instance properties, is registered
/// for property lookup without reflection, and belongs to no thread, so that one style serves the controls of every thread.
/// </summary>
internal sealed class SystemParametersProxy : INotifyPropertyChanged
{
    /// <summary>Initializes a new instance of the <see cref="SystemParametersProxy"/> class.</summary>
    private SystemParametersProxy() => RPF.RuntimeTypeRegistry.RegisterPropertyLookup(typeof(SystemParametersProxy));

    /// <summary>Occurs when a system parameter changes; each listener is called on the thread it subscribed on.</summary>
    public event PropertyChangedEventHandler? PropertyChanged
    {
        add => SystemParameterChanges.Add(value, this);
        remove => SystemParameterChanges.Remove(value);
    }

    /// <summary>Gets the only instance.</summary>
    public static SystemParametersProxy Instance { get; } = new();

    /// <summary>Gets a value indicating whether the user asked the desktop for high contrast.</summary>
    public bool HighContrast => SystemParameters.HighContrast;

    /// <summary>Creates a binding to the high contrast setting for a trigger of a style or a template.</summary>
    /// <returns>The binding.</returns>
    internal static Data.Binding CreateHighContrastBinding() => new(nameof(HighContrast)) { Source = Instance };
}

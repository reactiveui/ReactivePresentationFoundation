// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Minimal element context contract for registration validation.</summary>
public class FrameworkElement
{
    /// <summary>Gets or sets the data context.</summary>
    public object? DataContext { get; set; }

    /// <summary>Provides the named-target call shape used by the runtime registration generator.</summary>
    /// <param name="name">The target property name.</param>
    /// <param name="binding">The binding definition.</param>
    /// <returns>This test target.</returns>
    public FrameworkElement SetBinding(string name, Data.Binding binding)
    {
        GC.KeepAlive(name);
        GC.KeepAlive(binding);
        return this;
    }
}

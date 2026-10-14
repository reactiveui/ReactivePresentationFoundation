// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;

namespace FrameworkInitializationVisualSample;

/// <summary>Receives genuine generated XAML and template initialization callbacks.</summary>
public partial class CompiledView : UserControl
{
    /// <summary>Stores actual compiled markup callback order.</summary>
    private readonly List<string> _events = [];

    /// <summary>Stores whether each actual callback saw its committed initialized state.</summary>
    private bool _coherent = true;

    /// <summary>Initializes a new instance of the <see cref="CompiledView"/> class.</summary>
    public CompiledView() => InitializeComponent();

    /// <summary>Gets the actual ordinary-event transcript.</summary>
    internal IReadOnlyList<string> InitializationOrder => _events;

    /// <summary>Gets whether all observed markup nodes saw committed state.</summary>
    internal bool ObservedInitialized => _coherent;

    /// <summary>Observes actual generated ordinary EventHandler delivery.</summary>
    /// <param name="sender">The genuine initialized element.</param>
    /// <param name="e">The ordinary initialization event data.</param>
    private void OnReady(object? sender, EventArgs e)
    {
        if (sender is not FrameworkElement element)
        {
            _coherent = false;
            return;
        }

        _coherent &= element.IsInitialized && ReferenceEquals(e, EventArgs.Empty);
        _events.Add(string.IsNullOrEmpty(element.Name) ? "compiled root" : element.Name);
    }
}

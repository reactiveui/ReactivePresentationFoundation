// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>A headless window boundary for sample lifecycle tests.</summary>
public class Window
{
    /// <summary>Provides an isolated synchronous Show callback per test.</summary>
    internal static readonly AsyncLocal<Action<Window>?> OnShow = new();

    /// <summary>Reports closure to the production launcher.</summary>
    internal event EventHandler? Closed;

    /// <summary>Gets or sets the shared model.</summary>
    internal object? DataContext { get; set; }

    /// <summary>Gets or sets the owner.</summary>
    internal Window? Owner { get; set; }

    /// <summary>Invokes a test's optional synchronous native-boundary callback.</summary>
    internal void Show() => OnShow.Value?.Invoke(this);

    /// <summary>Reports closure.</summary>
    internal void Close() => Closed?.Invoke(this, EventArgs.Empty);
}

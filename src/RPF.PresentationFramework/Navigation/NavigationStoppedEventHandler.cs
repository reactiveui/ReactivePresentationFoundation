// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
namespace System.Windows.Navigation;

/// <summary>Handles the NavigationStopped navigation event.</summary>
/// <param name="sender">The event source.</param>
/// <param name="e">The navigation data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserves the canonical WPF delegate name.")]
public delegate void NavigationStoppedEventHandler(object sender, NavigationEventArgs e);

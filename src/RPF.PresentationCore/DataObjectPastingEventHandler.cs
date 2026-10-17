// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

#nullable disable annotations

/// <summary>Handles an event raised before clipboard data is pasted.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The pasting event data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserves the canonical public WPF DataObjectPastingEventHandler delegate name.")]
public delegate void DataObjectPastingEventHandler(object sender, DataObjectPastingEventArgs e);

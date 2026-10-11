// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Controls;

/// <summary>Represents the method that handles <see cref="DataGrid.SelectedCellsChanged"/>.</summary>
/// <param name="sender">The source of the event.</param>
/// <param name="e">The event data.</param>
[SuppressMessage("Naming", "CA1711", Justification = "Preserves the canonical WPF delegate name.")]
public delegate void SelectedCellsChangedEventHandler(object sender, SelectedCellsChangedEventArgs e);

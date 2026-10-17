// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

#nullable disable annotations

/// <summary>Represents the method that handles a collection view filter event.</summary>
/// <param name="sender">The source of the event.</param>
/// <param name="e">The event data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "The delegate name preserves the canonical WPF public contract.")]
public delegate void FilterEventHandler(object sender, FilterEventArgs e);

#nullable restore annotations

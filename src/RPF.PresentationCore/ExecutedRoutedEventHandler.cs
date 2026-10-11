// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Handles routed command execution.</summary>
/// <param name="sender">The element currently receiving the command.</param>
/// <param name="e">The execution state.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "The canonical WPF contract requires the ExecutedRoutedEventHandler delegate name.")]
public delegate void ExecutedRoutedEventHandler(object sender, ExecutedRoutedEventArgs e);

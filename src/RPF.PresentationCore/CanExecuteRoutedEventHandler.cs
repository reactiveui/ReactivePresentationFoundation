// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Handles a routed command eligibility query.</summary>
/// <param name="sender">The element currently receiving the query.</param>
/// <param name="e">The query state.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "The canonical WPF contract requires the CanExecuteRoutedEventHandler delegate name.")]
public delegate void CanExecuteRoutedEventHandler(object sender, CanExecuteRoutedEventArgs e);

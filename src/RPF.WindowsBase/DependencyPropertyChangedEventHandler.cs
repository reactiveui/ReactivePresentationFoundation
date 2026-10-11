// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows;

/// <summary>Handles a dependency property effective-value change.</summary>
/// <param name="sender">The object whose effective value changed.</param>
/// <param name="e">The committed property change.</param>
#nullable disable annotations
[SuppressMessage(
    "Naming",
    "CA1711",
    Justification = "Verified WPF public metadata declares this exact delegate name with struct event arguments; renaming it changes the compatibility contract.")]
public delegate void DependencyPropertyChangedEventHandler(object sender, DependencyPropertyChangedEventArgs e);
#nullable restore annotations

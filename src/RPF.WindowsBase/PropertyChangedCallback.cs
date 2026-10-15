// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Receives a committed dependency-property value change.</summary>
/// <param name="d">The property owner.</param>
/// <param name="e">The actual effective value change.</param>
#nullable disable annotations
public delegate void PropertyChangedCallback(DependencyObject d, DependencyPropertyChangedEventArgs e);
#nullable restore annotations

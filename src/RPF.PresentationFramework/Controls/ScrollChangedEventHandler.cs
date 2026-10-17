// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Handles a change in scrolling state.</summary>
/// <param name="sender">The current element along the event route.</param>
/// <param name="e">The scrolling changes.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserves the canonical WPF delegate name.")]
public delegate void ScrollChangedEventHandler(object sender, ScrollChangedEventArgs e);

#nullable restore annotations

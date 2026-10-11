// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.13, commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Retained source, reference declaration, resources, license and hashes accompany this change.
namespace System.Windows;

#nullable disable annotations

/// <summary>Represents the method that handles a QueryContinueDrag routed event.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The drag-state event data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserve the canonical public WPF QueryContinueDragEventHandler delegate name.")]
public delegate void QueryContinueDragEventHandler(object sender, QueryContinueDragEventArgs e);

#nullable restore annotations

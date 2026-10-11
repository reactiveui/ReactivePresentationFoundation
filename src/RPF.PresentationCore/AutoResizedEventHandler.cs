// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from pinned dotnet/wpf 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Retained source and license: validation/CarrierDelegatePairsParityV3343/Guidance.
namespace System.Windows;

#nullable disable annotations

/// <summary>Represents the method that handles the AutoResized event on HwndSource.</summary>
/// <param name="sender">The source of the event.</param>
/// <param name="e">The automatic resize event data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserves the canonical public WPF AutoResizedEventHandler delegate name.")]
public delegate void AutoResizedEventHandler(object sender, AutoResizedEventArgs e);

#nullable restore annotations

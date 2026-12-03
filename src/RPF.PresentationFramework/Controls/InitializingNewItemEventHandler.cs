// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Retained source, reference declarations and full MIT license:
// validation/COHORTS.md (cohort ReadyDelegateContractsV3427); license: third-party/dotnet-wpf/LICENSE.TXT.
namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Represents the method that handles the InitializingNewItem event on DataGrid.</summary>
/// <param name="sender">The DataGrid that raised the event.</param>
/// <param name="e">The event arguments that provide access to the new item.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserve the canonical public WPF InitializingNewItemEventHandler delegate name.")]
public delegate void InitializingNewItemEventHandler(object sender, InitializingNewItemEventArgs e);

#nullable restore annotations

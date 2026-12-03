// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.0; retained source and license:
// validation/COHORTS.md (cohort SelectionChangedEventArgsParityV1260); license: third-party/dotnet-wpf/LICENSE.TXT.
namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Handles a change to the selection.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The selection changes.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserves the canonical WPF delegate name.")]
public delegate void SelectionChangedEventHandler(object sender, SelectionChangedEventArgs e);

#nullable restore annotations

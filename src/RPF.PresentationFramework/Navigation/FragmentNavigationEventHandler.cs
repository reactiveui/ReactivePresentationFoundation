// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.0 NavigationService.cs; retained source and license:
// validation/COHORTS.md (cohort FragmentNavigationEventArgsParityV1478); license: third-party/dotnet-wpf/LICENSE.TXT.
namespace System.Windows.Navigation;

#nullable disable annotations

/// <summary>Handles a navigation to a URI fragment.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The fragment navigation data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserves the canonical WPF delegate name.")]
public delegate void FragmentNavigationEventHandler(object sender, FragmentNavigationEventArgs e);

#nullable restore annotations

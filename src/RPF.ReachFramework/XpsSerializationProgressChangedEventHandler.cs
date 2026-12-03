// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from pinned dotnet/wpf 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Retained source and license: validation/COHORTS.md (cohort BclPassiveEventPayloadsParityV3547); license: third-party/dotnet-wpf/LICENSE.TXT.
namespace System.Windows.Xps.Serialization;

#nullable disable annotations

/// <summary>Represents the method that handles XPS serialization progress events.</summary>
/// <param name="sender">The source of the event.</param>
/// <param name="e">The progress event data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserves the canonical public WPF XpsSerializationProgressChangedEventHandler delegate name.")]
public delegate void XpsSerializationProgressChangedEventHandler(object sender, XpsSerializationProgressChangedEventArgs e);

#nullable restore annotations

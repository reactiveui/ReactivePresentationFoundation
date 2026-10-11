// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Retained source, reference declarations and full MIT license:
// validation/COHORTS.md (cohort ReadyDelegateContractsV3427); license: third-party/dotnet-wpf/LICENSE.TXT.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Interop;

#nullable disable annotations

/// <summary>Handles the ThreadFilterMessage and ThreadPreprocessMessage events.</summary>
/// <param name="msg">The Windows message.</param>
/// <param name="handled">Whether the message has been handled.</param>
[SuppressMessage("Naming", "CA1711", Justification = "Preserve the canonical public WPF ThreadMessageEventHandler delegate name.")]
public delegate void ThreadMessageEventHandler(ref MSG msg, ref bool handled);

#nullable restore annotations

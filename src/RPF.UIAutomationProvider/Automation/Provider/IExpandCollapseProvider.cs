// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

#nullable disable

namespace System.Windows.Automation.Provider;

/// <summary>Exposes a control's ability to expand and collapse.</summary>
[ComVisible(true)]
[Guid("d847d3a5-cab0-4a98-8c32-ecb45c59ad24")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SuppressMessage(
    "Style",
    "SST1201",
    Justification = "Preserves the canonical WPF COM interface member order.")]
public interface IExpandCollapseProvider
{
    /// <summary>Expands the element before returning to the caller.</summary>
    void Expand();

    /// <summary>Collapses the element before returning to the caller.</summary>
    void Collapse();

    /// <summary>Gets the element's current expansion or collapse state.</summary>
    ExpandCollapseState ExpandCollapseState { get; }
}

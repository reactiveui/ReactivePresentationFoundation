// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

#nullable disable

namespace System.Windows.Automation.Provider;

/// <summary>Exposes an element's ability to switch between views of the same content.</summary>
[ComVisible(true)]
[Guid("6278cab1-b556-4a1a-b4e0-418acc523201")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SuppressMessage(
    "Style",
    "SST1201",
    Justification = "Preserves the canonical WPF COM interface member order.")]
public interface IMultipleViewProvider
{
    /// <summary>Gets the localized, accessible name of a view.</summary>
    /// <param name="viewId">The control-specific identifier of the view.</param>
    /// <returns>The human-readable view name in the current UI language.</returns>
    string GetViewName(int viewId);

    /// <summary>Changes the current view to the specified supported view.</summary>
    /// <param name="viewId">The identifier of the supported view to select.</param>
    void SetCurrentView(int viewId);

    /// <summary>Gets the control-specific identifier of the current view.</summary>
    int CurrentView { get; }

    /// <summary>Gets the identifiers of all views supported by the control.</summary>
    /// <returns>The control-specific identifiers of the supported views.</returns>
    int[] GetSupportedViews();
}

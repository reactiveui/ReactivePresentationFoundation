// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

#nullable disable

namespace System.Windows.Automation.Provider;

/// <summary>Exposes an element within a UI Automation fragment hierarchy.</summary>
[ComVisible(true)]
[Guid("f7063da8-8359-439c-9297-bbc5299a7d87")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SuppressMessage(
    "Style",
    "SST1201",
    Justification = "Preserves the canonical WPF COM interface member order.")]
public interface IRawElementProviderFragment : IRawElementProviderSimple
{
    /// <summary>Gets the element in the specified navigation direction.</summary>
    /// <param name="direction">The direction in which to navigate.</param>
    /// <returns>The element in the requested direction, or null if none exists.</returns>
    IRawElementProviderFragment Navigate(NavigateDirection direction);

    /// <summary>Gets the element's runtime identifier.</summary>
    /// <returns>The runtime identifier, or null for a top-level HWND proxy.</returns>
    /// <remarks>Other proxies prepend the append-runtime-ID marker to values unique within their HWND.</remarks>
    int[] GetRuntimeId();

    /// <summary>Gets the element's bounding rectangle, or an empty rectangle when invisible.</summary>
    Rect BoundingRectangle { get; }

    /// <summary>Gets the roots of UI Automation fragments hosted within this element.</summary>
    /// <returns>The hosted fragment roots, or null when no fragments are hosted.</returns>
    IRawElementProviderSimple[] GetEmbeddedFragmentRoots();

    /// <summary>Sets the fragment's internal focus to this element.</summary>
    /// <remarks>The framework focuses the hosting UI before this method is called.</remarks>
    void SetFocus();

    /// <summary>Gets the root element of this UI Automation fragment.</summary>
    IRawElementProviderFragmentRoot FragmentRoot { get; }
}

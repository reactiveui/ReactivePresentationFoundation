// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;

#nullable disable

namespace System.Windows.Automation.Provider;

/// <summary>Exposes the root element of a UI Automation fragment.</summary>
[ComVisible(true)]
[Guid("620ce2a5-ab8f-40a9-86cb-de3c75599b58")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IRawElementProviderFragmentRoot : IRawElementProviderFragment
{
    /// <summary>Gets the fragment element at the specified screen coordinates.</summary>
    /// <param name="x">The horizontal coordinate of the point.</param>
    /// <param name="y">The vertical coordinate of the point.</param>
    /// <returns>The child or root element at the point, or null if no element is present.</returns>
    IRawElementProviderFragment ElementProviderFromPoint(
        double x,
        double y);

    /// <summary>Gets the element in this fragment that has keyboard focus.</summary>
    /// <returns>The focused element, or null if this fragment has no focused element.</returns>
    IRawElementProviderFragment GetFocus();
}

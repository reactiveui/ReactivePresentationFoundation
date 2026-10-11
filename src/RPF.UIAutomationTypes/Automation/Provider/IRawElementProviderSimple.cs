// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;

#nullable disable

namespace System.Windows.Automation.Provider;

/// <summary>Exposes properties and patterns for a single UI Automation element.</summary>
[ComVisible(true)]
[Guid("d6dd68d1-86fd-4332-8666-9abedea2d24c")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IRawElementProviderSimple
{
    /// <summary>Gets the options that describe the provider.</summary>
    ProviderOptions ProviderOptions
    {
        get;
    }

    /// <summary>Gets the provider for the specified control pattern.</summary>
    /// <param name="patternId">The identifier of the requested pattern.</param>
    /// <returns>The pattern provider, or null if the pattern is unsupported.</returns>
    [return: MarshalAs(UnmanagedType.IUnknown)]
    object GetPatternProvider(int patternId);

    /// <summary>Gets the value of the specified property.</summary>
    /// <param name="propertyId">The identifier of the requested property.</param>
    /// <returns>The value of the requested property.</returns>
    object GetPropertyValue(int propertyId);

    /// <summary>Gets the host provider for this element.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Ordering", "SST1201", Justification = "Preserve the canonical WPF COM interface member order.")]
    IRawElementProviderSimple HostRawElementProvider
    {
        get;
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;

#nullable disable

namespace System.Windows.Automation.Provider;

/// <summary>Exposes a container's ability to search its items.</summary>
[ComVisible(true)]
[Guid("e747770b-39ce-4382-ab30-d8fb3f336f24")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IItemContainerProvider
{
    /// <summary>Finds the first matching item after the specified item.</summary>
    /// <param name="startAfter">The item after which to begin searching.</param>
    /// <param name="propertyId">The property identifier to match, or zero to match all items.</param>
    /// <param name="value">The property value to match.</param>
    /// <returns>The first matching item, or null if no item matches.</returns>
    IRawElementProviderSimple FindItemByProperty(
        IRawElementProviderSimple startAfter,
        int propertyId,
        object value);
}

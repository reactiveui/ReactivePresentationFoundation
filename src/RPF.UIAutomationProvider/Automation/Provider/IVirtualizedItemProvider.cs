// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;

#nullable disable

namespace System.Windows.Automation.Provider;

/// <summary>Exposes a virtualized item's ability to become fully available.</summary>
[ComVisible(true)]
[Guid("cb98b665-2d35-4fac-ad35-f3c60d0c0b8b")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IVirtualizedItemProvider
{
    /// <summary>Realizes the item and blocks until it becomes available.</summary>
    void Realize();
}

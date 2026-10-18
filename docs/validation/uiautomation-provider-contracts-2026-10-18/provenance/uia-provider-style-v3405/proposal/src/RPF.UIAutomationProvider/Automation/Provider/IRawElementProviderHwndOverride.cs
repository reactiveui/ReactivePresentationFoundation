// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;

#nullable disable

namespace System.Windows.Automation.Provider;

/// <summary>Exposes provider overrides for contained HWND-based elements.</summary>
[ComVisible(true)]
[Guid("1d5df27c-8947-4425-b8d9-79787bb460b8")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IRawElementProviderHwndOverride : IRawElementProviderSimple
{
    /// <summary>Gets a provider that overrides the specified HWND-based component.</summary>
    /// <param name="hwnd">The window handle of the component.</param>
    /// <returns>The overriding provider, or null if the component is not overridden.</returns>
    IRawElementProviderSimple GetOverrideProviderForHwnd(IntPtr hwnd);
}

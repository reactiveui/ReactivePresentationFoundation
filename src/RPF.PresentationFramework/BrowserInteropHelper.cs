// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Interop;

#nullable disable annotations

/// <summary>Provides the interop state of an application hosted in a browser. This platform does not host applications in a browser, so the state is always empty.</summary>
public static class BrowserInteropHelper
{
    /// <summary>Gets the client site of the browser host, which is null on this platform.</summary>
    public static object ClientSite => null;

    /// <summary>Gets the script object of the browser host, which is null on this platform.</summary>
    public static object HostScript => null;

    /// <summary>Gets whether the application is hosted in a browser, which it is not on this platform.</summary>
    public static bool IsBrowserHosted => false;

    /// <summary>Gets the source of the hosted application, which is null on this platform.</summary>
    public static Uri Source => null;
}

#nullable restore annotations

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation.Peers;

/// <summary>Wraps the native window handle of an HWND host for automation.</summary>
public sealed class HostedWindowWrapper
{
    /// <summary>Initializes a new instance of the <see cref="HostedWindowWrapper"/> class.</summary>
    /// <param name="hwnd">The native window handle.</param>
    public HostedWindowWrapper(nint hwnd) => Handle = hwnd;

    /// <summary>Gets the native window handle.</summary>
    internal nint Handle { get; }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Interop;

namespace RPF.Presentation;

/// <summary>Creates the native windows of <see cref="HwndSource"/> instances.</summary>
public interface IHwndSourceWindowFactory
{
    /// <summary>Creates a native window for the parameters of a source.</summary>
    /// <param name="parameters">The window class style, style, extended style, position, size, name and parent.</param>
    /// <param name="client">The source that receives the messages and the changes of the window.</param>
    /// <returns>The window, or null when the platform cannot create one.</returns>
    IHwndSourceWindow? Create(HwndSourceParameters parameters, IHwndSourceWindowClient client);
}

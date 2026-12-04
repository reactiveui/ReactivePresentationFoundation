// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Interop;
using RPF.Presentation;

namespace RPF.Platform;

/// <summary>Creates the native windows of window sources over a platform backend.</summary>
/// <param name="backend">The platform window services.</param>
/// <param name="sourceBackend">The platform window source services.</param>
internal sealed class PlatformHwndSourceWindowFactory(INativeWindowBackend backend, INativeHwndSourceBackend sourceBackend) : IHwndSourceWindowFactory
{
    /// <summary>Shares one graphics processor context between the source windows of a thread.</summary>
    private readonly GpuRendering _gpu = new();

    /// <inheritdoc />
    public IHwndSourceWindow? Create(HwndSourceParameters parameters, IHwndSourceWindowClient client)
    {
        ArgumentNullException.ThrowIfNull(client);
        return PlatformHwndSourceWindow.TryCreate(backend, sourceBackend, parameters, client, _gpu);
    }
}

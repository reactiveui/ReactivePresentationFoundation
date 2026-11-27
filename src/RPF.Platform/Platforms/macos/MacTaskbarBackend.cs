// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.MacOS;

/// <summary>Shows the taskbar items of the windows on the dock tile of the application. All windows share the one tile, so the last change wins.</summary>
internal sealed class MacTaskbarBackend : ITaskbarItemBackend, IDisposable
{
    /// <summary>The dock tile that every session draws on.</summary>
    private readonly MacDockTileController _tile = new();

    /// <inheritdoc/>
    public ITaskbarItemSession? Open(Window window) => new MacTaskbarSession(_tile);

    /// <inheritdoc/>
    public void Dispose() => _tile.Dispose();
}

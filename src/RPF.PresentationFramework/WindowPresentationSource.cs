// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace System.Windows;

/// <summary>Presents a window's visual tree through the native host that shows the window.</summary>
internal sealed class WindowPresentationSource : PresentationSource, IDisposable
{
    /// <summary>Renders the window through its composition target.</summary>
    private readonly WindowCompositionTarget _compositionTarget = new();

    /// <summary>Initializes a new instance of the <see cref="WindowPresentationSource"/> class and registers it.</summary>
    /// <param name="window">The window that is the root of this source.</param>
    internal WindowPresentationSource(Window window)
    {
        AddSource();
        RootVisual = window;
        _compositionTarget.RootVisual = window;
    }

    /// <summary>Disposes the composition target and unregisters this source.</summary>
    public void Dispose()
    {
        _compositionTarget.Dispose();
        RemoveSource();
    }

    /// <inheritdoc/>
    protected override CompositionTarget GetCompositionTargetCore() => _compositionTarget;
}

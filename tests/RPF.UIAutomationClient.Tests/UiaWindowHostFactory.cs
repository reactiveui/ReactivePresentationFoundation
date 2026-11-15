// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.UIAutomationClient.Tests;

/// <summary>Presents windows without an operating system window; each host reports a unique native handle.</summary>
internal sealed class UiaWindowHostFactory : IPresentationHostFactory
{
    /// <summary>The distance between two handles.</summary>
    private const long HandleStep = 0x10;

    /// <summary>The source of native handles.</summary>
    private long _nextHandle = 0x1000;

    /// <inheritdoc/>
    public IWindowHost Create(Window window) => new UiaWindowHost(new IntPtr(Interlocked.Add(ref _nextHandle, HandleStep)));
}

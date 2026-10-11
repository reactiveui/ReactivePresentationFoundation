// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>An <see cref="IActiveXOleApi"/> that hands out a fake control instead of asking COM, and records what the host asks of the system.</summary>
internal sealed class FakeActiveXOleApi : IActiveXOleApi
{
    /// <inheritdoc/>
    public int LogPixelsX => PixelsX;

    /// <inheritdoc/>
    public int LogPixelsY => PixelsY;

    /// <summary>Gets or sets the control that <see cref="CreateInstance"/> returns.</summary>
    internal FakeActiveXOleControl? Control { get; set; }

    /// <summary>Gets or sets the <c>HRESULT</c> that <see cref="CreateInstance"/> returns.</summary>
    internal int CreateResult { get; set; }

    /// <summary>Gets or sets the pixels per logical inch, horizontally.</summary>
    internal int PixelsX { get; set; } = 96;

    /// <summary>Gets or sets the pixels per logical inch, vertically.</summary>
    internal int PixelsY { get; set; } = 96;

    /// <summary>Gets the class that was asked for.</summary>
    internal Guid LastClass { get; private set; }

    /// <summary>Gets the number of times a control was run.</summary>
    internal int RunCount { get; private set; }

    /// <summary>Gets the window of the last <see cref="SetParent"/> call.</summary>
    internal nint ReparentedWindow { get; private set; }

    /// <summary>Gets the parent of the last <see cref="SetParent"/> call.</summary>
    internal nint ReparentedTo { get; private set; }

    /// <inheritdoc/>
    public int CreateInstance(Guid clsid, out nint unknown)
    {
        LastClass = clsid;
        unknown = 0;
        if (CreateResult < 0 || Control is null)
        {
            return CreateResult < 0 ? CreateResult : OleConstants.Unexpected;
        }

        _ = ComClient.AddRef(Control.Pointer);
        unknown = Control.Pointer;
        return OleConstants.Ok;
    }

    /// <inheritdoc/>
    public int Run(nint unknown)
    {
        RunCount++;
        return OleConstants.Ok;
    }

    /// <inheritdoc/>
    public void SetParent(nint window, nint parent)
    {
        ReparentedWindow = window;
        ReparentedTo = parent;
    }
}

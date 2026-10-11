// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>The OLE clipboard calls over one data object slot, with scripted failures and a record of the waits.</summary>
internal sealed class FakeOleClipboardApi : IOleClipboardApi
{
    /// <summary>The data object on the fake clipboard, or zero.</summary>
    private nint _content;

    /// <summary>Whether the content was rendered by a flush, so it no longer is the data object that was set.</summary>
    private bool _flushed;

    /// <summary>Gets or sets the number of calls that fail with <c>CLIPBRD_E_CANT_OPEN</c> before one succeeds.</summary>
    internal int CannotOpenFailures { get; set; }

    /// <summary>Gets or sets the failed result the scripted failures return; the default is <c>CLIPBRD_E_CANT_OPEN</c>.</summary>
    internal int FailureResult { get; set; } = OleConstants.ClipboardCannotOpen;

    /// <summary>Gets the number of calls of <see cref="SetClipboard"/>.</summary>
    internal int SetCalls { get; private set; }

    /// <summary>Gets the number of calls of <see cref="GetClipboard"/>.</summary>
    internal int GetCalls { get; private set; }

    /// <summary>Gets the number of calls of <see cref="FlushClipboard"/>.</summary>
    internal int FlushCalls { get; private set; }

    /// <summary>Gets the waits that were requested, in milliseconds.</summary>
    internal List<int> Delays { get; } = [];

    /// <summary>Gets the data object on the fake clipboard.</summary>
    internal nint Content => _content;

    /// <inheritdoc/>
    public int SetClipboard(nint dataObject)
    {
        SetCalls++;
        if (Fail())
        {
            return FailureResult;
        }

        _content = dataObject;
        _flushed = false;
        return OleConstants.Ok;
    }

    /// <inheritdoc/>
    public int GetClipboard(out nint dataObject)
    {
        GetCalls++;
        dataObject = 0;
        if (Fail())
        {
            return FailureResult;
        }

        dataObject = _content;
        if (dataObject != 0)
        {
            _ = ComClient.AddRef(dataObject);
        }

        return OleConstants.Ok;
    }

    /// <inheritdoc/>
    public int FlushClipboard()
    {
        FlushCalls++;
        if (Fail())
        {
            return FailureResult;
        }

        _flushed = true;
        return OleConstants.Ok;
    }

    /// <inheritdoc/>
    public int IsCurrentClipboard(nint dataObject) => dataObject != 0 && dataObject == _content && !_flushed ? OleConstants.Ok : OleConstants.False;

    /// <inheritdoc/>
    public void Delay(int milliseconds) => Delays.Add(milliseconds);

    /// <summary>Uses up one scripted failure.</summary>
    /// <returns><see langword="true"/> when the call must fail.</returns>
    private bool Fail()
    {
        if (CannotOpenFailures == 0)
        {
            return false;
        }

        CannotOpenFailures--;
        return true;
    }
}

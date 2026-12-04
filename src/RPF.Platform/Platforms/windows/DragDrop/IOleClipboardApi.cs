// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows;

/// <summary>The OLE clipboard calls and the wait between retries. Tests replace them.</summary>
internal interface IOleClipboardApi
{
    /// <summary>Calls <c>OleSetClipboard</c>.</summary>
    /// <param name="dataObject">The <c>IDataObject</c> interface pointer, or zero to clear the clipboard.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    int SetClipboard(nint dataObject);

    /// <summary>Calls <c>OleGetClipboard</c>.</summary>
    /// <param name="dataObject">Receives the <c>IDataObject</c> interface pointer, which the caller releases.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    int GetClipboard(out nint dataObject);

    /// <summary>Calls <c>OleFlushClipboard</c>.</summary>
    /// <returns>The <c>HRESULT</c>.</returns>
    int FlushClipboard();

    /// <summary>Calls <c>OleIsCurrentClipboard</c>.</summary>
    /// <param name="dataObject">The <c>IDataObject</c> interface pointer.</param>
    /// <returns><c>S_OK</c> when the data object is on the clipboard, otherwise <c>S_FALSE</c>.</returns>
    int IsCurrentClipboard(nint dataObject);

    /// <summary>Waits before the next attempt.</summary>
    /// <param name="milliseconds">The time to wait.</param>
    void Delay(int milliseconds);
}

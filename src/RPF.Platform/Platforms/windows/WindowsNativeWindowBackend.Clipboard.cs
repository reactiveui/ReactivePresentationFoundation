// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Input;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>Publishes and reads the clipboard through OLE, like <c>System.Windows.Clipboard</c>; a thread that cannot enter a single-threaded apartment uses the classic clipboard calls.</summary>
internal sealed partial class WindowsNativeWindowBackend
{
    /// <summary>The OLE clipboard of the thread that runs the windows, created when it is first needed.</summary>
    private OleClipboard? _oleClipboard;

    /// <inheritdoc />
    public int GetClipboard(out byte[]? packet)
    {
        var records = UseOleClipboard() ? _oleClipboard!.Get(out _) : _clipboard.Get();
        packet = records is null ? null : ClipboardPacket.Encode(records);
        return records is null ? ClipboardFailed : 0;
    }

    /// <inheritdoc />
    public int SetClipboard(ReadOnlySpan<byte> packet, bool persist)
    {
        var records = ClipboardPacket.Decode(packet);
        if (records is null)
        {
            return InvalidHandle;
        }

        if (UseOleClipboard())
        {
            return OleConstants.Failed(_oleClipboard!.Set(records, persist)) ? ClipboardFailed : 0;
        }

        return _clipboard.Set(records) ? 0 : ClipboardFailed;
    }

    /// <inheritdoc />
    public int ClearClipboard()
    {
        if (UseOleClipboard())
        {
            return OleConstants.Failed(_oleClipboard!.Clear()) ? ClipboardFailed : 0;
        }

        return _clipboard.Clear() ? 0 : ClipboardFailed;
    }

    /// <inheritdoc />
    public bool IsClipboardCurrent() => _oleClipboard?.IsCurrent() ?? false;

    /// <summary>Releases the data this backend placed on the clipboard; call before OLE is closed.</summary>
    private void ShutDownClipboard()
    {
        _oleClipboard?.Dispose();
        _oleClipboard = null;
    }

    /// <summary>Makes sure OLE runs on the calling thread and the OLE clipboard exists.</summary>
    /// <returns><see langword="false"/> when the thread cannot enter a single-threaded apartment, so the classic clipboard calls are used.</returns>
    private bool UseOleClipboard()
    {
        if (!EnsureOle())
        {
            return false;
        }

        _oleClipboard ??= new(Win32OleClipboardApi.Instance, Win32OleServices.Instance);
        return true;
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Input;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The clipboard of Windows through OLE, as <c>System.Windows.Clipboard</c> uses it: formats are rendered when another process asks for them.</summary>
internal sealed class OleClipboard : IDisposable
{
    /// <summary>The number of retries after the clipboard could not be opened, as WPF retries.</summary>
    internal const int RetryCount = 10;

    /// <summary>The milliseconds between retries, as WPF waits.</summary>
    internal const int RetryDelayMilliseconds = 100;

    /// <summary>The OLE clipboard calls.</summary>
    private readonly IOleClipboardApi _api;

    /// <summary>The operating system services.</summary>
    private readonly IOleServices _services;

    /// <summary>The data object this instance placed on the clipboard, which it keeps a reference to until the clipboard changes.</summary>
    private ManagedDataObject? _current;

    /// <summary>Initializes a new instance of the <see cref="OleClipboard"/> class.</summary>
    /// <param name="api">The OLE clipboard calls.</param>
    /// <param name="services">The operating system services.</param>
    internal OleClipboard(IOleClipboardApi api, IOleServices services)
    {
        _api = api;
        _services = services;
    }

    /// <summary>The calls <see cref="Invoke"/> retries.</summary>
    private enum Operation
    {
        /// <summary>The call places a data object.</summary>
        Set,

        /// <summary>The call renders the formats.</summary>
        Flush,

        /// <summary>The call reads the data object of the clipboard.</summary>
        Get,
    }

    /// <summary>Releases the reference to the data object that was placed.</summary>
    public void Dispose() => ReleaseCurrent();

    /// <summary>Places records on the clipboard; the formats are rendered on request, and rendered at once when the data must outlive the process.</summary>
    /// <param name="records">The format names and data.</param>
    /// <param name="persist">Whether the data must stay on the clipboard after the process exits, as <c>Clipboard.SetDataObject(data, copy: true)</c>.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal int Set(List<(string Name, byte[] Data)> records, bool persist)
    {
        ArgumentNullException.ThrowIfNull(records);
        ManagedDataObject data = new(records, _services, null, true);
        var result = Invoke(Operation.Set, data.Callable.Pointer, out _);
        if (OleConstants.Failed(result))
        {
            _ = data.Callable.Release();
            return result;
        }

        ReleaseCurrent();
        _current = data;
        if (!persist)
        {
            return result;
        }

        result = Invoke(Operation.Flush, 0, out _);
        ReleaseCurrent();
        return result;
    }

    /// <summary>Renders the data of the clipboard so it stays after the process exits, as <c>Clipboard.Flush</c>.</summary>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal int Flush()
    {
        var result = Invoke(Operation.Flush, 0, out _);
        ReleaseCurrent();
        return result;
    }

    /// <summary>Empties the clipboard, as <c>Clipboard.Clear</c>.</summary>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal int Clear()
    {
        var result = Invoke(Operation.Set, 0, out _);
        if (!OleConstants.Failed(result))
        {
            ReleaseCurrent();
        }

        return result;
    }

    /// <summary>Gets whether the data this instance placed is still on the clipboard, as <c>Clipboard.IsCurrent</c>.</summary>
    /// <returns><see langword="true"/> when <c>OleIsCurrentClipboard</c> answers <c>S_OK</c>.</returns>
    internal bool IsCurrent() => _current is { } data && _api.IsCurrentClipboard(data.Callable.Pointer) == OleConstants.Ok;

    /// <summary>Reads every format on the clipboard.</summary>
    /// <param name="result">Receives the <c>HRESULT</c> of getting the clipboard.</param>
    /// <returns>The records in the host's names and encodings, or null when the clipboard cannot be read or is empty.</returns>
    internal List<(string Name, byte[] Data)>? Get(out int result)
    {
        result = Invoke(Operation.Get, 0, out var pointer);
        if (OleConstants.Failed(result) || pointer == 0)
        {
            return null;
        }

        try
        {
            using OleDropData reader = new(pointer, _services);
            return ToHostRecords(reader);
        }
        finally
        {
            _ = ComClient.Release(pointer);
        }
    }

    /// <summary>Reads the formats of a data object into records.</summary>
    /// <param name="reader">The data object.</param>
    /// <returns>The records, or null when none could be read.</returns>
    private static List<(string Name, byte[] Data)>? ToHostRecords(OleDropData reader)
    {
        var formats = reader.Formats;
        var hasUnicode = Contains(formats, OleFormatMap.UnicodeText);
        List<(string Name, byte[] Data)> records = [with(capacity: formats.Count)];
        for (var index = 0; index < formats.Count; index++)
        {
            var name = formats[index];
            if (hasUnicode && (name == OleFormatMap.Text || name == OleFormatMap.OemText || name == OleFormatMap.StringFormat))
            {
                continue;
            }

            var data = reader.Read(name);
            if (data is not null)
            {
                records.Add((name, name == OleFormatMap.FileDrop ? ClipboardFileList.EncodeRecord(OleDataConverter.SplitPaths(data)) : data));
            }
        }

        return records.Count == 0 ? null : records;
    }

    /// <summary>Gets whether a list holds a name.</summary>
    /// <param name="names">The names.</param>
    /// <param name="name">The name to find.</param>
    /// <returns><see langword="true"/> when found.</returns>
    private static bool Contains(IReadOnlyList<string> names, string name)
    {
        for (var index = 0; index < names.Count; index++)
        {
            if (names[index] == name)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Runs one clipboard call, trying again after any failed result, as the shared clipboard code of WPF does.</summary>
    /// <param name="operation">The call.</param>
    /// <param name="pointer">The data object for <see cref="Operation.Set"/>.</param>
    /// <param name="received">Receives the data object of <see cref="Operation.Get"/>.</param>
    /// <returns>The <c>HRESULT</c> of the last attempt.</returns>
    private int Invoke(Operation operation, nint pointer, out nint received)
    {
        var attempt = 0;
        while (true)
        {
            var result = Call(operation, pointer, out received);
            if (!OleConstants.Failed(result) || attempt == RetryCount)
            {
                return result;
            }

            _api.Delay(RetryDelayMilliseconds);
            attempt++;
        }
    }

    /// <summary>Runs one clipboard call once.</summary>
    /// <param name="operation">The call.</param>
    /// <param name="pointer">The data object for <see cref="Operation.Set"/>.</param>
    /// <param name="received">Receives the data object of <see cref="Operation.Get"/>.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    private int Call(Operation operation, nint pointer, out nint received)
    {
        received = 0;
        return operation switch
        {
            Operation.Set => _api.SetClipboard(pointer),
            Operation.Flush => _api.FlushClipboard(),
            _ => _api.GetClipboard(out received),
        };
    }

    /// <summary>Releases the reference to the data object that was placed.</summary>
    private void ReleaseCurrent()
    {
        var data = _current;
        _current = null;
        if (data is not null)
        {
            _ = data.Callable.Release();
        }
    }
}

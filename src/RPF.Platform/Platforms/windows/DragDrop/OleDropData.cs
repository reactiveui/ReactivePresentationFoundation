// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The data of a drag that comes from another application, read lazily through the system's <c>IDataObject</c>.</summary>
internal sealed unsafe class OleDropData : INativeDropData, IDisposable
{
    /// <summary>The storage kinds that are read.</summary>
    private const uint ReadableMedia = OleConstants.MediumGlobal | OleConstants.MediumStream | OleConstants.MediumGdi
        | OleConstants.MediumEnhancedMetafile | OleConstants.MediumMetafilePicture;

    /// <summary>The size of the buffer that streams are read through.</summary>
    private const int StreamChunk = 4096;

    /// <summary>The operating system services.</summary>
    private readonly IOleServices _services;

    /// <summary>The system's data object, which <see cref="_reference"/> keeps alive.</summary>
    private readonly nint _dataObject;

    /// <summary>The reference to the system's data object, which this instance holds until it is disposed.</summary>
    private readonly ComReference _reference;

    /// <summary>The names of the formats, in the order the source offers them.</summary>
    private readonly List<string> _names = [];

    /// <summary>The clipboard formats that carry each framework format, in the order the source offers them.</summary>
    private readonly Dictionary<string, List<FormatEtc>> _candidates = [with(StringComparer.Ordinal)];

    /// <summary>Whether the names of the files of <c>FileContents</c> were added.</summary>
    private bool _expanded;

    /// <summary>Whether the reference to the data object was released.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="OleDropData"/> class and lists the formats of the data object.</summary>
    /// <param name="dataObject">The system's <c>IDataObject</c> interface pointer.</param>
    /// <param name="services">The operating system services.</param>
    internal OleDropData(nint dataObject, IOleServices services)
    {
        _dataObject = dataObject;
        _reference = ComReference.Acquire(dataObject);
        _services = services;
        Enumerate(dataObject);
    }

    /// <inheritdoc/>
    public IReadOnlyList<string> Formats
    {
        get
        {
            ExpandFileContents();
            return _names;
        }
    }

    /// <inheritdoc/>
    public byte[]? Read(string format)
    {
        if (_disposed)
        {
            return null;
        }

        var file = OleFormatMap.FileContentsIndex(format);
        var source = file > 0 ? OleFormatMap.FileContents : format;
        if (!_candidates.TryGetValue(source, out var candidates))
        {
            return null;
        }

        foreach (var candidate in candidates)
        {
            var index = file >= 0 ? file : candidate.Index;
            var payload = ReadPayload(candidate, index);
            var record = payload is null ? null : OleDataConverter.ToRecord(format, candidate.Format, payload, _services);
            if (record is not null)
            {
                return record;
            }
        }

        return null;
    }

    /// <inheritdoc/>
    public bool SetData(string format, byte[] data)
    {
        ArgumentNullException.ThrowIfNull(format);
        ArgumentNullException.ThrowIfNull(data);
        var id = OleFormatMap.IdOf(format, _services);
        var payload = _disposed || id == 0 ? null : OleDataConverter.ToPayload(id, format, data, _services);
        if (payload is null)
        {
            return false;
        }

        var handle = StoreGlobal(payload);
        if (handle == 0)
        {
            return false;
        }

        var request = FormatEtc.ForContent(id, OleConstants.MediumGlobal);
        StgMedium medium = new() { Medium = OleConstants.MediumGlobal, Handle = handle, Owner = 0 };
        if (OleConstants.Failed(ComClient.SetData(_dataObject, &request, &medium, release: true)))
        {
            _services.FreeGlobal(handle);
            return false;
        }

        return true;
    }

    /// <summary>Releases the reference to the system's data object.</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _reference.Dispose();
    }

    /// <summary>Reads a stream to its end.</summary>
    /// <param name="stream">The <c>IStream</c> interface pointer.</param>
    /// <returns>The bytes, or null when the stream is missing or fails.</returns>
    internal static byte[]? ReadStream(nint stream)
    {
        if (stream == 0)
        {
            return null;
        }

        using MemoryStream result = new();
        var buffer = stackalloc byte[StreamChunk];
        while (true)
        {
            if (OleConstants.Failed(ComClient.ReadBytes(stream, buffer, StreamChunk, out var read)))
            {
                return null;
            }

            if (read <= 0)
            {
                return result.ToArray();
            }

            result.Write(new(buffer, read));
        }
    }

    /// <summary>Copies bytes into new global memory.</summary>
    /// <param name="payload">The bytes.</param>
    /// <returns>The handle, or zero when the memory cannot be allocated or locked.</returns>
    private nint StoreGlobal(byte[] payload)
    {
        var handle = _services.AllocateGlobal((nuint)Math.Max(payload.Length, 1));
        if (handle == 0)
        {
            return 0;
        }

        var address = _services.LockGlobal(handle);
        if (address == 0)
        {
            _services.FreeGlobal(handle);
            return 0;
        }

        payload.CopyTo(new Span<byte>((void*)address, payload.Length));
        _services.UnlockGlobal(handle);
        return handle;
    }

    /// <summary>Copies global memory.</summary>
    /// <param name="handle">The handle.</param>
    /// <returns>The bytes, or null when the memory cannot be locked.</returns>
    private byte[]? ReadGlobal(nint handle)
    {
        var size = (int)_services.GlobalSize(handle);
        var address = _services.LockGlobal(handle);
        if (address == 0)
        {
            return null;
        }

        try
        {
            return new ReadOnlySpan<byte>((void*)address, size).ToArray();
        }
        finally
        {
            _services.UnlockGlobal(handle);
        }
    }

    /// <summary>Lists the formats that the data object offers and that can be read.</summary>
    /// <param name="dataObject">The system's <c>IDataObject</c> interface pointer.</param>
    private void Enumerate(nint dataObject)
    {
        if (OleConstants.Failed(ComClient.EnumerateFormats(dataObject, OleConstants.DirectionGet, out var enumerator)) || enumerator == 0)
        {
            return;
        }

        try
        {
            while (ComClient.NextFormat(enumerator, out var format))
            {
                Add(format);
            }
        }
        finally
        {
            _ = ComClient.Release(enumerator);
        }
    }

    /// <summary>Adds a format of the data object to the lists.</summary>
    /// <param name="format">The format.</param>
    private void Add(FormatEtc format)
    {
        if (format.Aspect != OleConstants.AspectContent || (format.Medium & ReadableMedia) == 0)
        {
            return;
        }

        var name = OleFormatMap.NameOf(format.Format, _services);
        if (name is null)
        {
            return;
        }

        if (!_candidates.TryGetValue(name, out var list))
        {
            list = [];
            _candidates[name] = list;
            _names.Add(name);
        }

        InsertCandidate(list, name, format);
    }

    /// <summary>Adds the names of the contents of the second and later files, after the first read of the names.</summary>
    private void ExpandFileContents()
    {
        if (_expanded || _disposed)
        {
            return;
        }

        _expanded = true;
        if (!_candidates.TryGetValue(OleFormatMap.FileContents, out var files))
        {
            return;
        }

        var count = Math.Max(files.Count, FileGroupDescriptor.Count(Read(OleFormatMap.FileGroupDescriptor)));
        for (var index = 1; index < count; index++)
        {
            var name = OleFormatMap.FileContentsRecord(index);
            if (!_candidates.ContainsKey(name))
            {
                _names.Add(name);
            }
        }
    }

    /// <summary>Adds a clipboard format to the candidates of a framework format; the formats of a bitmap are kept in the order they are preferred.</summary>
    /// <param name="list">The candidates.</param>
    /// <param name="name">The framework format name.</param>
    /// <param name="format">The format.</param>
    private void InsertCandidate(List<FormatEtc> list, string name, FormatEtc format)
    {
        var position = list.Count;
        if (name == OleFormatMap.Bitmap)
        {
            var rank = OleFormatMap.BitmapRank(format.Format, _services);
            while (position > 0 && OleFormatMap.BitmapRank(list[position - 1].Format, _services) > rank)
            {
                position--;
            }
        }

        list.Insert(position, format);
    }

    /// <summary>Reads the memory of a clipboard format.</summary>
    /// <param name="candidate">The format the source offered.</param>
    /// <param name="index">The part of the aspect to ask for.</param>
    /// <returns>The bytes, or null when the source does not deliver them.</returns>
    private byte[]? ReadPayload(FormatEtc candidate, int index)
    {
        var request = FormatEtc.ForContent(candidate.Format, candidate.Medium & ReadableMedia);
        request.Index = index;
        StgMedium medium = default;
        if (OleConstants.Failed(ComClient.GetData(_dataObject, &request, &medium)))
        {
            return null;
        }

        try
        {
            return medium.Medium switch
            {
                OleConstants.MediumGlobal => ReadGlobal(medium.Handle),
                OleConstants.MediumStream => ReadStream(medium.Handle),
                OleConstants.MediumGdi => _services.ReadBitmap(medium.Handle),
                OleConstants.MediumEnhancedMetafile => _services.ReadEnhancedMetafile(medium.Handle),
                OleConstants.MediumMetafilePicture => _services.ReadMetafilePicture(medium.Handle)?.Pack(),
                _ => null,
            };
        }
        finally
        {
            _services.ReleaseMedium(&medium);
        }
    }
}

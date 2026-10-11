// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>An <c>IDataObject</c> over the dragged data, callable from native code; formats are rendered into global memory on request and <c>SetData</c> stores the shell's private formats.</summary>
internal sealed unsafe partial class ManagedDataObject : IComTarget
{
    /// <summary>The name of the format that tells that the data object is in the drag loop.</summary>
    private const string InShellDragLoop = "InShellDragLoop";

    /// <summary>The names of the formats of the drag helper of the shell, which a target may always set.</summary>
    private static readonly string[] DragLoopFormats =
    [
        "DragContext", "DragImageBits", "DragSourceHelperFlags", "DragWindow", "DropDescription", InShellDragLoop, "IsShowingLayered", "IsShowingText", "UsingDefaultDragImage",
    ];

    /// <summary>The function table shared by every data object.</summary>
    private static readonly nint* Vtable = BuildVtable();

    /// <summary>The operating system services.</summary>
    private readonly IOleServices _services;

    /// <summary>The dragged data.</summary>
    private readonly List<(string Name, byte[] Data)> _records;

    /// <summary>The functions that produce the bytes of the records that are read when a target asks for the format, by record name; null when every record holds its bytes.</summary>
    private readonly Dictionary<string, Func<byte[]>>? _renderers;

    /// <summary>The formats that the data is offered in.</summary>
    private readonly List<OfferedFormat> _offered;

    /// <summary>The data that targets set, by clipboard format: the shell's drag image and drop effect formats.</summary>
    private readonly Dictionary<ushort, byte[]> _private = [];

    /// <summary>The object that native code calls through, created when it is first needed.</summary>
    private ComCallable? _callable;

    /// <summary>Initializes a new instance of the <see cref="ManagedDataObject"/> class.</summary>
    /// <param name="records">The dragged data.</param>
    /// <param name="services">The operating system services.</param>
    /// <param name="renderers">The functions that read the bytes of records, by record name, when a target asks for them; null when every record holds its bytes.</param>
    /// <param name="clipboard">Whether the data goes to the clipboard, which lists the text formats as WPF does.</param>
    internal ManagedDataObject(List<(string Name, byte[] Data)> records, IOleServices services, Dictionary<string, Func<byte[]>>? renderers = null, bool clipboard = false)
    {
        _records = records;
        _renderers = renderers;
        _services = services;
        _offered = OleFormatMap.Offer(records, services, clipboard);
    }

    /// <summary>Gets the object that native code calls through; the first caller owns its first reference.</summary>
    internal ComCallable Callable => _callable ??= new(this, Vtable);

    /// <summary>Gets a value indicating whether the shell drag helper marked this data object as being in the drag loop, which is when targets may set any format.</summary>
    internal bool InDragLoop =>
        _private.TryGetValue(_services.RegisterFormat(InShellDragLoop), out var flag) && flag.Length >= sizeof(int) && BitConverter.ToInt32(flag) != 0;

    /// <inheritdoc/>
    public bool Implements(in Guid iid) => iid == OleConstants.IUnknown || iid == OleConstants.IDataObject;

    /// <summary>Marks the data object as being in the drag loop, as WPF does when it gives the shell a drag image.</summary>
    internal void MarkInDragLoop() => _private[_services.RegisterFormat(InShellDragLoop)] = BitConverter.GetBytes(1);

    /// <summary>Gets the data that a target set in a clipboard format.</summary>
    /// <param name="format">The clipboard format id.</param>
    /// <returns>A copy of the memory, or null when none was set.</returns>
    internal byte[]? PrivateData(ushort format) => _private.TryGetValue(format, out var data) ? data : null;

    /// <summary>Renders a format into global memory.</summary>
    /// <param name="format">The format asked for.</param>
    /// <param name="medium">Receives the memory.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal int GetData(FormatEtc* format, StgMedium* medium)
    {
        var check = Check(format, out var offered);
        if (OleConstants.Failed(check))
        {
            return check;
        }

        var payload = offered is { } item ? Render(item) : PrivateData(format->Format);
        if (payload is null)
        {
            return OleConstants.InvalidFormat;
        }

        var kind = ChooseMedium(offered?.Media ?? OleConstants.MediumGlobal, format->Medium);
        return Deliver(payload, kind, medium);
    }

    /// <summary>Tells whether a format can be rendered.</summary>
    /// <param name="format">The format asked about.</param>
    /// <returns><c>S_OK</c> or the reason the format is not offered.</returns>
    internal int QueryGetData(FormatEtc* format) => Check(format, out _);

    /// <summary>Stores data that a target sets in a format.</summary>
    /// <param name="format">The format of the data.</param>
    /// <param name="medium">The data.</param>
    /// <param name="release">Whether this object releases the medium.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal int SetData(FormatEtc* format, StgMedium* medium, bool release)
    {
        if (format is null)
        {
            return OleConstants.InvalidFormat;
        }

        if (medium is null)
        {
            return OleConstants.InvalidPointer;
        }

        // WPF takes data from a target only while the data object is in the drag loop of the shell, that is once it set the drag image, and for the
        // formats of the drag helper; any other call (such as the target that reports the performed drop effect of an optimized move) is not implemented.
        if (!IsDragLoopFormat(format->Format) && !InDragLoop)
        {
            return OleConstants.NotImplemented;
        }

        if (medium->Medium != OleConstants.MediumGlobal || medium->Handle == 0)
        {
            return OleConstants.InvalidMedium;
        }

        var copy = CopyGlobal(medium->Handle);
        if (copy is null)
        {
            return OleConstants.InvalidArgument;
        }

        _private[format->Format] = copy;
        if (release)
        {
            _services.ReleaseMedium(medium);
        }

        return OleConstants.Ok;
    }

    /// <summary>Creates an enumerator of the formats.</summary>
    /// <param name="direction">The direction, which must be <c>DATADIR_GET</c>.</param>
    /// <param name="enumerator">Receives the enumerator.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal int EnumFormatEtc(uint direction, nint* enumerator)
    {
        if (enumerator is null)
        {
            return OleConstants.InvalidPointer;
        }

        *enumerator = 0;
        if (direction != OleConstants.DirectionGet)
        {
            return OleConstants.NotImplemented;
        }

        var formats = new FormatEtc[_offered.Count + _private.Count];
        var index = 0;
        foreach (var offered in _offered)
        {
            var entry = FormatEtc.ForContent(offered.Format, offered.Media);
            entry.Index = offered.Index;
            formats[index] = entry;
            index++;
        }

        foreach (var format in _private.Keys)
        {
            formats[index] = FormatEtc.ForContent(format, OleConstants.MediumGlobal);
            index++;
        }

        *enumerator = new FormatEnumerator(formats, 0).Callable.Pointer;
        return OleConstants.Ok;
    }

    /// <summary>Chooses the storage kind to render in: a stream when the caller accepts one, otherwise global memory, otherwise a metafile handle.</summary>
    /// <param name="offered">The storage kinds that the format is rendered in.</param>
    /// <param name="requested">The storage kinds that the caller accepts.</param>
    /// <returns>The storage kind.</returns>
    private static uint ChooseMedium(uint offered, uint requested)
    {
        var allowed = offered & requested;
        if ((allowed & OleConstants.MediumStream) != 0)
        {
            return OleConstants.MediumStream;
        }

        if ((allowed & OleConstants.MediumGlobal) != 0)
        {
            return OleConstants.MediumGlobal;
        }

        return (allowed & OleConstants.MediumEnhancedMetafile) != 0 ? OleConstants.MediumEnhancedMetafile : OleConstants.MediumMetafilePicture;
    }

    /// <summary>Gets whether a clipboard format is one that the drag helper of the shell stores in the data object.</summary>
    /// <param name="format">The clipboard format id.</param>
    /// <returns><see langword="true"/> for the drag helper formats.</returns>
    private bool IsDragLoopFormat(ushort format)
    {
        var name = _services.FormatName(format);
        return name is not null && Array.IndexOf(DragLoopFormats, name) >= 0;
    }

    /// <summary>Validates a request for a format.</summary>
    /// <param name="format">The request.</param>
    /// <param name="offered">Receives the offered format that renders it, or null when a target set the format.</param>
    /// <returns><c>S_OK</c> when the format can be rendered in a storage kind that the caller accepts, otherwise the <c>DV_E_</c> result.</returns>
    private int Check(FormatEtc* format, out OfferedFormat? offered)
    {
        offered = null;
        if (format is null)
        {
            return OleConstants.InvalidPointer;
        }

        var found = Find(format->Format, format->Index);
        var isPrivate = found is null && _private.ContainsKey(format->Format);
        if (found is null && !isPrivate)
        {
            return OleConstants.InvalidFormat;
        }

        if (format->Aspect != OleConstants.AspectContent)
        {
            return OleConstants.InvalidAspect;
        }

        if ((format->Medium & (found?.Media ?? OleConstants.MediumGlobal)) == 0)
        {
            return OleConstants.InvalidMedium;
        }

        offered = found;
        return OleConstants.Ok;
    }

    /// <summary>Finds the offered format that answers a request.</summary>
    /// <param name="format">The clipboard format id.</param>
    /// <param name="index">The part of the aspect that is asked for; minus one asks for the first file of <c>FileContents</c>.</param>
    /// <returns>The offered format, or null.</returns>
    private OfferedFormat? Find(ushort format, int index)
    {
        foreach (var offered in _offered)
        {
            if (offered.Format == format && (offered.Index == -1 || offered.Index == index || (index == -1 && offered.Index == 0)))
            {
                return offered;
            }
        }

        return null;
    }

    /// <summary>Renders an offered format.</summary>
    /// <param name="offered">The offered format.</param>
    /// <returns>The contents, or null.</returns>
    /// <exception cref="NotSupportedException">The record holds an object that cannot be serialized without <c>BinaryFormatter</c>.</exception>
    private byte[]? Render(OfferedFormat offered)
    {
        foreach (var (name, data) in _records)
        {
            if (name == offered.Record)
            {
                var bytes = _renderers is not null && _renderers.TryGetValue(name, out var render) ? render() : data;
                return OleDataConverter.ToPayload(offered.Format, name, bytes, _services);
            }
        }

        return null;
    }

    /// <summary>Puts the contents of a format into the storage kind that was chosen.</summary>
    /// <param name="payload">The contents.</param>
    /// <param name="kind">The storage kind.</param>
    /// <param name="medium">Receives the storage.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    private int Deliver(byte[] payload, uint kind, StgMedium* medium)
    {
        var handle = kind switch
        {
            OleConstants.MediumStream => new ManagedStream(payload).Callable.Pointer,
            OleConstants.MediumEnhancedMetafile => _services.CreateEnhancedMetafile(payload),
            OleConstants.MediumMetafilePicture => MetafilePicture.Unpack(payload) is { } picture ? _services.CreateMetafilePicture(picture) : 0,
            _ => Store(payload),
        };

        if (handle == 0)
        {
            return OleConstants.OutOfMemory;
        }

        *medium = new() { Medium = kind, Handle = handle, Owner = 0 };
        return OleConstants.Ok;
    }

    /// <summary>Copies bytes into new global memory.</summary>
    /// <param name="payload">The bytes.</param>
    /// <returns>The handle, or zero.</returns>
    private nint Store(byte[] payload)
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

    /// <summary>Copies the contents of global memory.</summary>
    /// <param name="handle">The handle.</param>
    /// <returns>The bytes, or null when the memory cannot be locked.</returns>
    private byte[]? CopyGlobal(nint handle)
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
}

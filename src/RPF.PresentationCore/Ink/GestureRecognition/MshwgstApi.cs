// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/GestureRecognizer/NativeRecognizer.cs.
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32;

namespace MS.Internal.Ink.GestureRecognition;

/// <summary>
/// The functions of <c>mshwgst.dll</c>, the Tablet PC gesture recognizer. The library is loaded from the path that the registry names for the recognizer, and its functions are
/// called through function pointers, which needs no reflection and no marshalling stubs.
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed unsafe class MshwgstApi : IMshwgstApi
{
    /// <summary>The registry key of the gesture recognizer under <c>HKEY_LOCAL_MACHINE</c>.</summary>
    private const string RecognizerKey = @"SOFTWARE\MICROSOFT\TPG\SYSTEM RECOGNIZERS\{BED9A940-7D48-48E3-9A68-F4887A5A1B2E}";

    /// <summary>The name of the value that holds the path of the library.</summary>
    private const string RecognizerValueName = "RECOGNIZER DLL";

    /// <summary>The address of <c>CreateRecognizer</c>.</summary>
    private readonly delegate* unmanaged[Stdcall]<Guid*, nint*, int> _createRecognizer;

    /// <summary>The address of <c>DestroyRecognizer</c>.</summary>
    private readonly delegate* unmanaged[Stdcall]<nint, int> _destroyRecognizer;

    /// <summary>The address of <c>CreateContext</c>.</summary>
    private readonly delegate* unmanaged[Stdcall]<nint, nint*, int> _createContext;

    /// <summary>The address of <c>DestroyContext</c>.</summary>
    private readonly delegate* unmanaged[Stdcall]<nint, int> _destroyContext;

    /// <summary>The address of <c>AddStroke</c>.</summary>
    private readonly delegate* unmanaged[Stdcall]<nint, GesturePacketDescription*, uint, int*, GestureTransform*, int> _addStroke;

    /// <summary>The address of <c>SetEnabledUnicodeRanges</c>.</summary>
    private readonly delegate* unmanaged[Stdcall]<nint, uint, GestureCharacterRange*, int> _setEnabledUnicodeRanges;

    /// <summary>The address of <c>EndInkInput</c>.</summary>
    private readonly delegate* unmanaged[Stdcall]<nint, int> _endInkInput;

    /// <summary>The address of <c>Process</c>.</summary>
    private readonly delegate* unmanaged[Stdcall]<nint, int*, int> _process;

    /// <summary>The address of <c>GetAlternateList</c>, which is null when the library does not export it.</summary>
    private readonly delegate* unmanaged[Stdcall]<nint, GestureRecoRange*, uint*, nint*, int, int> _getAlternateList;

    /// <summary>The address of <c>DestroyAlternate</c>.</summary>
    private readonly delegate* unmanaged[Stdcall]<nint, int> _destroyAlternate;

    /// <summary>The address of <c>GetString</c>.</summary>
    private readonly delegate* unmanaged[Stdcall]<nint, GestureRecoRange*, uint*, char*, int> _getString;

    /// <summary>The address of <c>GetConfidenceLevel</c>.</summary>
    private readonly delegate* unmanaged[Stdcall]<nint, GestureRecoRange*, int*, int> _getConfidenceLevel;

    /// <summary>The address of <c>ResetContext</c>.</summary>
    private readonly delegate* unmanaged[Stdcall]<nint, int> _resetContext;

    /// <summary>The address of <c>GetLatticePtr</c>.</summary>
    private readonly delegate* unmanaged[Stdcall]<nint, nint*, int> _getLatticePtr;

    /// <summary>Initializes a new instance of the <see cref="MshwgstApi"/> class and looks up the functions of a loaded library.</summary>
    /// <param name="module">The handle of the library.</param>
    private MshwgstApi(nint module)
    {
        _createRecognizer = (delegate* unmanaged[Stdcall]<Guid*, nint*, int>)Export(module, nameof(CreateRecognizer));
        _destroyRecognizer = (delegate* unmanaged[Stdcall]<nint, int>)Export(module, nameof(DestroyRecognizer));
        _createContext = (delegate* unmanaged[Stdcall]<nint, nint*, int>)Export(module, nameof(CreateContext));
        _destroyContext = (delegate* unmanaged[Stdcall]<nint, int>)Export(module, nameof(DestroyContext));
        _addStroke = (delegate* unmanaged[Stdcall]<nint, GesturePacketDescription*, uint, int*, GestureTransform*, int>)Export(module, nameof(AddStroke));
        _setEnabledUnicodeRanges = (delegate* unmanaged[Stdcall]<nint, uint, GestureCharacterRange*, int>)Export(module, nameof(SetEnabledUnicodeRanges));
        _endInkInput = (delegate* unmanaged[Stdcall]<nint, int>)Export(module, nameof(EndInkInput));
        _process = (delegate* unmanaged[Stdcall]<nint, int*, int>)Export(module, nameof(Process));
        _getAlternateList = (delegate* unmanaged[Stdcall]<nint, GestureRecoRange*, uint*, nint*, int, int>)Export(module, nameof(GetAlternateList));
        _destroyAlternate = (delegate* unmanaged[Stdcall]<nint, int>)Export(module, nameof(DestroyAlternate));
        _getString = (delegate* unmanaged[Stdcall]<nint, GestureRecoRange*, uint*, char*, int>)Export(module, nameof(GetString));
        _getConfidenceLevel = (delegate* unmanaged[Stdcall]<nint, GestureRecoRange*, int*, int>)Export(module, nameof(GetConfidenceLevel));
        _resetContext = (delegate* unmanaged[Stdcall]<nint, int>)Export(module, nameof(ResetContext));
        _getLatticePtr = (delegate* unmanaged[Stdcall]<nint, nint*, int>)Export(module, nameof(GetLatticePtr));
    }

    /// <inheritdoc />
    public bool HasGetAlternateList => (nint)_getAlternateList != 0;

    /// <inheritdoc />
    public int CreateRecognizer(in Guid classId, out nint recognizer)
    {
        var id = classId;
        nint handle = 0;
        var hr = _createRecognizer(&id, &handle);
        recognizer = handle;
        return hr;
    }

    /// <inheritdoc />
    public int DestroyRecognizer(nint recognizer) => _destroyRecognizer(recognizer);

    /// <inheritdoc />
    public int CreateContext(nint recognizer, out nint context)
    {
        nint handle = 0;
        var hr = _createContext(recognizer, &handle);
        context = handle;
        return hr;
    }

    /// <inheritdoc />
    public int DestroyContext(nint context) => _destroyContext(context);

    /// <inheritdoc />
    public int ResetContext(nint context) => _resetContext(context);

    /// <inheritdoc />
    public int SetEnabledUnicodeRanges(nint context, ReadOnlySpan<GestureCharacterRange> ranges)
    {
        fixed (GestureCharacterRange* pinned = ranges)
        {
            return _setEnabledUnicodeRanges(context, (uint)ranges.Length, pinned);
        }
    }

    /// <inheritdoc />
    public int AddStroke(nint context, ReadOnlySpan<GesturePacketProperty> properties, ReadOnlySpan<int> packets, in GestureTransform transform)
    {
        var xform = transform;
        fixed (GesturePacketProperty* pinnedProperties = properties)
        fixed (int* pinnedPackets = packets)
        {
            var description = new GesturePacketDescription
            {
                PacketSize = (uint)(properties.Length * sizeof(int)),
                PropertyCount = (uint)properties.Length,
                Properties = (nint)pinnedProperties,
            };
            return _addStroke(context, &description, (uint)(packets.Length * sizeof(int)), pinnedPackets, &xform);
        }
    }

    /// <inheritdoc />
    public int EndInkInput(nint context) => _endInkInput(context);

    /// <inheritdoc />
    public int Process(nint context, out bool partialProcessing)
    {
        int partial;
        var hr = _process(context, &partial);
        partialProcessing = partial != 0;
        return hr;
    }

    /// <inheritdoc />
    public int GetAlternateList(nint context, ref GestureRecoRange range, ref uint count, Span<nint> alternates, int breaks)
    {
        fixed (GestureRecoRange* pinnedRange = &range)
        fixed (uint* pinnedCount = &count)
        fixed (nint* pinnedAlternates = alternates)
        {
            return _getAlternateList(context, pinnedRange, pinnedCount, pinnedAlternates, breaks);
        }
    }

    /// <inheritdoc />
    public int DestroyAlternate(nint alternate) => _destroyAlternate(alternate);

    /// <inheritdoc />
    public int GetString(nint alternate, out GestureRecoRange range, ref uint size, Span<char> text)
    {
        var found = default(GestureRecoRange);
        int hr;
        fixed (uint* pinnedSize = &size)
        fixed (char* pinnedText = text)
        {
            hr = _getString(alternate, &found, pinnedSize, pinnedText);
        }

        range = found;
        return hr;
    }

    /// <inheritdoc />
    public int GetConfidenceLevel(nint alternate, out GestureRecoRange range, out int confidence)
    {
        var found = default(GestureRecoRange);
        var level = 0;
        var hr = _getConfidenceLevel(alternate, &found, &level);
        range = found;
        confidence = level;
        return hr;
    }

    /// <inheritdoc />
    public int GetLatticePtr(nint context, out nint lattice)
    {
        nint address = 0;
        var hr = _getLatticePtr(context, &address);
        lattice = address;
        return hr;
    }

    /// <summary>Loads the library of the gesture recognizer from the path that the registry names.</summary>
    /// <returns>The functions, or <see langword="null"/> when the component is not installed or the library lacks a function.</returns>
    internal static MshwgstApi? TryLoad()
    {
        string? path;
        using (var key = Registry.LocalMachine.OpenSubKey(RecognizerKey))
        {
            path = key?.GetValue(RecognizerValueName) as string;
        }

        if (string.IsNullOrEmpty(path) || !NativeLibrary.TryLoad(path, out var module))
        {
            return null;
        }

        var api = new MshwgstApi(module);
        return api.HasRequiredFunctions() ? api : null;
    }

    /// <summary>Looks up an exported function.</summary>
    /// <param name="module">The handle of the library.</param>
    /// <param name="name">The name of the function.</param>
    /// <returns>The address of the function, or zero when the library does not export it.</returns>
    private static nint Export(nint module, string name) => NativeLibrary.TryGetExport(module, name, out var address) ? address : 0;

    /// <summary>Determines whether every function that is needed was found, which is every function but <c>GetAlternateList</c>.</summary>
    /// <returns><see langword="true"/> when the library can be used.</returns>
    private bool HasRequiredFunctions() => HasCreationFunctions() && HasInputFunctions() && HasResultFunctions();

    /// <summary>Determines whether the functions that create and destroy recognizers and contexts were found.</summary>
    /// <returns><see langword="true"/> when they were.</returns>
    private bool HasCreationFunctions() =>
        (nint)_createRecognizer != 0 && (nint)_destroyRecognizer != 0 && (nint)_createContext != 0 && (nint)_destroyContext != 0 && (nint)_resetContext != 0;

    /// <summary>Determines whether the functions that hand strokes to a context were found.</summary>
    /// <returns><see langword="true"/> when they were.</returns>
    private bool HasInputFunctions() => (nint)_addStroke != 0 && (nint)_setEnabledUnicodeRanges != 0 && (nint)_endInkInput != 0 && (nint)_process != 0;

    /// <summary>Determines whether the functions that read results were found.</summary>
    /// <returns><see langword="true"/> when they were.</returns>
    private bool HasResultFunctions() => (nint)_destroyAlternate != 0 && (nint)_getString != 0 && (nint)_getConfidenceLevel != 0 && (nint)_getLatticePtr != 0;
}

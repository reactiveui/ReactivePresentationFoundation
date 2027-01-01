// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextServicesContext.cs.
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>A document manager and its context in the Text Services Framework, called through the function tables.</summary>
internal sealed unsafe class Win32TsfDocument : ITsfDocument
{
    /// <summary>The <c>TF_POPF_ALL</c> flag that pops every context.</summary>
    private const uint PopAll = 1;

    /// <summary>The slot of <c>ITfContextOwnerCompositionServices::TerminateComposition</c>.</summary>
    private const int TerminateCompositionSlot = 7;

    /// <summary>The number of ranges that one call of the range enumerator fetches.</summary>
    private const uint RangesPerCall = 1;

    /// <summary>The eight-byte units of a <c>VARIANT</c>.</summary>
    private const int VariantWords = 2;

    /// <summary>The <c>CLSCTX_INPROC_SERVER</c> context.</summary>
    private const uint InProcessServer = 1;

    /// <summary>The number of display attributes that the cache starts with.</summary>
    private const int AttributeCapacity = 8;

    /// <summary>The number of runs that a read starts with.</summary>
    private const int RunCapacity = 4;

    /// <summary>The interface of the services that end a composition, <c>IID_ITfContextOwnerCompositionServices</c>.</summary>
    private static readonly Guid CompositionServices = new("86462810-593b-4916-9764-19c08e9ce110");

    /// <summary>The attributes of the display attribute guid atoms that were read, by atom.</summary>
    private readonly Dictionary<int, TsfDisplayAttribute> _attributes = [with(AttributeCapacity)];

    /// <summary>The api that created the document.</summary>
    private readonly Win32TsfApi _api;

    /// <summary>The interface pointer of the document manager, which <see cref="_document"/> keeps alive.</summary>
    private readonly nint _documentPointer;

    /// <summary>The interface pointer of the context, which <see cref="_context"/> keeps alive.</summary>
    private readonly nint _contextPointer;

    /// <summary>The reference that keeps the document manager alive.</summary>
    private readonly ComReference _document;

    /// <summary>The reference that keeps the context alive.</summary>
    private readonly ComReference _context;

    /// <summary>The edit cookie that the context gave its creator.</summary>
    private readonly uint _cookie;

    /// <summary>The window that the document belongs to.</summary>
    private readonly nint _window;

    /// <summary>Whether the document was disposed.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="Win32TsfDocument"/> class.</summary>
    /// <param name="api">The api that created the document.</param>
    /// <param name="document">The interface pointer of the document manager and the reference that this instance releases.</param>
    /// <param name="context">The interface pointer of the context and the reference that this instance releases.</param>
    /// <param name="cookie">The edit cookie of the context.</param>
    /// <param name="window">The window that the document belongs to.</param>
    internal Win32TsfDocument(Win32TsfApi api, (nint Pointer, ComReference Reference) document, (nint Pointer, ComReference Reference) context, uint cookie, nint window)
    {
        _api = api;
        _documentPointer = document.Pointer;
        _document = document.Reference;
        _contextPointer = context.Pointer;
        _context = context.Reference;
        _cookie = cookie;
        _window = window;
    }

    /// <inheritdoc />
    public void SetFocus(bool enabled)
    {
        if (_disposed)
        {
            return;
        }

        var manager = _api.Manager;
        var document = _documentPointer;
        nint previous;
        var associate = (delegate* unmanaged[Stdcall]<nint, nint, nint, nint*, int>)TsfClient.Slot(manager, TsfClient.ThreadAssociateFocusSlot);
        if (!OleConstants.Failed(associate(manager, _window, enabled ? document : 0, &previous)) && previous != 0)
        {
            _ = ComClient.Release(previous);
        }

        if (enabled)
        {
            _ = TsfClient.Call(manager, TsfClient.ThreadSetFocusSlot, document);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<ImePreeditRun>? ReadRuns(int start, int end)
    {
        if (_disposed || end <= start)
        {
            return null;
        }

        nint property;
        var context = _contextPointer;
        var attribute = TsfConstants.PropertyAttribute;
        var getProperty = (delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)TsfClient.Slot(context, TsfClient.ContextGetPropertySlot);
        if (OleConstants.Failed(getProperty(context, &attribute, &property)))
        {
            return null;
        }

        using var owned = ComReference.Acquire(property);
        _ = ComClient.Release(property);
        return ReadRuns(property, start, end);
    }

    /// <inheritdoc />
    public bool QueryReconversion(int start, int end, bool reconvert)
    {
        if (_disposed)
        {
            return false;
        }

        nint provider;
        var providerId = TsfConstants.SystemFunctionProvider;
        var manager = _api.Manager;
        var getProvider = (delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)TsfClient.Slot(manager, TsfClient.ThreadFunctionProviderSlot);
        if (OleConstants.Failed(getProvider(manager, &providerId, &provider)))
        {
            return false;
        }

        using var owned = ComReference.Acquire(provider);
        _ = ComClient.Release(provider);
        return QueryReconversion(provider, start, end, reconvert);
    }

    /// <inheritdoc />
    public void TerminateComposition()
    {
        if (_disposed || OleConstants.Failed(ComClient.QueryInterface(_contextPointer, CompositionServices, out var services)) || services == 0)
        {
            return;
        }

        _ = TsfClient.Call(services, TerminateCompositionSlot, 0);
        _ = ComClient.Release(services);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        var document = _documentPointer;
        _ = ((delegate* unmanaged[Stdcall]<nint, uint, int>)TsfClient.Slot(document, TsfClient.DocumentPopSlot))(document, PopAll);
        _context.Dispose();
        _document.Dispose();
    }

    /// <summary>Resolves the guid atom of a display attribute to the attribute.</summary>
    /// <param name="atom">The guid atom.</param>
    /// <param name="attribute">Receives the attribute.</param>
    /// <returns>True when the display attribute is known.</returns>
    private static bool TryResolveAttribute(int atom, out TsfDisplayAttribute attribute)
    {
        attribute = default;
        var categoryClass = TsfConstants.ClassCategoryManager;
        var categoryId = TsfConstants.CategoryManager;
        if (OleConstants.Failed(UnsafeNativeMethods.CoCreateInstance(&categoryClass, 0, InProcessServer, &categoryId, out var category)) || category == 0)
        {
            return false;
        }

        try
        {
            Guid guid;
            var getGuid = (delegate* unmanaged[Stdcall]<nint, int, Guid*, int>)TsfClient.Slot(category, TsfClient.CategoryGetGuidSlot);
            return !OleConstants.Failed(getGuid(category, atom, &guid)) && TryReadDisplayInfo(guid, out attribute);
        }
        finally
        {
            _ = ComClient.Release(category);
        }
    }

    /// <summary>Reads a display attribute from the display attribute manager.</summary>
    /// <param name="guid">The identity of the display attribute.</param>
    /// <param name="attribute">Receives the attribute.</param>
    /// <returns>True when the display attribute is known.</returns>
    private static bool TryReadDisplayInfo(Guid guid, out TsfDisplayAttribute attribute)
    {
        attribute = default;
        var managerClass = TsfConstants.ClassDisplayManager;
        var managerId = TsfConstants.DisplayManager;
        if (OleConstants.Failed(UnsafeNativeMethods.CoCreateInstance(&managerClass, 0, InProcessServer, &managerId, out var manager)) || manager == 0)
        {
            return false;
        }

        try
        {
            nint info;
            Guid owner;
            var getInfo = (delegate* unmanaged[Stdcall]<nint, Guid*, nint*, Guid*, int>)TsfClient.Slot(manager, TsfClient.DisplayManagerGetInfoSlot);
            if (OleConstants.Failed(getInfo(manager, &guid, &info, &owner)))
            {
                return false;
            }

            try
            {
                TsfDisplayAttribute read;
                if (OleConstants.Failed(TsfClient.Call(info, TsfClient.DisplayInfoGetAttributeSlot, (nint)(&read))))
                {
                    return false;
                }

                attribute = read;
                return true;
            }
            finally
            {
                _ = ComClient.Release(info);
            }
        }
        finally
        {
            _ = ComClient.Release(manager);
        }
    }

    /// <summary>Sets the extent of a range of the context through <c>ITfRangeACP</c>.</summary>
    /// <param name="range">The range.</param>
    /// <param name="start">The start.</param>
    /// <param name="end">The end.</param>
    /// <returns>True when the range accepted the extent.</returns>
    private static bool SetExtent(nint range, int start, int end)
    {
        if (OleConstants.Failed(ComClient.QueryInterface(range, TsfConstants.RangeAcp, out var acp)) || acp == 0)
        {
            return false;
        }

        try
        {
            var setExtent = (delegate* unmanaged[Stdcall]<nint, int, int, int>)TsfClient.Slot(acp, TsfClient.RangeSetExtentSlot);
            return !OleConstants.Failed(setExtent(acp, start, end - start));
        }
        finally
        {
            _ = ComClient.Release(acp);
        }
    }

    /// <summary>Asks the reconversion function whether a range can be reconverted, and reconverts it.</summary>
    /// <param name="function">The <c>ITfFnReconversion</c>.</param>
    /// <param name="range">The range, which has the extent of the selection.</param>
    /// <param name="reconvert">Whether to start the reconversion.</param>
    /// <returns>True when the range can be reconverted.</returns>
    private static bool Reconvert(nint function, nint range, bool reconvert)
    {
        nint converted;
        int convertible;
        var query = (delegate* unmanaged[Stdcall]<nint, nint, nint*, int*, int>)TsfClient.Slot(function, TsfClient.ReconversionQuerySlot);
        if (OleConstants.Failed(query(function, range, &converted, &convertible)) || convertible == 0)
        {
            return false;
        }

        try
        {
            return !reconvert || !OleConstants.Failed(TsfClient.Call(function, TsfClient.ReconversionReconvertSlot, converted));
        }
        finally
        {
            if (converted != 0)
            {
                _ = ComClient.Release(converted);
            }
        }
    }

    /// <summary>Reads the clauses of the composition from the attribute property.</summary>
    /// <param name="property">The <c>ITfProperty</c> of the display attributes.</param>
    /// <param name="start">The start of the composition.</param>
    /// <param name="end">The end of the composition.</param>
    /// <returns>The clauses, or null when the property has no values.</returns>
    private List<ImePreeditRun>? ReadRuns(nint property, int start, int end)
    {
        nint ranges;
        var enumerate = (delegate* unmanaged[Stdcall]<nint, uint, nint*, nint, int>)TsfClient.Slot(property, TsfClient.PropertyEnumRangesSlot);
        if (OleConstants.Failed(enumerate(property, _cookie, &ranges, 0)))
        {
            return null;
        }

        using var owned = ComReference.Acquire(ranges);
        _ = ComClient.Release(ranges);
        List<ImePreeditRun> runs = [with(RunCapacity)];
        var position = start;
        var next = (delegate* unmanaged[Stdcall]<nint, uint, nint*, uint*, int>)TsfClient.Slot(ranges, TsfClient.RangesNextSlot);
        nint range;
        uint fetched;
        while (!OleConstants.Failed(next(ranges, RangesPerCall, &range, &fetched)) && fetched != 0)
        {
            position = AddRange(property, range, (start, end), position, runs);
        }

        if (runs.Count == 0)
        {
            return null;
        }

        TsfDisplayAttribute.AddRun(runs, position - start, end - position, ImePreeditStyle.Input);
        return runs;
    }

    /// <summary>Adds the clause of one range of the property, with an input clause for the gap before it.</summary>
    /// <param name="property">The <c>ITfProperty</c>.</param>
    /// <param name="range">The range, which this method releases.</param>
    /// <param name="composition">The start and the end of the composition.</param>
    /// <param name="position">The end of the clauses so far.</param>
    /// <param name="runs">Receives the clause.</param>
    /// <returns>The end of the clauses after this one.</returns>
    private int AddRange(nint property, nint range, (int Start, int End) composition, int position, List<ImePreeditRun> runs)
    {
        try
        {
            if (TsfRanges.ReadExtent(range, false) is not (int rangeStart, int rangeEnd))
            {
                return position;
            }

            rangeStart = Math.Max(rangeStart, Math.Max(composition.Start, position));
            rangeEnd = Math.Min(rangeEnd, composition.End);
            if (rangeEnd <= rangeStart)
            {
                return position;
            }

            TsfDisplayAttribute.AddRun(runs, position - composition.Start, rangeStart - position, ImePreeditStyle.Input);
            var offset = rangeStart - composition.Start;
            var length = rangeEnd - rangeStart;
            var run = TryReadAttribute(property, range, out var attribute)
                ? attribute.ToRun(offset, length)
                : new(offset, length, ImePreeditStyle.Input);
            TsfDisplayAttribute.AddRun(runs, run);
            return rangeEnd;
        }
        finally
        {
            _ = ComClient.Release(range);
        }
    }

    /// <summary>Reads the display attribute that a range has.</summary>
    /// <param name="property">The <c>ITfProperty</c>.</param>
    /// <param name="range">The range.</param>
    /// <param name="attribute">Receives the attribute.</param>
    /// <returns>True when the range has an attribute.</returns>
    private bool TryReadAttribute(nint property, nint range, out TsfDisplayAttribute attribute)
    {
        attribute = default;
        var variant = stackalloc long[VariantWords];
        var getValue = (delegate* unmanaged[Stdcall]<nint, uint, nint, nint, int>)TsfClient.Slot(property, TsfClient.PropertyGetValueSlot);
        if (OleConstants.Failed(getValue(property, _cookie, range, (nint)variant)) || (ushort)variant[0] != TsfConstants.VariantInt)
        {
            return false;
        }

        var atom = (int)variant[1];
        if (_attributes.TryGetValue(atom, out attribute))
        {
            return true;
        }

        if (!TryResolveAttribute(atom, out attribute))
        {
            return false;
        }

        _attributes[atom] = attribute;
        return true;
    }

    /// <summary>Asks the reconversion function of the text services about a range, and reconverts it.</summary>
    /// <param name="provider">The system function provider.</param>
    /// <param name="start">The start of the range.</param>
    /// <param name="end">The end of the range.</param>
    /// <param name="reconvert">Whether to start the reconversion.</param>
    /// <returns>True when the range can be reconverted.</returns>
    private bool QueryReconversion(nint provider, int start, int end, bool reconvert)
    {
        var noGuid = Guid.Empty;
        var functionId = TsfConstants.FnReconversion;
        nint function;
        var getFunction = (delegate* unmanaged[Stdcall]<nint, Guid*, Guid*, nint*, int>)TsfClient.Slot(provider, TsfClient.ProviderGetFunctionSlot);
        if (OleConstants.Failed(getFunction(provider, &noGuid, &functionId, &function)))
        {
            return false;
        }

        using var owned = ComReference.Acquire(function);
        _ = ComClient.Release(function);
        nint range;
        var context = _contextPointer;
        var getStart = (delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)TsfClient.Slot(context, TsfClient.ContextGetStartSlot);
        if (OleConstants.Failed(getStart(context, _cookie, &range)))
        {
            return false;
        }

        using var ownedRange = ComReference.Acquire(range);
        _ = ComClient.Release(range);
        return SetExtent(range, start, end) && Reconvert(function, range, reconvert);
    }
}

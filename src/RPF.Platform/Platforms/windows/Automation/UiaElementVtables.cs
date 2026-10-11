// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Automation/ElementProxy.cs.

using System.Windows.Automation.Provider;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The function tables of the element interfaces.</summary>
/// <remarks><c>IRawElementProviderSimple</c>, <c>IRawElementProviderFragment</c>, <c>IRawElementProviderFragmentRoot</c> and <c>IRawElementProviderAdviseEvents</c>.</remarks>
internal static unsafe class UiaElementVtables
{
    /// <summary>The interface id of <c>IRawElementProviderSimple</c>.</summary>
    internal static readonly Guid SimpleIid = new("d6dd68d1-86fd-4332-8666-9abedea2d24c");

    /// <summary>The interface id of <c>IRawElementProviderFragment</c>.</summary>
    internal static readonly Guid FragmentIid = new("f7063da8-8359-439c-9297-bbc5299a7d87");

    /// <summary>The interface id of <c>IRawElementProviderFragmentRoot</c>.</summary>
    internal static readonly Guid RootIid = new("620ce2a5-ab8f-40a9-86cb-de3c75599b58");

    /// <summary>The interface id of <c>IRawElementProviderAdviseEvents</c>.</summary>
    internal static readonly Guid AdviseIid = new("a407b27b-0f6d-4427-9292-473c7bf93258");

    /// <summary>The interface id of <c>IRawElementProviderHwndOverride</c>.</summary>
    internal static readonly Guid OverrideIid = new("1d5df27c-8947-4425-b8d9-79787bb460b8");

    /// <summary>The number of methods of <c>IRawElementProviderSimple</c>.</summary>
    private const int SimpleMethods = 4;

    /// <summary>The number of methods of <c>IRawElementProviderFragment</c>.</summary>
    private const int FragmentMethods = 6;

    /// <summary>The number of methods of <c>IRawElementProviderFragmentRoot</c>.</summary>
    private const int RootMethods = 2;

    /// <summary>The number of methods of <c>IRawElementProviderAdviseEvents</c>.</summary>
    private const int AdviseMethods = 2;

    /// <summary>The number of methods of <c>IRawElementProviderHwndOverride</c>: the four of <c>IRawElementProviderSimple</c> and its own.</summary>
    private const int OverrideMethods = 5;

    /// <summary>The function table of <c>IRawElementProviderSimple</c>.</summary>
    private static readonly nint* SimpleVtable = BuildSimple();

    /// <summary>The function table of <c>IRawElementProviderFragment</c>.</summary>
    private static readonly nint* FragmentVtable = BuildFragment();

    /// <summary>The function table of <c>IRawElementProviderFragmentRoot</c>.</summary>
    private static readonly nint* RootVtable = BuildRoot();

    /// <summary>The function table of <c>IRawElementProviderAdviseEvents</c>.</summary>
    private static readonly nint* AdviseVtable = BuildAdvise();

    /// <summary>The function table of <c>IRawElementProviderHwndOverride</c>.</summary>
    private static readonly nint* OverrideVtable = BuildOverride();

    /// <summary>Creates the native object of a provider with the interfaces that the provider supports.</summary>
    /// <param name="bridge">The bridge that owns the object.</param>
    /// <param name="provider">The managed provider.</param>
    /// <returns>The native object, with <c>IRawElementProviderSimple</c> as its identity.</returns>
    internal static UiaComObject Create(UiaBridge bridge, IRawElementProviderSimple provider)
    {
        List<(Guid Iid, nint Vtable)> interfaces = [];
        interfaces.Add((SimpleIid, (nint)SimpleVtable));
        if (provider is IRawElementProviderFragment)
        {
            interfaces.Add((FragmentIid, (nint)FragmentVtable));
        }

        if (provider is IRawElementProviderFragmentRoot)
        {
            interfaces.Add((RootIid, (nint)RootVtable));
            interfaces.Add((AdviseIid, (nint)AdviseVtable));
        }

        if (provider is IRawElementProviderHwndOverride)
        {
            interfaces.Add((OverrideIid, (nint)OverrideVtable));
        }

        return new(new UiaElement(bridge, provider), [.. interfaces]);
    }

    /// <summary>Builds the function table of <c>IRawElementProviderSimple</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildSimple()
    {
        UiaVtableBuilder builder = new(SimpleMethods);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&GetProviderOptions);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int, nint*, int>)&GetPatternProvider);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int, UiaVariant*, int>)&GetPropertyValue);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetHostRawElementProvider);
        return builder.Table;
    }

    /// <summary>Builds the function table of <c>IRawElementProviderFragment</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildFragment()
    {
        UiaVtableBuilder builder = new(FragmentMethods);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int, nint*, int>)&Navigate);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetRuntimeId);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, UiaRect*, int>)&GetBoundingRectangle);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetEmbeddedFragmentRoots);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int>)&SetFocus);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetFragmentRoot);
        return builder.Table;
    }

    /// <summary>Builds the function table of <c>IRawElementProviderFragmentRoot</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildRoot()
    {
        UiaVtableBuilder builder = new(RootMethods);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, double, double, nint*, int>)&ElementProviderFromPoint);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetFocus);
        return builder.Table;
    }

    /// <summary>Builds the function table of <c>IRawElementProviderAdviseEvents</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildAdvise()
    {
        UiaVtableBuilder builder = new(AdviseMethods);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int, nint, int>)&AdviseEventAdded);
        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, int, nint, int>)&AdviseEventRemoved);
        return builder.Table;
    }

    /// <summary>Builds the function table of <c>IRawElementProviderHwndOverride</c>, which starts with the methods of <c>IRawElementProviderSimple</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildOverride()
    {
        UiaVtableBuilder builder = new(OverrideMethods);
        for (var method = 0; method < SimpleMethods; method++)
        {
            builder.Add(SimpleVtable[ComCallable.UnknownSlots + method]);
        }

        builder.Add((nint)(delegate* unmanaged[Stdcall]<nint, nint, nint*, int>)&GetOverrideProviderForHwnd);
        return builder.Table;
    }

    /// <summary>The <c>IRawElementProviderSimple::get_ProviderOptions</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the options.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetProviderOptions(nint self, int* result) =>
        UiaThunk.Get<UiaElement, int>(self, result, static t => t.ReadOptions());

    /// <summary>The <c>IRawElementProviderSimple::GetPatternProvider</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="patternId">The pattern identifier.</param>
    /// <param name="result">Receives the pattern object, or zero.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetPatternProvider(nint self, int patternId, nint* result) =>
        UiaThunk.GetWith<UiaElement, int, nint>(self, patternId, result, static (t, id) => t.ReadPattern(id));

    /// <summary>The <c>IRawElementProviderSimple::GetPropertyValue</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="propertyId">The property identifier.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetPropertyValue(nint self, int propertyId, UiaVariant* result) =>
        UiaThunk.GetWith<UiaElement, int, UiaVariant>(self, propertyId, result, static (t, id) => t.ReadProperty(id));

    /// <summary>The <c>IRawElementProviderSimple::get_HostRawElementProvider</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the provider of the window, or zero.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetHostRawElementProvider(nint self, nint* result) =>
        UiaThunk.Get<UiaElement, nint>(self, result, static t => t.ReadHost());

    /// <summary>The <c>IRawElementProviderHwndOverride::GetOverrideProviderForHwnd</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="window">The handle of the child window.</param>
    /// <param name="result">Receives the provider that replaces the provider of the window, or zero.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetOverrideProviderForHwnd(nint self, nint window, nint* result) =>
        UiaThunk.GetWith<UiaElement, nint, nint>(self, window, result, static (t, handle) => t.ReadOverride(handle));

    /// <summary>The <c>IRawElementProviderFragment::Navigate</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="direction">The direction.</param>
    /// <param name="result">Receives the element, or zero.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int Navigate(nint self, int direction, nint* result) =>
        UiaThunk.GetWith<UiaElement, int, nint>(self, direction, result, static (t, d) => t.Navigate(d));

    /// <summary>The <c>IRawElementProviderFragment::GetRuntimeId</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the array of integers.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetRuntimeId(nint self, nint* result) =>
        UiaThunk.Get<UiaElement, nint>(self, result, static t => t.ReadRuntimeId());

    /// <summary>The <c>IRawElementProviderFragment::get_BoundingRectangle</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the rectangle.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetBoundingRectangle(nint self, UiaRect* result) =>
        UiaThunk.Get<UiaElement, UiaRect>(self, result, static t => t.ReadBounds());

    /// <summary>The <c>IRawElementProviderFragment::GetEmbeddedFragmentRoots</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the array of elements, or zero.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetEmbeddedFragmentRoots(nint self, nint* result) =>
        UiaThunk.Get<UiaElement, nint>(self, result, static t => t.ReadEmbeddedRoots());

    /// <summary>The <c>IRawElementProviderFragment::SetFocus</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int SetFocus(nint self) => UiaThunk.Call<UiaElement>(self, static t => t.Focus());

    /// <summary>The <c>IRawElementProviderFragment::get_FragmentRoot</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the root, or zero.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetFragmentRoot(nint self, nint* result) =>
        UiaThunk.Get<UiaElement, nint>(self, result, static t => t.ReadFragmentRoot());

    /// <summary>The <c>IRawElementProviderFragmentRoot::ElementProviderFromPoint</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="x">The horizontal screen position.</param>
    /// <param name="y">The vertical screen position.</param>
    /// <param name="result">Receives the element, or zero.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int ElementProviderFromPoint(nint self, double x, double y, nint* result) =>
        UiaThunk.GetWith<UiaElement, (double X, double Y), nint>(self, (x, y), result, static (t, point) => t.ElementFromPoint(point));

    /// <summary>The <c>IRawElementProviderFragmentRoot::GetFocus</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the element, or zero.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetFocus(nint self, nint* result) =>
        UiaThunk.Get<UiaElement, nint>(self, result, static t => t.ReadFocus());

    /// <summary>The <c>IRawElementProviderAdviseEvents::AdviseEventAdded</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="eventId">The event identifier.</param>
    /// <param name="properties">The <c>SAFEARRAY</c> of properties that the client watches, or zero.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int AdviseEventAdded(nint self, int eventId, nint properties) =>
        UiaThunk.Call<UiaElement, (int EventId, nint Properties, bool Added)>(
            self,
            (eventId, properties, true),
            static (t, advice) => t.Advise((advice.EventId, UiaValueConverter.ReadArray<int>(t.Bridge.Services, advice.Properties), advice.Added)));

    /// <summary>The <c>IRawElementProviderAdviseEvents::AdviseEventRemoved</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="eventId">The event identifier.</param>
    /// <param name="properties">The <c>SAFEARRAY</c> of properties that the client watched, or zero.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int AdviseEventRemoved(nint self, int eventId, nint properties) =>
        UiaThunk.Call<UiaElement, (int EventId, nint Properties, bool Added)>(
            self,
            (eventId, properties, false),
            static (t, advice) => t.Advise((advice.EventId, UiaValueConverter.ReadArray<int>(t.Bridge.Services, advice.Properties), advice.Added)));
}

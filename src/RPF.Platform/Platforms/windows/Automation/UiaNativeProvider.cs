// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation.Provider;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>A managed view of a native <c>IRawElementProviderSimple</c>, such as the provider that UI Automation keeps for a window.</summary>
/// <remarks>The patterns of a native provider are reachable from managed code through <see cref="UiaNativePatterns"/>; patterns that it does not know report null.</remarks>
internal sealed unsafe class UiaNativeProvider : IRawElementProviderSimple, IDisposable
{
    /// <summary>The slot of <c>IRawElementProviderSimple::get_ProviderOptions</c>.</summary>
    private const int OptionsSlot = 3;

    /// <summary>The slot of <c>IRawElementProviderSimple::GetPatternProvider</c>.</summary>
    private const int PatternSlot = 4;

    /// <summary>The slot of <c>IRawElementProviderSimple::GetPropertyValue</c>.</summary>
    private const int PropertySlot = 5;

    /// <summary>The slot of <c>IRawElementProviderSimple::get_HostRawElementProvider</c>.</summary>
    private const int HostSlot = 6;

    /// <summary>The operating system services.</summary>
    private readonly IUiaServices _services;

    /// <summary>The reference to the native provider.</summary>
    private readonly ComReference _reference;

    /// <summary>Initializes a new instance of the <see cref="UiaNativeProvider"/> class.</summary>
    /// <param name="services">The operating system services.</param>
    /// <param name="pointer">The interface pointer; this instance takes its own reference.</param>
    private UiaNativeProvider(IUiaServices services, nint pointer)
    {
        _services = services;
        Pointer = pointer;
        _reference = ComReference.Acquire(pointer);
    }

    /// <inheritdoc/>
    public ProviderOptions ProviderOptions
    {
        get
        {
            int options = 0;
            var result = ((delegate* unmanaged[Stdcall]<nint, int*, int>)Slot(OptionsSlot))(Pointer, &options);
            return result < 0 ? ProviderOptions.ServerSideProvider : (ProviderOptions)options;
        }
    }

    /// <inheritdoc/>
    public IRawElementProviderSimple HostRawElementProvider
    {
        get
        {
            var result = ReadHost(out var host);
            return result < 0 || host == 0 ? null! : Wrap(_services, host);
        }
    }

    /// <summary>Gets the native interface pointer, which stays valid until this instance is disposed.</summary>
    internal nint Pointer { get; }

    /// <inheritdoc/>
    public object GetPatternProvider(int patternId)
    {
        var unknown = RequestPattern(patternId, out var result);
        if (result < 0 || unknown == 0)
        {
            return null!;
        }

        var provider = UiaNativePatterns.Wrap(_services, patternId, unknown);
        _ = ComClient.Release(unknown);
        return provider!;
    }

    /// <inheritdoc/>
    public object GetPropertyValue(int propertyId)
    {
        UiaVariant variant = default;
        var result = ((delegate* unmanaged[Stdcall]<nint, int, UiaVariant*, int>)Slot(PropertySlot))(Pointer, propertyId, &variant);
        if (result < 0)
        {
            return null!;
        }

        var value = UiaValueConverter.Read(_services, variant);
        _services.ClearVariant(&variant);
        return value!;
    }

    /// <inheritdoc/>
    public void Dispose() => _reference.Dispose();

    /// <summary>Wraps a native provider that the caller owns a reference of; the reference is released.</summary>
    /// <param name="services">The operating system services.</param>
    /// <param name="pointer">The interface pointer.</param>
    /// <returns>The managed view.</returns>
    internal static UiaNativeProvider Wrap(IUiaServices services, nint pointer)
    {
        UiaNativeProvider provider = new(services, pointer);
        _ = ComClient.Release(pointer);
        return provider;
    }

    /// <summary>Gets the native pointer of an element that managed code passes to a native provider.</summary>
    /// <param name="provider">The element, or null.</param>
    /// <param name="name">The name of the parameter.</param>
    /// <returns>The <c>IRawElementProviderSimple</c> pointer, or zero for null.</returns>
    /// <exception cref="ArgumentException">The element is not a managed view of a native provider.</exception>
    internal static nint PointerOf(IRawElementProviderSimple? provider, string name) => provider switch
    {
        null => 0,
        UiaNativeProvider native => native.Pointer,
        _ => throw new ArgumentException("The element is not an element of a native provider.", name),
    };

    /// <summary>Calls <c>GetPatternProvider</c>.</summary>
    /// <param name="patternId">The pattern identifier.</param>
    /// <param name="result">Receives the <c>HRESULT</c>.</param>
    /// <returns>The <c>IUnknown</c> pointer of the pattern object, which the caller releases, or zero.</returns>
    private nint RequestPattern(int patternId, out int result)
    {
        nint unknown = 0;
        result = ((delegate* unmanaged[Stdcall]<nint, int, nint*, int>)Slot(PatternSlot))(Pointer, patternId, &unknown);
        return unknown;
    }

    /// <summary>Reads the function pointer in a slot of the native provider.</summary>
    /// <param name="slot">The slot.</param>
    /// <returns>The function pointer.</returns>
    private nint Slot(int slot) => (*(nint**)Pointer)[slot];

    /// <summary>Calls <c>get_HostRawElementProvider</c>.</summary>
    /// <param name="host">Receives the interface pointer of the host provider, which the caller owns.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    private int ReadHost(out nint host)
    {
        nint value = 0;
        var result = ((delegate* unmanaged[Stdcall]<nint, nint*, int>)Slot(HostSlot))(Pointer, &value);
        host = value;
        return result;
    }
}

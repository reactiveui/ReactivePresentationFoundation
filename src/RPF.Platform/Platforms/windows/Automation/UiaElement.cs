// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Automation/ElementProxy.cs.

using System.Windows.Automation;
using System.Windows.Automation.Provider;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The managed side of the native element of a provider.</summary>
/// <remarks>It answers the simple, fragment, fragment root and advise events interfaces over a managed provider. Every method here runs on the thread of the provider.</remarks>
/// <param name="bridge">The bridge that owns the element.</param>
/// <param name="provider">The managed provider.</param>
internal sealed unsafe class UiaElement(UiaBridge bridge, IRawElementProviderSimple provider) : IUiaTarget
{
    /// <inheritdoc/>
    public UiaBridge Bridge { get; } = bridge;

    /// <summary>Gets the managed provider.</summary>
    internal IRawElementProviderSimple Provider { get; } = provider;

    /// <summary>Gets or sets the handle of the window whose provider this element is, or zero for an element inside a window.</summary>
    internal nint Host
    {
        get => Volatile.Read(ref field);
        set => Volatile.Write(ref field, value);
    }

    /// <summary>Gets the provider options; an element that is the provider of a window is a server-side provider that UI Automation merges with the window.</summary>
    /// <returns>The options.</returns>
    internal int ReadOptions() => (int)Provider.ProviderOptions;

    /// <summary>Gets the native object of a pattern.</summary>
    /// <param name="patternId">The pattern identifier.</param>
    /// <returns>The interface pointer, which the receiver releases, or zero when the pattern is not supported.</returns>
    internal nint ReadPattern(int patternId)
    {
        var pattern = UiaPatterns.Create(Bridge, patternId, Provider.GetPatternProvider(patternId == UiaConstants.Text2PatternId ? TextPatternIdentifiers.Pattern.Id : patternId));
        return pattern?.Acquire(OleConstants.IUnknown) ?? 0;
    }

    /// <summary>Gets the provider that replaces the provider of a child window.</summary>
    /// <param name="window">The handle of the child window.</param>
    /// <returns>The <c>IRawElementProviderSimple</c> pointer, which the receiver releases, or zero when the provider is not an override provider or has none for the window.</returns>
    internal nint ReadOverride(nint window) =>
        Provider is IRawElementProviderHwndOverride hwndOverride ? Bridge.Pointer(hwndOverride.GetOverrideProviderForHwnd(window), UiaElementVtables.SimpleIid) : 0;

    /// <summary>Gets the value of a property as a variant, which the receiver clears.</summary>
    /// <param name="propertyId">The property identifier.</param>
    /// <returns>The variant; unsupported properties are empty.</returns>
    internal UiaVariant ReadProperty(int propertyId)
    {
        UiaVariant variant = default;
        var value = Provider.GetPropertyValue(propertyId);
        value = Bridge.ToScreenValue(Provider, propertyId, value);
        UiaValueConverter.Write(Bridge, value, &variant);
        return variant;
    }

    /// <summary>Gets the provider that UI Automation keeps for the window of this element.</summary>
    /// <returns>The interface pointer, which the receiver releases, or zero for an element inside a window.</returns>
    internal nint ReadHost()
    {
        var host = Host;
        if (host != 0)
        {
            return Bridge.Services.HostProviderFromWindow(host, out var pointer) < 0 ? 0 : pointer;
        }

        return Bridge.Pointer(Provider.HostRawElementProvider, UiaElementVtables.SimpleIid);
    }

    /// <summary>Gets the element that lies in a direction.</summary>
    /// <param name="direction">The <c>NavigateDirection</c>.</param>
    /// <returns>The <c>IRawElementProviderFragment</c> pointer, which the receiver releases, or zero.</returns>
    internal nint Navigate(int direction) => Provider is IRawElementProviderFragment fragment
        ? Bridge.Pointer(fragment.Navigate((NavigateDirection)direction), UiaElementVtables.FragmentIid)
        : 0;

    /// <summary>Gets the runtime identifier.</summary>
    /// <returns>The <c>SAFEARRAY</c> of integers, which the receiver frees, or zero.</returns>
    internal nint ReadRuntimeId() => Provider is IRawElementProviderFragment fragment ? Bridge.IntArray(fragment.GetRuntimeId()) : 0;

    /// <summary>Gets the bounding rectangle in screen pixels.</summary>
    /// <returns>The rectangle.</returns>
    internal UiaRect ReadBounds() => Provider is IRawElementProviderFragment fragment ? Bridge.ToScreen(Provider, fragment.BoundingRectangle) : default;

    /// <summary>Gets the embedded fragment roots.</summary>
    /// <returns>The <c>SAFEARRAY</c> of interface pointers, which the receiver frees, or zero.</returns>
    internal nint ReadEmbeddedRoots() => Provider is IRawElementProviderFragment fragment ? Bridge.ElementArray(fragment.GetEmbeddedFragmentRoots()) : 0;

    /// <summary>Moves the keyboard focus to the element.</summary>
    internal void Focus() => (Provider as IRawElementProviderFragment)?.SetFocus();

    /// <summary>Gets the root of the fragment.</summary>
    /// <returns>The <c>IRawElementProviderFragmentRoot</c> pointer, which the receiver releases, or zero.</returns>
    internal nint ReadFragmentRoot() => Provider is IRawElementProviderFragment fragment ? Bridge.Pointer(fragment.FragmentRoot, UiaElementVtables.RootIid) : 0;

    /// <summary>Finds the element at a point.</summary>
    /// <param name="point">The point in screen pixels.</param>
    /// <returns>The <c>IRawElementProviderFragment</c> pointer, which the receiver releases, or zero.</returns>
    internal nint ElementFromPoint((double X, double Y) point)
    {
        if (Provider is not IRawElementProviderFragmentRoot root)
        {
            return 0;
        }

        var local = Bridge.FromScreen(Provider, point.X, point.Y);
        return Bridge.Pointer(root.ElementProviderFromPoint(local.X, local.Y), UiaElementVtables.FragmentIid);
    }

    /// <summary>Finds the element that has the keyboard focus.</summary>
    /// <returns>The <c>IRawElementProviderFragment</c> pointer, which the receiver releases, or zero.</returns>
    internal nint ReadFocus() => Provider is IRawElementProviderFragmentRoot root ? Bridge.Pointer(root.GetFocus(), UiaElementVtables.FragmentIid) : 0;

    /// <summary>Tells the element that a client listens for an event, or stopped listening.</summary>
    /// <param name="advice">The event, the properties of the client and whether it listens now.</param>
    internal void Advise((int EventId, int[]? Properties, bool Added) advice)
    {
        if (advice.Added)
        {
            Bridge.Events.Add(advice.EventId);
        }
        else
        {
            Bridge.Events.Remove(advice.EventId);
        }

        if (Provider is not IRawElementProviderAdviseEvents listener)
        {
            return;
        }

        var properties = advice.Properties ?? [];
        if (advice.Added)
        {
            listener.AdviseEventAdded(advice.EventId, properties);
        }
        else
        {
            listener.AdviseEventRemoved(advice.EventId, properties);
        }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/MS/Internal/Automation/ProxyManager.cs.
using System.Reflection;
using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace MS.Internal.Automation;

/// <summary>Holds the client-side provider descriptions a client registered.</summary>
internal static class ClientSideProviders
{
    /// <summary>The object identifier of the client area.</summary>
    private const int ObjectIdClient = -4;

    /// <summary>Serializes changes.</summary>
    private static readonly Lock Gate = new();

    /// <summary>The registered descriptions, most recently registered first.</summary>
    private static ClientSideProviderDescription[] _descriptions = [];

    /// <summary>The recorded assembly names.</summary>
    private static AssemblyName[] _assemblies = [];

    /// <summary>Gets the recorded assembly names.</summary>
    internal static AssemblyName[] Assemblies => Volatile.Read(ref _assemblies);

    /// <summary>Records an assembly name.</summary>
    /// <param name="name">The name.</param>
    internal static void RecordAssembly(AssemblyName name)
    {
        lock (Gate)
        {
            _assemblies = [.. _assemblies, name];
        }
    }

    /// <summary>Registers descriptions ahead of the ones registered before.</summary>
    /// <param name="descriptions">The descriptions.</param>
    internal static void Register(ClientSideProviderDescription[] descriptions)
    {
        lock (Gate)
        {
            _descriptions = [.. descriptions, .. _descriptions];
        }
    }

    /// <summary>Asks the registered factories for a provider for a handle.</summary>
    /// <param name="hwnd">The handle.</param>
    /// <returns>The provider of the first factory that returns one, or null.</returns>
    internal static IRawElementProviderSimple? Create(IntPtr hwnd)
    {
        foreach (var description in Volatile.Read(ref _descriptions))
        {
            if (description.ClassName is not null || description.ImageName is not null || description.ClientSideProviderFactoryCallback is null)
            {
                continue;
            }

            if (description.ClientSideProviderFactoryCallback(hwnd, 0, ObjectIdClient) is { } provider)
            {
                return provider;
            }
        }

        return null;
    }
}

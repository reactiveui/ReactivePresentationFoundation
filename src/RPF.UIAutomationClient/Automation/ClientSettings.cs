// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the client settings.</summary>
public static class ClientSettings
{
    /// <summary>Performs the register client side provider assembly operation.</summary>
    /// <param name="assemblyName">The assembly name.</param>
    public static void RegisterClientSideProviderAssembly(AssemblyName assemblyName) =>
        throw new NotSupportedException("ClientSettings.RegisterClientSideProviderAssembly is not implemented by RPF yet.");

    /// <summary>Performs the register client side providers operation.</summary>
    /// <param name="clientSideProviderDescription">The client side provider description.</param>
    public static void RegisterClientSideProviders(ClientSideProviderDescription[] clientSideProviderDescription) =>
        throw new NotSupportedException("ClientSettings.RegisterClientSideProviders is not implemented by RPF yet.");
}

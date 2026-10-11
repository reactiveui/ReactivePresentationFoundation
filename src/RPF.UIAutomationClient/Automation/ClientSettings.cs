// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/ClientSettings.cs.
using System.Reflection;
using MS.Internal.Automation;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Registers client-side providers, which supply an element for a native window that has no provider of its own.</summary>
public static class ClientSettings
{
    /// <summary>Records the name of an assembly that holds client-side providers.</summary>
    /// <remarks>
    /// RPF does not load the assembly: finding its description table needs reflection, which Native AOT does not allow.
    /// The name is only recorded; register the descriptions with <see cref="RegisterClientSideProviders"/>.
    /// </remarks>
    /// <param name="assemblyName">The name of the assembly.</param>
    public static void RegisterClientSideProviderAssembly(AssemblyName assemblyName)
    {
        ArgumentNullException.ThrowIfNull(assemblyName);
        ClientSideProviders.RecordAssembly(assemblyName);
    }

    /// <summary>Registers client-side providers.</summary>
    /// <remarks>
    /// <see cref="AutomationElement.FromHandle"/> calls the factory of a description for a handle that no window of this process has.
    /// A description with no class name and no image name matches every handle.
    /// RPF knows no native window class or image of a handle, so a description with either is kept but never matches.
    /// </remarks>
    /// <param name="clientSideProviderDescription">The descriptions.</param>
    public static void RegisterClientSideProviders(ClientSideProviderDescription[] clientSideProviderDescription)
    {
        ArgumentNullException.ThrowIfNull(clientSideProviderDescription);
        ClientSideProviders.Register(clientSideProviderDescription);
    }
}

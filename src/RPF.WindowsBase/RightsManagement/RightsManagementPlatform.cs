// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using MS.Internal.Security.RightsManagement;

namespace System.Security.RightsManagement;

/// <summary>Selects the rights management service. Only Windows has one, the AD RMS client; Linux and macOS have no rights management client.</summary>
internal static class RightsManagementPlatform
{
    /// <summary>The client of this system, created on first use.</summary>
    private static IRightsManagementClient? _systemClient;

    /// <summary>Gets or sets a client that replaces the system client. Tests set it to a fake; production code never does.</summary>
    internal static IRightsManagementClient? ClientOverride { get; set; }

    /// <summary>Creates the exception thrown by an operation that requires the Windows Rights Management service.</summary>
    /// <param name="operation">The name of the unsupported operation.</param>
    /// <returns>A <see cref="PlatformNotSupportedException"/> that names the operation.</returns>
    internal static PlatformNotSupportedException Unsupported(string operation) =>
        new($"{operation} requires the Windows Rights Management service (the AD RMS client, msdrm.dll), which is not available on this system.");

    /// <summary>Returns the client that is available on this system.</summary>
    /// <param name="operation">The name of the operation that needs the client, for the exception message.</param>
    /// <returns>The client.</returns>
    /// <exception cref="PlatformNotSupportedException">This system has no rights management client.</exception>
    internal static IRightsManagementClient GetClient(string operation)
    {
        var client = ClientOverride ?? (_systemClient ??= CreateSystemClient());
        return client.IsAvailable ? client : throw Unsupported(operation);
    }

    /// <summary>Creates the client of this system.</summary>
    /// <returns>The Windows client when <c>msdrm.dll</c> loads; otherwise a client that reports that it is unavailable.</returns>
    private static IRightsManagementClient CreateSystemClient()
    {
        IRightsManagementClient? client = OperatingSystem.IsWindows() ? CreateWindowsClient() : null;
        return client ?? UnavailableRightsManagementClient.Instance;
    }

    /// <summary>Creates the client of Windows.</summary>
    /// <returns>The client, or <see langword="null"/> when <c>msdrm.dll</c> is not installed.</returns>
    [SupportedOSPlatform("windows")]
    private static MsDrmClient? CreateWindowsClient() => MsDrmClient.TryCreate();
}

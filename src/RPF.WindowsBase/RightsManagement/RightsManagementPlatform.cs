// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace System.Security.RightsManagement;

/// <summary>Reports operations that need the Windows Rights Management service, which RPF does not implement.</summary>
/// <remarks>
/// WPF delegates license parsing, binding, signing, encryption and activation to msdrm.dll. RPF keeps the public
/// surface and every managed check that precedes those calls, then fails explicitly instead of returning a result.
/// </remarks>
internal static class RightsManagementPlatform
{
    /// <summary>Creates the exception thrown by an operation that requires the Windows Rights Management service.</summary>
    /// <param name="operation">The name of the unsupported operation.</param>
    /// <returns>A <see cref="PlatformNotSupportedException"/> that names the operation.</returns>
    internal static PlatformNotSupportedException Unsupported(string operation) =>
        new($"{operation} requires the Windows Rights Management service, which RPF does not implement yet.");
}

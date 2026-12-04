// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/Security/RightsManagement/NativeRightsManagementAPIsConstants.cs.

namespace MS.Internal.Security.RightsManagement;

/// <summary>The kinds of handle that the AD RMS client returns, each closed by its own function.</summary>
internal enum DrmHandleKind
{
    /// <summary>A client or license storage session, closed by <c>DRMCloseSession</c>.</summary>
    Session,

    /// <summary>A bound license, enabling bits coder or default library, closed by <c>DRMCloseHandle</c>.</summary>
    General,

    /// <summary>An unbound license query, closed by <c>DRMCloseQueryHandle</c>.</summary>
    Query,

    /// <summary>A secure environment, closed by <c>DRMCloseEnvironmentHandle</c>.</summary>
    Environment,

    /// <summary>An issuance license, user or right, closed by <c>DRMClosePubHandle</c>.</summary>
    Publishing,
}

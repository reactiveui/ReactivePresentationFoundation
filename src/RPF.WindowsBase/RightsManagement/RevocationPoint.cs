// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/Security/RightsManagement/RevocationPoint.cs.

namespace MS.Internal.Security.RightsManagement;

/// <summary>The revocation point of a publish license.</summary>
internal sealed class RevocationPoint
{
    /// <summary>Gets or sets the identifier of the revocation list.</summary>
    internal string? Id { get; set; }

    /// <summary>Gets or sets the identifier type of the revocation list.</summary>
    internal string? IdType { get; set; }

    /// <summary>Gets or sets the URL of the revocation list.</summary>
    internal Uri? Url { get; set; }

    /// <summary>Gets or sets how often the list is refreshed.</summary>
    internal DrmSystemTime Frequency { get; set; }

    /// <summary>Gets or sets the name of the revocation list issuer.</summary>
    internal string? Name { get; set; }

    /// <summary>Gets or sets the public key of the revocation list issuer.</summary>
    internal string? PublicKey { get; set; }
}

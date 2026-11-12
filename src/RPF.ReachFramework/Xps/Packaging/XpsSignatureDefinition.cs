// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System.Windows.Xps.Packaging;

#nullable disable annotations

/// <summary>Represents the xps signature definition.</summary>
[SuppressMessage("Design", "SST2016", Justification = "WPF declares these members as DateTime.")]
public class XpsSignatureDefinition
{
    /// <summary>Gets or sets the culture.</summary>
    public CultureInfo Culture { get; set; }

    /// <summary>Gets or sets a value indicating whether has been modified applies.</summary>
    public bool HasBeenModified { get; set; }

    /// <summary>Gets or sets the intent.</summary>
    public string Intent { get; set; }

    /// <summary>Gets or sets the requested signer.</summary>
    public string RequestedSigner { get; set; }

    /// <summary>Gets or sets the sign by.</summary>
    public DateTime? SignBy { get; set; }

    /// <summary>Gets or sets the signing locale.</summary>
    public string SigningLocale { get; set; }

    /// <summary>Gets or sets the spot id.</summary>
    public Guid? SpotId { get; set; }

    /// <summary>Gets or sets the spot location.</summary>
    public SpotLocation SpotLocation { get; set; }
}

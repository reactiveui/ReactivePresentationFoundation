// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Xps.Packaging;

#nullable disable annotations

/// <summary>Represents the xps part base.</summary>
[SuppressMessage("Style", "SST1496", Justification = "WPF declares this class abstract without abstract members.")]
public abstract class XpsPartBase
{
    /// <summary>Initializes a new instance of the <see cref="XpsPartBase"/> class.</summary>
    internal XpsPartBase()
    {
    }

    /// <summary>Gets or sets the uri.</summary>
    public Uri Uri { get; set; }
}

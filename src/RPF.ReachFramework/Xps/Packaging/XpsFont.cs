// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Xps.Packaging;

#nullable disable annotations

/// <summary>Represents the xps font.</summary>
[SuppressMessage("Naming", "CA1720", Justification = "WPF declares these parameter names.")]
public class XpsFont : XpsResource
{
    /// <summary>Initializes a new instance of the <see cref="XpsFont"/> class.</summary>
    internal XpsFont()
    {
    }

    /// <summary>Gets a value indicating whether is obfuscated applies.</summary>
    public bool IsObfuscated { get; }

    /// <summary>Gets or sets a value indicating whether is restricted applies.</summary>
    public bool IsRestricted { get; set; }

    /// <summary>Performs the obfuscate font data operation.</summary>
    /// <param name="fontData">The font data.</param>
    /// <param name="guid">The guid.</param>
    public static void ObfuscateFontData(byte[] fontData, Guid guid) => throw new NotSupportedException("XpsFont.ObfuscateFontData is not implemented by RPF yet.");
}

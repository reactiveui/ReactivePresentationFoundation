// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/Packaging/XpsFont.cs.
using System.Diagnostics.CodeAnalysis;
using System.IO.Packaging;

namespace System.Windows.Xps.Packaging;

#nullable disable annotations

/// <summary>Represents a font part of an XPS package.</summary>
[SuppressMessage("Naming", "CA1720", Justification = "WPF declares these parameter names.")]
public class XpsFont : XpsResource
{
    /// <summary>The number of bytes in a GUID, which is the length of the obfuscation key.</summary>
    private const int KeyLength = 16;

    /// <summary>The number of times the key is applied to the start of the font data.</summary>
    private const int KeyRepeats = 2;

    /// <summary>Initializes a new instance of the <see cref="XpsFont"/> class.</summary>
    /// <param name="xpsManager">The manager of the package the font belongs to.</param>
    /// <param name="parent">The page that uses the font.</param>
    /// <param name="part">The package part of the font.</param>
    internal XpsFont(XpsManager xpsManager, INode parent, PackagePart part)
        : base(xpsManager, parent, part) =>
        IsObfuscated = XpsNames.SameContentType(part.ContentType, XpsNames.ObfuscatedFontContentType);

    /// <summary>Gets a value indicating whether the font data is obfuscated with the GUID in the part name.</summary>
    public bool IsObfuscated { get; }

    /// <summary>Gets or sets a value indicating whether the font has restricted embedding rights.</summary>
    public bool IsRestricted { get; set; }

    /// <summary>Obfuscates or restores font data in place, as the XPS specification describes.</summary>
    /// <param name="fontData">The font data, of which the first 32 bytes are changed.</param>
    /// <param name="guid">The GUID that names the font part.</param>
    /// <remarks>The operation is its own inverse: applying it twice with the same GUID restores the data.</remarks>
    public static void ObfuscateFontData(byte[] fontData, Guid guid)
    {
        ArgumentNullException.ThrowIfNull(fontData);
        Span<char> text = stackalloc char[KeyLength + KeyLength];
        _ = guid.TryFormat(text, out _, "N");
        Span<byte> key = stackalloc byte[KeyLength];
        _ = Convert.FromHexString(text, key, out _, out _);
        for (var repeat = 0; repeat < KeyRepeats; repeat++)
        {
            for (var i = 0; i < KeyLength; i++)
            {
                fontData[i + (repeat * KeyLength)] ^= key[KeyLength - 1 - i];
            }
        }
    }
}

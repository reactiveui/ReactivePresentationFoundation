// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.13, commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
namespace System.Windows.Media.Imaging;

#nullable disable annotations

/// <summary>Preserves an imaging metadata value as an opaque byte array.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1225", Justification = "The canonical WPF type is intentionally inheritable.")]
public class BitmapMetadataBlob
{
    /// <summary>Stores the exact array reference supplied to the constructor.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1169", Justification = "The canonical runtime field is mutable metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1424", Justification = "The canonical runtime field is mutable metadata.")]
    private byte[] _blob;

    /// <summary>Initializes a new instance of the <see cref="BitmapMetadataBlob"/> class.</summary>
    /// <param name="blob">The opaque metadata bytes to retain by reference.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "The explicit public constructor preserves canonical metadata and assignment order.")]
    public BitmapMetadataBlob(byte[] blob)
    {
        _blob = blob;
    }

    /// <summary>Returns a new array containing the stored metadata bytes.</summary>
    /// <returns>A shallow clone of the stored byte array.</returns>
    public byte[] GetBlobValue() => (byte[])_blob.Clone();

    /// <summary>Returns the exact stored array reference for trusted imaging internals.</summary>
    /// <returns>The stored byte array reference.</returns>
    internal byte[] InternalGetBlobValue() => _blob;
}

#nullable restore annotations

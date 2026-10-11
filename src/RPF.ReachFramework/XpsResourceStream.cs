// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from pinned dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
using System.IO;

namespace System.Windows.Xps.Serialization;

#nullable disable annotations

/// <summary>Contains the stream and URI associated with an XPS resource.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "The canonical WPF carrier does not own or dispose the caller-supplied stream.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "The public WPF type name is canonical.")]
public class XpsResourceStream
{
    /// <summary>The resource stream, cleared by <see cref="Initialize"/>.</summary>
    private Stream _stream;

    /// <summary>The resource URI, cleared by <see cref="Initialize"/>.</summary>
    private Uri _uri;

    /// <summary>Initializes a new instance of the <see cref="XpsResourceStream"/> class.</summary>
    /// <param name="stream">The resource stream.</param>
    /// <param name="uri">The resource URI.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Preserve the explicit WPF constructor and canonical parameter names.")]
    public XpsResourceStream(Stream stream, Uri uri)
    {
        _stream = stream;
        _uri = uri;
    }

    /// <summary>Gets the resource stream.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessor preserves canonical metadata without CompilerGeneratedAttribute.")]
    public Stream Stream => _stream;

    /// <summary>Gets the resource URI.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessor preserves canonical metadata without CompilerGeneratedAttribute.")]
    public Uri Uri => _uri;

    /// <summary>Clears the stream and URI references without disposing the stream.</summary>
    public void Initialize()
    {
        _uri = null;
        _stream = null;
    }
}

#nullable restore annotations

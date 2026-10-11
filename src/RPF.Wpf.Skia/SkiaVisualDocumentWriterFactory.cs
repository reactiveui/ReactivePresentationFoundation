// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Media;
using SkiaSharp;

namespace RPF.Wpf.Skia;

/// <summary>Creates writers that turn visual trees into documents with the Skia renderer.</summary>
public sealed class SkiaVisualDocumentWriterFactory : IVisualDocumentWriterFactory
{
    /// <summary>The resolution at which an XPS document holds what it cannot describe as shapes, in dots per inch.</summary>
    private const float XpsRasterDpi = 300;

    /// <inheritdoc/>
    public IVisualDocumentWriter CreatePdf(Stream output)
    {
        ArgumentNullException.ThrowIfNull(output);
        return new SkiaDocumentWriter(SKDocument.CreatePdf(output));
    }

    /// <inheritdoc/>
    public IVisualDocumentWriter? CreateXps(Stream output)
    {
        ArgumentNullException.ThrowIfNull(output);
        return SKDocument.CreateXps(output, XpsRasterDpi) is { } document ? new SkiaDocumentWriter(document) : null;
    }
}

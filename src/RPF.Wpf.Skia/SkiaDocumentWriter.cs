// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;
using SkiaSharp;

namespace RPF.Wpf.Skia;

/// <summary>Writes visual trees as the pages of a PDF or an XPS document with the Skia renderer. Shapes and text stay vectors, and the fonts are embedded.</summary>
internal sealed class SkiaDocumentWriter : IVisualDocumentWriter
{
    /// <summary>The number of document units in a device-independent unit: 72 to the inch against 96.</summary>
    private const float PointsPerUnit = 72F / 96F;

    /// <summary>The document.</summary>
    private readonly SKDocument _document;

    /// <summary>Stores whether the document was completed or given up.</summary>
    private bool _isEnded;

    /// <summary>Initializes a new instance of the <see cref="SkiaDocumentWriter"/> class.</summary>
    /// <param name="document">The document, which the writer completes or gives up, and disposes.</param>
    internal SkiaDocumentWriter(SKDocument document) => _document = document;

    /// <inheritdoc/>
    public void AddPage(Visual? visual, Size pageSize)
    {
        ObjectDisposedException.ThrowIf(_isEnded, this);
        var canvas = _document.BeginPage((float)pageSize.Width * PointsPerUnit, (float)pageSize.Height * PointsPerUnit);
        try
        {
            if (visual is null)
            {
                return;
            }

            canvas.Scale(PointsPerUnit);
            new SkiaVisualRenderer().Render(visual, canvas);
        }
        finally
        {
            _document.EndPage();
        }
    }

    /// <inheritdoc/>
    public void Close()
    {
        if (_isEnded)
        {
            return;
        }

        _isEnded = true;
        _document.Close();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (!_isEnded)
        {
            _isEnded = true;
            _document.Abort();
        }

        _document.Dispose();
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks document-control dependency-property registration metadata.</summary>
public sealed class DocumentPropertyRegistrationTests
{
    /// <summary>Read-only viewer properties retain their types, owners and defaults.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ViewerReadOnlyPropertyMetadataIsPreserved()
    {
        (DependencyProperty Property, Type Owner, object Default)[] cases =
        [
            (DocumentViewerBase.PageCountProperty, typeof(DocumentViewerBase), 0),
            (DocumentViewerBase.MasterPageNumberProperty, typeof(DocumentViewerBase), 0),
            (DocumentViewerBase.CanGoToPreviousPageProperty, typeof(DocumentViewerBase), false),
            (DocumentViewerBase.CanGoToNextPageProperty, typeof(DocumentViewerBase), false),
            (DocumentViewer.ExtentWidthProperty, typeof(DocumentViewer), 0.0),
            (DocumentViewer.ExtentHeightProperty, typeof(DocumentViewer), 0.0),
            (DocumentViewer.ViewportWidthProperty, typeof(DocumentViewer), 0.0),
            (DocumentViewer.ViewportHeightProperty, typeof(DocumentViewer), 0.0),
            (DocumentViewer.CanMoveUpProperty, typeof(DocumentViewer), false),
            (DocumentViewer.CanMoveDownProperty, typeof(DocumentViewer), false),
            (DocumentViewer.CanMoveLeftProperty, typeof(DocumentViewer), false),
            (DocumentViewer.CanMoveRightProperty, typeof(DocumentViewer), false),
            (DocumentViewer.CanIncreaseZoomProperty, typeof(DocumentViewer), true),
            (DocumentViewer.CanDecreaseZoomProperty, typeof(DocumentViewer), true),
            (FlowDocumentReader.PageNumberProperty, typeof(FlowDocumentReader), 0),
            (FlowDocumentReader.PageCountProperty, typeof(FlowDocumentReader), 0),
            (FlowDocumentReader.CanGoToPreviousPageProperty, typeof(FlowDocumentReader), false),
            (FlowDocumentReader.CanGoToNextPageProperty, typeof(FlowDocumentReader), false),
            (FlowDocumentReader.CanIncreaseZoomProperty, typeof(FlowDocumentReader), true),
            (FlowDocumentReader.CanDecreaseZoomProperty, typeof(FlowDocumentReader), true),
        ];

        foreach (var (property, owner, expected) in cases)
        {
            await Assert.That(property.ReadOnly).IsTrue();
            await Assert.That(property.OwnerType).IsEqualTo(owner);
            await Assert.That(property.PropertyType).IsEqualTo(expected.GetType());
            await Assert.That(property.GetMetadata(owner).DefaultValue).IsEqualTo(expected);
        }
    }

    /// <summary>Glyph properties retain their types, defaults and invalidation flags.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GlyphPropertyMetadataIsPreserved()
    {
        (DependencyProperty Property, Type Type, object? Default, bool Measure, bool Render)[] cases =
        [
            (Glyphs.FillProperty, typeof(Brush), null, false, false),
            (Glyphs.IndicesProperty, typeof(string), string.Empty, true, true),
            (Glyphs.UnicodeStringProperty, typeof(string), string.Empty, true, true),
            (Glyphs.CaretStopsProperty, typeof(string), string.Empty, false, true),
            (Glyphs.FontRenderingEmSizeProperty, typeof(double), 0.0, true, true),
            (Glyphs.OriginXProperty, typeof(double), double.NaN, true, true),
            (Glyphs.OriginYProperty, typeof(double), double.NaN, true, true),
            (Glyphs.FontUriProperty, typeof(Uri), null, true, true),
            (Glyphs.StyleSimulationsProperty, typeof(StyleSimulations), StyleSimulations.None, true, true),
            (Glyphs.IsSidewaysProperty, typeof(bool), false, true, true),
            (Glyphs.BidiLevelProperty, typeof(int), 0, true, true),
            (Glyphs.DeviceFontNameProperty, typeof(string), null, false, true),
        ];

        foreach (var (property, type, expected, measure, render) in cases)
        {
            var metadata = (FrameworkPropertyMetadata)property.GetMetadata(typeof(Glyphs));
            await Assert.That(property.ReadOnly).IsFalse();
            await Assert.That(property.OwnerType).IsEqualTo(typeof(Glyphs));
            await Assert.That(property.PropertyType).IsEqualTo(type);
            await Assert.That(metadata.DefaultValue).IsEqualTo(expected);
            await Assert.That(metadata.AffectsMeasure).IsEqualTo(measure);
            await Assert.That(metadata.AffectsRender).IsEqualTo(render);
        }
    }
}

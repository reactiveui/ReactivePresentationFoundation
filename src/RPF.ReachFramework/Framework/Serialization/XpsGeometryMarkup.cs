// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Media;
using System.Xml;

namespace System.Windows.Xps.Serialization;

/// <summary>Holds a geometry as XPS markup: the figures in the abbreviated syntax, the fill rule and the transform of the geometry.</summary>
/// <param name="Figures">The figures in the abbreviated syntax, without a fill rule; empty for a geometry that draws nothing.</param>
/// <param name="FillRule">The fill rule.</param>
/// <param name="Transform">The transform of the geometry, or null when it has none.</param>
internal readonly record struct XpsGeometryMarkup(string Figures, FillRule FillRule, Matrix? Transform)
{
    /// <summary>The prefix that selects the nonzero fill rule in the abbreviated syntax.</summary>
    private const string NonzeroPrefix = "F1 ";

    /// <summary>Gets a value indicating whether the geometry draws nothing.</summary>
    internal bool IsEmpty => string.IsNullOrEmpty(Figures);

    /// <summary>Gets the geometry in the abbreviated syntax, or null for a geometry with a transform, which needs an element.</summary>
    internal string? Abbreviated
    {
        get
        {
            if (Transform is not null)
            {
                return null;
            }

            return FillRule == FillRule.Nonzero ? NonzeroPrefix + Figures : Figures;
        }
    }

    /// <summary>Converts a geometry. Curves and arcs are kept.</summary>
    /// <param name="geometry">The geometry, or null.</param>
    /// <returns>The markup; empty for no geometry and for a geometry that draws nothing.</returns>
    internal static XpsGeometryMarkup Create(Geometry? geometry)
    {
        if (geometry?.IsEmpty() != false)
        {
            return default;
        }

        var path = geometry as PathGeometry ?? PathGeometry.CreateFromGeometry(geometry);
        var transform = path.Transform is { Value: { IsIdentity: false } matrix } ? matrix : (Matrix?)null;
        return new(path.Figures.ToString(CultureInfo.InvariantCulture), path.FillRule, transform);
    }

    /// <summary>Writes the geometry as a property element that holds a path geometry.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="propertyElement">The name of the property element, such as <c>Path.Data</c>.</param>
    internal void WriteElement(XmlWriter writer, string propertyElement)
    {
        writer.WriteStartElement(propertyElement);
        writer.WriteStartElement(nameof(PathGeometry));
        if (FillRule == FillRule.Nonzero)
        {
            writer.WriteAttributeString(nameof(PathGeometry.FillRule), "NonZero");
        }

        if (Transform is { } transform)
        {
            writer.WriteAttributeString(nameof(PathGeometry.Transform), XpsMarkupText.Matrix(transform));
        }

        writer.WriteAttributeString(nameof(PathGeometry.Figures), Figures);
        writer.WriteEndElement();
        writer.WriteEndElement();
    }
}

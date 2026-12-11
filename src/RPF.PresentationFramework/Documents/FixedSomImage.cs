// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedSOMImage.cs.
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Path = System.Windows.Shapes.Path;

namespace System.Windows.Documents;

/// <summary>An image of a fixed page: an <see cref="Image"/> element or a path that an image brush fills, with its place on the page.</summary>
internal sealed class FixedSomImage
{
    /// <summary>Initializes a new instance of the <see cref="FixedSomImage"/> class.</summary>
    /// <param name="source">The text run that stands for the image in the flow text.</param>
    /// <param name="markupIndex">The index of the element in markup order.</param>
    /// <param name="boundingRect">The bounds of the image in the coordinates of the page.</param>
    /// <param name="matrix">The transform from the element to the page.</param>
    private FixedSomImage(FixedTextRun source, int markupIndex, Rect boundingRect, Matrix matrix)
    {
        Source = source;
        MarkupIndex = markupIndex;
        BoundingRect = boundingRect;
        Matrix = matrix;
        Name = AutomationProperties.GetName(source.Element);
        HelpText = AutomationProperties.GetHelpText(source.Element);
        Uri = GetUri(source.Element);
    }

    /// <summary>Gets the text run that stands for the image in the flow text.</summary>
    internal FixedTextRun Source { get; }

    /// <summary>Gets the index of the element in markup order.</summary>
    internal int MarkupIndex { get; }

    /// <summary>Gets the bounds of the image in the coordinates of the page.</summary>
    internal Rect BoundingRect { get; }

    /// <summary>Gets the transform from the element to the page, with its offsets.</summary>
    internal Matrix Matrix { get; }

    /// <summary>Gets the address of the image, or null when it is not known.</summary>
    internal Uri? Uri { get; }

    /// <summary>Gets the automation name of the element.</summary>
    internal string Name { get; }

    /// <summary>Gets the automation help text of the element.</summary>
    internal string HelpText { get; }

    /// <summary>Gets the area that an image element draws in, in the coordinates of the element.</summary>
    /// <param name="element">An image element or a path with an image brush.</param>
    /// <returns>The area, or an empty rectangle for any other element.</returns>
    internal static Rect GetArea(UIElement element) => element switch
    {
        Image image => new(image.RenderSize),
        Path { Data: { } data } => data.Bounds,
        _ => Rect.Empty,
    };

    /// <summary>Gets the bounds of an image element on its page.</summary>
    /// <param name="element">An image element or a path with an image brush.</param>
    /// <param name="page">The page.</param>
    /// <returns>The bounds in the coordinates of the page, or an empty rectangle when the element has no area.</returns>
    internal static Rect GetBounds(UIElement element, FixedPage page) =>
        GetArea(element) is { IsEmpty: false } area ? element.TransformToAncestor(page).TransformBounds(area) : Rect.Empty;

    /// <summary>Creates the image of an element of a page.</summary>
    /// <param name="source">The text run of an image element or of a path with an image brush.</param>
    /// <param name="markupIndex">The index of the element in markup order.</param>
    /// <param name="page">The page.</param>
    /// <returns>The image, or null when the element has no area on the page.</returns>
    internal static FixedSomImage? Create(FixedTextRun source, int markupIndex, FixedPage page)
    {
        var bounds = GetBounds(source.Element, page);
        return bounds.IsEmpty ? null : new(source, markupIndex, bounds, FixedSomTextRun.GetMatrix(source.Element, page));
    }

    /// <summary>Gets the address of the image of an element.</summary>
    /// <param name="element">An image element or a path with an image brush.</param>
    /// <returns>The address of a bitmap image or a bitmap frame; null for another source.</returns>
    internal static Uri? GetUri(UIElement element)
    {
        var source = element switch
        {
            Image image => image.Source,
            Path { Fill: ImageBrush brush } => brush.ImageSource,
            _ => null,
        };
        return source switch
        {
            BitmapImage bitmap => bitmap.UriSource,
            BitmapFrame frame => new(frame.ToString(Globalization.CultureInfo.InvariantCulture) ?? string.Empty, UriKind.RelativeOrAbsolute),
            _ => null,
        };
    }
}

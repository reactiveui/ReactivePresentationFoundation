// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedTextBuilder.cs.
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;

namespace System.Windows.Documents;

/// <summary>
/// Finds the hyperlinks of a fixed page and gives them to its text runs, as <c>FixedTextBuilder.FlowModelBuilder</c> does: a text run or image is a link when
/// its element has a <see cref="FixedPage.NavigateUriProperty"/> or when a path that has one covers it, and the paths that no run or image matches are
/// added at the end of the page as paragraphs that hold an empty hyperlink.
/// </summary>
internal sealed class FixedLogicalLinks
{
    /// <summary>The share of the area of an element that a path must cover for the path to be the link of the element.</summary>
    private const double CoveredShare = 0.99;

    /// <summary>The links that paths of the page make.</summary>
    private readonly List<Link> _links = [];

    /// <summary>The page.</summary>
    private readonly FixedPage _page;

    /// <summary>Initializes a new instance of the <see cref="FixedLogicalLinks"/> class.</summary>
    /// <param name="page">The page.</param>
    private FixedLogicalLinks(FixedPage page) => _page = page;

    /// <summary>Gives the hyperlinks of a page to the runs of its flow view and adds the hyperlinks that no run matched to the end of the flow view.</summary>
    /// <param name="flow">The flow view of the page; its runs are replaced by runs with their destination.</param>
    /// <param name="page">The page.</param>
    internal static void Apply(FixedFlowPage flow, FixedPage page)
    {
        var links = new FixedLogicalLinks(page);
        links.Find(page);
        links.Assign(flow, flow.Root);
        links.AddLeftovers(flow);
    }

    /// <summary>Gets whether two destinations are the same hyperlink; the string forms are compared too, as WPF compares them.</summary>
    /// <param name="first">The first destination, or null.</param>
    /// <param name="second">The second destination, or null.</param>
    /// <returns>True when both are null or both name the same destination.</returns>
    internal static bool IsSame(Uri? first, Uri? second)
    {
        return first is null || second is null
            ? first is null && second is null
            : first == second && string.Equals(first.ToString(), second.ToString(), StringComparison.Ordinal);
    }

    /// <summary>Gets a geometry in the coordinates of the page.</summary>
    /// <param name="geometry">The geometry in the coordinates of its element.</param>
    /// <param name="element">The element.</param>
    /// <param name="page">The page.</param>
    /// <returns>The geometry; the same one when the element has no transform to the page.</returns>
    private static Geometry GetPageGeometry(Geometry geometry, UIElement element, FixedPage page)
    {
        if (element.TransformToAncestor(page) is not Transform { Value.IsIdentity: false } transform)
        {
            return geometry;
        }

        var result = PathGeometry.CreateFromGeometry(geometry);
        result.Transform = transform;
        return result;
    }

    /// <summary>Gets the box of the glyph run of an element in the coordinates of the element.</summary>
    /// <param name="glyphs">The element.</param>
    /// <returns>The box; null when the element has no glyph run.</returns>
    private static RectangleGeometry? GetGlyphsBox(Glyphs glyphs)
    {
        if (glyphs.ToGlyphRun() is not { } run)
        {
            return null;
        }

        var box = run.ComputeAlignmentBox();
        box.Offset(run.BaselineOrigin.X, run.BaselineOrigin.Y);
        return new(box);
    }

    /// <summary>Collects the paths of a page or canvas that have a destination, and those of its canvases; a path that an image brush fills is content.</summary>
    /// <param name="parent">The page or canvas.</param>
    private void Find(FrameworkElement parent)
    {
        foreach (var item in LogicalTreeHelper.GetChildren(parent))
        {
            if (item is Canvas canvas)
            {
                Find(canvas);
            }

            if (item is Path { Fill: not ImageBrush, Data: { } data } path && FixedPage.GetNavigateUri(path) is { } uri)
            {
                _links.Add(new(uri, GetPageGeometry(data, path, _page), path));
            }
        }
    }

    /// <summary>Gives each run below a flow element its destination.</summary>
    /// <param name="flow">The flow view.</param>
    /// <param name="node">The flow element.</param>
    private void Assign(FixedFlowPage flow, FixedFlowNode node)
    {
        if (node.RunCount > 0)
        {
            AssignRuns(flow.Runs, node);
        }

        for (var index = 0; index < node.Children.Count; index++)
        {
            Assign(flow, node.Children[index]);
        }
    }

    /// <summary>Gives the runs of a paragraph or an image their destination; a destination ends at the end of the paragraph.</summary>
    /// <param name="runs">The runs of the page.</param>
    /// <param name="node">The paragraph or image.</param>
    private void AssignRuns(List<FixedTextRun> runs, FixedFlowNode node)
    {
        Uri? current = null;
        for (var index = node.FirstRun; index < node.FirstRun + node.RunCount; index++)
        {
            var uri = GetUri(runs[index].Element, out var shadow);
            if (!IsSame(uri, current) && uri is not null && shadow is not null)
            {
                shadow.MarkUsed();
            }

            current = uri;
            if (uri is not null)
            {
                runs[index] = runs[index] with { NavigateUri = uri };
            }
        }
    }

    /// <summary>Gets the destination that is associated with an element: its own, or that of a path that covers it.</summary>
    /// <param name="element">The element of a run: glyphs, an image, or a path.</param>
    /// <param name="shadow">Receives the link of the path that covers the element; null when the element has its own destination or none.</param>
    /// <returns>The destination as a link target; null when the element is not a link.</returns>
    private Uri? GetUri(UIElement element, out Link? shadow)
    {
        shadow = null;
        var uri = FixedPage.GetNavigateUri(element);
        if (uri is null && _links.Count > 0 && GetPageArea(element) is { } area && FindCovering(area) is { } link)
        {
            uri = link.Uri;
            shadow = link;
        }

        return uri is null ? null : FixedPage.GetLinkUri(_page, uri);
    }

    /// <summary>Gets the area that an element covers, in the coordinates of the page.</summary>
    /// <param name="element">The element: glyphs, an image, or a path.</param>
    /// <returns>The area; null for an element without one.</returns>
    private Geometry? GetPageArea(UIElement element)
    {
        Geometry? area = element switch
        {
            Glyphs glyphs => GetGlyphsBox(glyphs),
            Path path => path.Data,
            Image { Width: >= 0, Height: >= 0 } image => new RectangleGeometry(new(0, 0, image.Width, image.Height)),
            _ => null,
        };
        return area is null ? null : GetPageGeometry(area, element, _page);
    }

    /// <summary>Finds the first link whose path covers an area, to all but a hundredth.</summary>
    /// <param name="area">The area in the coordinates of the page.</param>
    /// <returns>The link; null when no path covers the area.</returns>
    private Link? FindCovering(Geometry area)
    {
        var minimum = area.GetArea() * CoveredShare;
        var bounds = area.Bounds;
        for (var index = 0; index < _links.Count; index++)
        {
            var link = _links[index];

            // A rectangle test comes first because the intersection of two geometries costs more.
            if (bounds.IntersectsWith(link.Bounds) && Geometry.Combine(area, link.Geometry, GeometryCombineMode.Intersect, Transform.Identity).GetArea() > minimum)
            {
                return link;
            }
        }

        return null;
    }

    /// <summary>Adds a paragraph with an empty hyperlink for each link that no run matched, at the end of the page.</summary>
    /// <param name="flow">The flow view.</param>
    private void AddLeftovers(FixedFlowPage flow)
    {
        for (var index = 0; index < _links.Count; index++)
        {
            var link = _links[index];
            if (link.IsUsed)
            {
                continue;
            }

            _ = flow.Root.Add(new(FixedFlowKind.Link)
            {
                NavigateUri = link.Uri,
                HelpText = (string?)link.Element.GetValue(AutomationProperties.HelpTextProperty),
                Name = (string?)link.Element.GetValue(AutomationProperties.NameProperty),
            });
        }
    }

    /// <summary>A path of the page that has a destination.</summary>
    /// <param name="Uri">The destination as the page sets it.</param>
    /// <param name="Geometry">The outline of the path in the coordinates of the page.</param>
    /// <param name="Element">The path.</param>
    private sealed record Link(Uri Uri, Geometry Geometry, Path Element)
    {
        /// <summary>Whether a run or image was given this link.</summary>
        private bool _used;

        /// <summary>Gets the bounds of the outline.</summary>
        internal Rect Bounds { get; } = Geometry.Bounds;

        /// <summary>Gets a value indicating whether a run or image was given this link.</summary>
        internal bool IsUsed => _used;

        /// <summary>Records that a run or image was given this link.</summary>
        internal void MarkUsed() => _used = true;
    }
}

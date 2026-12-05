// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Media;
using System.Xml;
using RPF.Presentation;

namespace System.Windows.Xps.Serialization;

/// <summary>
/// Writes a visual tree as fixed page markup. Every visual is replayed into a recorder and its drawing commands become paths, glyphs
/// and canvases; an offset, a transform, a clip, an opacity or an opacity mask of a visual becomes a canvas around its content.
/// </summary>
/// <param name="writer">The writer of the page content.</param>
/// <param name="images">The writer of the image parts.</param>
/// <param name="fonts">The writer of the font parts.</param>
/// <param name="colorContexts">The writer of the color profile parts.</param>
internal sealed partial class XpsVisualWriter(XmlWriter writer, XpsImageWriter images, XpsFontSubsetter fonts, XpsColorContextWriter colorContexts)
{
    /// <summary>The visuals that are being written, which a brush or an embedded visual must not enter again.</summary>
    private readonly HashSet<Visual> _active = [with(ReferenceEqualityComparer.Instance)];

    /// <summary>The names already written on the page, each of which may be used once.</summary>
    private readonly HashSet<string> _names = [with(StringComparer.Ordinal)];

    /// <summary>The transforms to the page that were valid outside the canvases that are open, outermost first.</summary>
    private readonly Stack<Matrix> _canvasTransforms = [];

    /// <summary>The provider of the link targets of the visual whose own drawing is written, or null.</summary>
    private IVisualNavigateUriProvider? _links;

    /// <summary>The transform from the space of the content that is written to the page.</summary>
    private Matrix _toPage = Matrix.Identity;

    /// <summary>The number of brushes whose content is being written and repeats as a tile, so that the part of it on the page is not the part that is shown.</summary>
    private int _repeatingBrushes;

    /// <summary>Gets or sets the size of the page the content is written to; content that is rasterized is cut to it. An empty size cuts nothing.</summary>
    internal Size PageSize { get; set; } = Size.Empty;

    /// <summary>Writes a visual with its descendants.</summary>
    /// <param name="visual">The visual.</param>
    internal void WriteVisual(Visual visual) => Drain(WriteVisualSteps(visual));

    /// <summary>Writes the content of a page root without a canvas of its own: the page element already carries its size and position.</summary>
    /// <param name="page">The page root.</param>
    /// <param name="writeOwnDrawing">Whether the drawing of the root itself is written, which is left out for a plain white or transparent page.</param>
    internal void WritePageContent(Visual page, bool writeOwnDrawing) => Drain(WritePageContentSteps(page, writeOwnDrawing));

    /// <summary>Writes a visual with its descendants in steps: its own drawing is one step and each child visual is another.</summary>
    /// <param name="visual">The visual.</param>
    /// <returns>The steps.</returns>
    internal IEnumerator<bool> WriteVisualSteps(Visual visual)
    {
        ArgumentNullException.ThrowIfNull(visual);
        return VisualSteps(visual);
    }

    /// <summary>Writes the content of a page root in steps, without a canvas of its own: the page element already carries its size and position.</summary>
    /// <param name="page">The page root.</param>
    /// <param name="writeOwnDrawing">Whether the drawing of the root itself is written, which is left out for a plain white or transparent page.</param>
    /// <returns>The steps: the drawing of the root, then each child visual.</returns>
    internal IEnumerator<bool> WritePageContentSteps(Visual page, bool writeOwnDrawing)
    {
        ArgumentNullException.ThrowIfNull(page);
        return PageContentSteps(page, writeOwnDrawing);
    }

    /// <summary>Runs steps to their end.</summary>
    /// <param name="steps">The steps, which are disposed.</param>
    private static void Drain(IEnumerator<bool> steps)
    {
        using (steps)
        {
            while (steps.MoveNext())
            {
                // Each step writes one piece of the content.
            }
        }
    }

    /// <summary>Determines whether a visual draws anything.</summary>
    /// <param name="visual">The visual.</param>
    /// <returns>False for a hidden or collapsed element and for a fully transparent visual.</returns>
    private static bool IsPainted(Visual visual) =>
        visual is not UIElement { Visibility: not Visibility.Visible } && OpacityOf(visual) > 0;

    /// <summary>Gets the opacity of a visual, which an element and a container visual each keep in a property of their own.</summary>
    /// <param name="visual">The visual.</param>
    /// <returns>The opacity; one for a visual that has none.</returns>
    private static double OpacityOf(Visual visual) => visual switch
    {
        UIElement element => element.Opacity,
        ContainerVisual container => container.Opacity,
        _ => 1,
    };

    /// <summary>Gets the name to write for a visual: the name of an element that is not a page and not part of a template.</summary>
    /// <param name="visual">The visual.</param>
    /// <returns>The name, or null.</returns>
    private static string? NameOf(Visual visual) =>
        visual is FrameworkElement { Name: { Length: > 0 } name, TemplatedParent: null } and not FixedPage ? name : null;

    /// <summary>Determines whether a visual is drawn by one of the commands of its parent, so it is not written again as a child.</summary>
    /// <param name="commands">The commands of the parent.</param>
    /// <param name="visual">The child visual.</param>
    /// <returns>Whether a command embeds the visual.</returns>
    private static bool IsEmbedded(IReadOnlyList<DrawCommand> commands, Visual visual)
    {
        foreach (var command in commands)
        {
            if (command is VisualDrawCommand embedded && ReferenceEquals(embedded.Visual, visual))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Writes a visual with its descendants in steps.</summary>
    /// <param name="visual">The visual.</param>
    /// <returns>The steps.</returns>
    private IEnumerator<bool> VisualSteps(Visual visual)
    {
        if (!IsPainted(visual) || !_active.Add(visual))
        {
            yield break;
        }

        try
        {
            if (TryWriteRasterizedVisual(visual, true))
            {
                yield break;
            }

            var bounds = VisualTreeHelper.GetDescendantBounds(visual);
            var canvases = BeginVisual(visual, bounds);
            using var content = ContentSteps(visual, true, bounds);
            while (content.MoveNext())
            {
                yield return true;
            }

            EndElements(canvases);
        }
        finally
        {
            _ = _active.Remove(visual);
        }
    }

    /// <summary>Writes the content of a page root in steps.</summary>
    /// <param name="page">The page root.</param>
    /// <param name="writeOwnDrawing">Whether the drawing of the root itself is written.</param>
    /// <returns>The steps.</returns>
    private IEnumerator<bool> PageContentSteps(Visual page, bool writeOwnDrawing)
    {
        if (!_active.Add(page))
        {
            yield break;
        }

        try
        {
            if (TryWriteRasterizedVisual(page, false))
            {
                yield break;
            }

            using var content = ContentSteps(page, writeOwnDrawing, VisualTreeHelper.GetDescendantBounds(page));
            while (content.MoveNext())
            {
                yield return true;
            }
        }
        finally
        {
            _ = _active.Remove(page);
        }
    }

    /// <summary>Writes the drawing of a visual and its child visuals in steps.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="writeOwnDrawing">Whether the drawing of the visual itself is written.</param>
    /// <param name="bounds">The bounds of the visual with its descendants, which relative opacity masks are mapped to.</param>
    /// <returns>The steps: the drawing of the visual, then each child visual.</returns>
    private IEnumerator<bool> ContentSteps(Visual visual, bool writeOwnDrawing, Rect bounds)
    {
        using var recorder = new DrawingRecorder();
        visual.RenderDrawing(recorder);
        recorder.Close();
        var commands = recorder.Commands;
        if (writeOwnDrawing)
        {
            var outer = _links;
            _links = visual as IVisualNavigateUriProvider;
            WriteCommands(commands, bounds);
            _links = outer;
        }

        yield return true;
        foreach (var child in visual.DrawingChildren)
        {
            if (IsEmbedded(commands, child))
            {
                continue;
            }

            WriteVisual(child);
            yield return true;
        }
    }

    /// <summary>Starts the canvases that carry the state of a visual.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="bounds">The bounds of the visual with its descendants.</param>
    /// <returns>The number of canvases started.</returns>
    private int BeginVisual(Visual visual, Rect bounds)
    {
        var matrix = VisualTreeHelper.GetTransform(visual)?.Value ?? Matrix.Identity;
        matrix.Translate(visual.Bounds.X, visual.Bounds.Y);
        var state = WithIdentity(
            new(matrix.IsIdentity ? null : matrix, VisualTreeHelper.GetClip(visual), OpacityOf(visual), VisualTreeHelper.GetOpacityMask(visual), bounds),
            visual);
        var layoutClip = IVisualLayoutClipProvider.GetSupplementalLayoutClip(visual);
        var canvases = state.IsDefault ? 0 : BeginCanvas(state);

        // The layout clip is a second clip in the same coordinate space, so it takes a canvas of its own.
        return layoutClip is { } clip ? canvases + BeginCanvas(new(null, new RectangleGeometry(clip), 1, null, bounds)) : canvases;
    }

    /// <summary>Adds the name, the link target and the edge mode of a visual to the state of its canvas.</summary>
    /// <param name="state">The state.</param>
    /// <param name="visual">The visual.</param>
    /// <returns>The state with the identity of the visual.</returns>
    private CanvasState WithIdentity(in CanvasState state, Visual visual) => state with
    {
        Name = UniqueName(NameOf(visual)),
        NavigateUri = visual is UIElement element ? FixedPage.GetNavigateUri(element) : null,
        IsAliased = VisualTreeHelper.GetEdgeMode(visual) == EdgeMode.Aliased,
    };

    /// <summary>Starts a canvas.</summary>
    /// <param name="state">The state the canvas carries.</param>
    /// <returns>One, the number of elements started.</returns>
    private int BeginCanvas(in CanvasState state)
    {
        _canvasTransforms.Push(_toPage);
        _toPage = (state.Transform ?? Matrix.Identity) * _toPage;
        var clip = XpsGeometryMarkup.Create(state.Clip);
        writer.WriteStartElement(XpsMarkup.Canvas);
        if (state.Name is { } name)
        {
            writer.WriteAttributeString(XpsMarkup.Name, name);
        }

        if (state.Transform is { } transform)
        {
            writer.WriteAttributeString(XpsMarkup.RenderTransform, XpsMarkupText.Matrix(transform));
        }

        if (clip.Abbreviated is { Length: > 0 } abbreviated)
        {
            writer.WriteAttributeString(XpsMarkup.Clip, abbreviated);
        }

        WriteCanvasAttributes(state);
        if (!clip.IsEmpty && clip.Abbreviated is null)
        {
            clip.WriteElement(writer, $"{XpsMarkup.Canvas}.{XpsMarkup.Clip}");
        }

        if (state.OpacityMask is { } mask)
        {
            WriteBrushElement($"{XpsMarkup.Canvas}.{XpsMarkup.OpacityMask}", mask, state.Bounds);
        }

        return 1;
    }

    /// <summary>Writes the opacity, edge mode and navigation attributes of a canvas.</summary>
    /// <param name="state">The state the canvas carries.</param>
    private void WriteCanvasAttributes(in CanvasState state)
    {
        if (state.Opacity < 1)
        {
            writer.WriteAttributeString(XpsMarkup.Opacity, XpsMarkupText.Number(Math.Max(state.Opacity, 0)));
        }

        if (state.IsAliased)
        {
            writer.WriteAttributeString(XpsMarkup.EdgeMode, XpsMarkup.Aliased);
        }

        if (state.NavigateUri is not { } uri)
        {
            return;
        }

        writer.WriteAttributeString(XpsMarkup.NavigateUri, uri.OriginalString);
    }

    /// <summary>Ends a number of started elements.</summary>
    /// <param name="count">The number of elements.</param>
    private void EndElements(int count)
    {
        for (var index = 0; index < count; index++)
        {
            writer.WriteEndElement();
            if (_canvasTransforms.TryPop(out var outer))
            {
                _toPage = outer;
            }
        }
    }

    /// <summary>Returns a name the first time it is used on the page.</summary>
    /// <param name="name">The name of an element, or null.</param>
    /// <returns>The name, or null for no name and for a name that was already written.</returns>
    private string? UniqueName(string? name) => !string.IsNullOrEmpty(name) && _names.Add(name) ? name : null;

    /// <summary>The state a canvas carries for the content inside it.</summary>
    /// <param name="Transform">The transform, or null for none.</param>
    /// <param name="Clip">The clip geometry, or null for none.</param>
    /// <param name="Opacity">The opacity.</param>
    /// <param name="OpacityMask">The opacity mask, or null for none.</param>
    /// <param name="Bounds">The bounds of the content, which a relative opacity mask is mapped to.</param>
    private readonly record struct CanvasState(Matrix? Transform, Geometry? Clip, double Opacity, Brush? OpacityMask, Rect Bounds)
    {
        /// <summary>Gets the name of the element, or null.</summary>
        public string? Name { get; init; }

        /// <summary>Gets the URI the element navigates to, or null.</summary>
        public Uri? NavigateUri { get; init; }

        /// <summary>Gets a value indicating whether the content is drawn without anti-aliasing.</summary>
        public bool IsAliased { get; init; }

        /// <summary>Gets a value indicating whether the state changes nothing, so no canvas is needed.</summary>
        public bool IsDefault => Transform is null && Clip is null && Opacity >= 1 && OpacityMask is null && Name is null && NavigateUri is null && !IsAliased;
    }
}

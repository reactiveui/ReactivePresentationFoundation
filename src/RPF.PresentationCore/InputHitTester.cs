// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace System.Windows;

/// <summary>Collects the element that receives input at a point, following hit test results into the visuals that surfaces host.</summary>
internal sealed class InputHitTester
{
    /// <summary>Stores the element whose coordinate space the point is in.</summary>
    private readonly UIElement _owner;

    /// <summary>Stores the point in the coordinate space of the owner.</summary>
    private readonly Point _point;

    /// <summary>Stores the root of the hosted visual tree under the point and the point in its coordinates, or null for the tree of the owner.</summary>
    private (Visual Root, Point Point)? _hosted;

    /// <summary>Initializes a new instance of the <see cref="InputHitTester"/> class.</summary>
    /// <param name="owner">The element whose coordinate space the point is in.</param>
    /// <param name="point">The point in the coordinate space of the owner.</param>
    internal InputHitTester(UIElement owner, Point point)
    {
        _owner = owner;
        _point = point;
    }

    /// <summary>Gets the traversal filter that skips an element that is not hit-test visible, with its children, as WPF's input hit test filter does.</summary>
    internal static HitTestFilterCallback Filter { get; } =
        static node => node is UIElement { IsHitTestVisible: false } ? HitTestFilterBehavior.ContinueSkipSelfAndChildren : HitTestFilterBehavior.Continue;

    /// <summary>Gets the enabled element at the point, otherwise the topmost input element, or null.</summary>
    internal IInputElement? First { get; private set; }

    /// <summary>Gets a value indicating whether a content host under the point has no current layout, so that it could not tell its content.</summary>
    internal bool Stale { get; private set; }

    /// <summary>Handles one hit test result; a ray that hits a surface hosting a visual continues inside that visual at the mapped point.</summary>
    /// <param name="result">The result.</param>
    /// <returns>Whether the traversal continues.</returns>
    internal HitTestResultBehavior Visit(HitTestResult result)
    {
        if (result is RayMeshGeometry3DHitTestResult { VisualHit: Viewport2DVisual3D { Visual: { } root } surface } ray
            && surface.TryMapRayHit(ray, out var local))
        {
            var outer = _hosted;
            _hosted = (root, local);
            var stopped = false;
            VisualTreeHelper.HitTest(
                root,
                Filter,
                inner =>
                {
                    var behavior = Visit(inner);
                    stopped |= behavior == HitTestResultBehavior.Stop;
                    return behavior;
                },
                new PointHitTestParameters(local));
            _hosted = outer;
            if (stopped)
            {
                return HitTestResultBehavior.Stop;
            }
        }

        return VisitChain(result);
    }

    /// <summary>Walks from the hit visual up to the first input element that takes the input.</summary>
    /// <param name="result">The result.</param>
    /// <returns>Whether the traversal continues.</returns>
    private HitTestResultBehavior VisitChain(HitTestResult result)
    {
        for (var visual = result.VisualHit; visual is not null; visual = VisualTreeHelper.GetParent(visual))
        {
            if (visual is not IInputElement input)
            {
                continue;
            }

            if (visual is IContentHost host && input.IsEnabled)
            {
                Stale |= visual is UIElement { IsMeasureValid: false } or UIElement { IsArrangeValid: false };
                if (HitContent(host, visual) is { } content)
                {
                    First = content;
                    return HitTestResultBehavior.Stop;
                }
            }

            First ??= input;
            if (input.IsEnabled)
            {
                First = input;
                return HitTestResultBehavior.Stop;
            }

            break;
        }

        return HitTestResultBehavior.Continue;
    }

    /// <summary>Asks a content host for the content element at the point.</summary>
    /// <param name="host">The content host the point is over.</param>
    /// <param name="visual">The visual of the host.</param>
    /// <returns>The content or embedded element the host reports, or null when the host reports none.</returns>
    private IInputElement? HitContent(IContentHost host, DependencyObject visual)
    {
        if (visual is not UIElement element)
        {
            return host.InputHitTest(_point);
        }

        if (_hosted is { } surface)
        {
            return host.InputHitTest(ReferenceEquals(element, surface.Root) ? surface.Point : surface.Root.TransformToDescendant(element).Transform(surface.Point));
        }

        return host.InputHitTest(ReferenceEquals(element, _owner) ? _point : _owner.TranslatePoint(_point, element));
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Documents;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the adorner layer, the adorner decorator and adorner hit testing.</summary>
[NotInParallel]
public sealed class AdornerTests
{
    /// <summary>The width of the content area that the tests arrange.</summary>
    private const double ContentWidth = 200;

    /// <summary>The height of the content area that the tests arrange.</summary>
    private const double ContentHeight = 100;

    /// <summary>The width of the child that the tests adorn.</summary>
    private const double ChildWidth = 50;

    /// <summary>The height of the child that the tests adorn.</summary>
    private const double ChildHeight = 40;

    /// <summary>The divisor that finds the centre of the content area.</summary>
    private const double Half = 2;

    /// <summary>The number of visual children of a decorator with one child, which is the child and the layer.</summary>
    private const int DecoratedChildCount = 2;

    /// <summary>A decorator exposes its layer and its child.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task DecoratorExposesItsLayerAndChild()
    {
        var decorator = new AdornerDecorator();
        var child = new Border();

        decorator.Child = child;

        await Assert.That(decorator.AdornerLayer).IsNotNull();
        await Assert.That(decorator.Child).IsSameReferenceAs(child);
    }

    /// <summary>The layer of a decorated element is the decorator's layer, from any descendant.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task LayerIsFoundFromADescendant()
    {
        var decorator = new AdornerDecorator();
        var child = new Border();
        decorator.Child = child;

        await Assert.That(AdornerLayer.GetAdornerLayer(child)).IsSameReferenceAs(decorator.AdornerLayer);
        await Assert.That(AdornerLayer.GetAdornerLayer(new Border())).IsNull();
    }

    /// <summary>Adorners are found by the element they decorate, and removal makes them disappear.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AddedAdornersAreFoundByTheirElementUntilRemoved()
    {
        var decorator = new AdornerDecorator();
        var child = new Border();
        decorator.Child = child;
        var adorner = new TestAdorner(child);

        decorator.AdornerLayer.Add(adorner);

        await Assert.That(decorator.AdornerLayer.GetAdorners(child)).IsNotNull();
        await Assert.That(decorator.AdornerLayer.GetAdorners(child)[0]).IsSameReferenceAs(adorner);
        await Assert.That(decorator.AdornerLayer.GetAdorners(new Border())).IsNull();

        decorator.AdornerLayer.Remove(adorner);

        await Assert.That(decorator.AdornerLayer.GetAdorners(child)).IsNull();
    }

    /// <summary>An adorner takes the render size of the element it decorates once the layout is complete.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AdornerTakesTheSizeOfItsElement()
    {
        var decorator = new AdornerDecorator();
        var child = new Border { Width = ChildWidth, Height = ChildHeight };
        decorator.Child = child;
        var adorner = new TestAdorner(child);
        decorator.AdornerLayer.Add(adorner);

        decorator.Measure(new(ContentWidth, ContentHeight));
        decorator.Arrange(new(0, 0, ContentWidth, ContentHeight));

        await Assert.That(child.RenderSize.Width).IsGreaterThan(0);
        await Assert.That(adorner.RenderSize).IsEqualTo(child.RenderSize);
    }

    /// <summary>Hit testing returns the adorner under the point, and nothing outside the adorners.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task HitTestReturnsTheAdornerUnderThePoint()
    {
        var decorator = new AdornerDecorator { Child = new Border { Width = ChildWidth, Height = ChildHeight } };
        var adorner = new TestAdorner(decorator.Child);
        decorator.AdornerLayer.Add(adorner);
        decorator.Measure(new(ContentWidth, ContentHeight));
        decorator.Arrange(new(0, 0, ContentWidth, ContentHeight));

        var hit = decorator.AdornerLayer.AdornerHitTest(new(ContentWidth / Half, ContentHeight / Half));
        var miss = decorator.AdornerLayer.AdornerHitTest(new(ContentWidth - 1, ContentHeight - 1));

        await Assert.That(hit).IsNotNull();
        await Assert.That(hit.Adorner).IsSameReferenceAs(adorner);
        await Assert.That(miss).IsNull();
    }

    /// <summary>Replacing the child keeps the adorner layer as the last visual child.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ReplacingTheChildKeepsTheLayerOnTop()
    {
        var decorator = new AdornerDecorator { Child = new Border() };
        var replacement = new Border();

        decorator.Child = replacement;

        await Assert.That(VisualTreeHelper.GetChildrenCount(decorator)).IsEqualTo(DecoratedChildCount);
        await Assert.That(VisualTreeHelper.GetChild(decorator, 0)).IsSameReferenceAs(replacement);
        await Assert.That(VisualTreeHelper.GetChild(decorator, 1)).IsSameReferenceAs(decorator.AdornerLayer);
    }

    /// <summary>An adorner whose element is clipped reports the clip setting it was given.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ClipSettingIsStored()
    {
        var adorner = new TestAdorner(new Border());

        await Assert.That(adorner.IsClipEnabled).IsFalse();

        adorner.IsClipEnabled = true;

        await Assert.That(adorner.IsClipEnabled).IsTrue();
    }

    /// <summary>Custom adorner size and placement are evaluated after its first arrangement.</summary>
    /// <param name="scale">The rendering scale requested by the adorner.</param>
    /// <param name="margin">The layout offset around the adorner.</param>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    [Arguments(1D, 0D)]
    [Arguments(2D, 0D)]
    [Arguments(1D, 10D)]
    [Arguments(2D, 10D)]
    public async Task LayerUsesDesiredSizeAndPostArrangeTransform(double scale, double margin)
    {
        var child = new Border { Width = ChildWidth, Height = ChildHeight };
        var decorator = new AdornerDecorator { Child = child };
        var adorner = new PlacementAdorner(child, scale) { Margin = new(margin) };
        decorator.AdornerLayer.Add(adorner);

        decorator.Measure(new(ContentWidth, ContentHeight));
        decorator.Arrange(new(0, 0, ContentWidth, ContentHeight));

        await Assert.That(adorner.RenderSize).IsEqualTo(new(ContentWidth, ContentHeight));
        await Assert.That(adorner.WasArrangedWhenTransformRequested).IsTrue();
        var origin = adorner.Placement!.Transform(default);
        await Assert.That(adorner.Bounds.X).IsEqualTo(margin);
        await Assert.That(adorner.Bounds.Y).IsEqualTo(margin);
        await Assert.That(origin.X).IsEqualTo((child.Bounds.X * scale) - ChildWidth);
        await Assert.That(origin.Y).IsEqualTo((child.Bounds.Y * scale) - ChildHeight);
        await Assert.That(decorator.AdornerLayer.DesiredSize).IsEqualTo(default(Size));
        origin = new(origin.X + margin, origin.Y + margin);
        await Assert.That(decorator.AdornerLayer.AdornerHitTest(new(origin.X + 1, origin.Y + 1))?.Adorner).IsSameReferenceAs(adorner);
        await Assert.That(decorator.AdornerLayer.AdornerHitTest(new(origin.X + (ContentWidth * scale) - 1, origin.Y + 1))?.Adorner).IsSameReferenceAs(adorner);
        await Assert.That(decorator.AdornerLayer.AdornerHitTest(new(origin.X + (ContentWidth * scale) + 1, origin.Y + 1))).IsNull();
        await Assert.That(decorator.AdornerLayer.AdornerHitTest(new(origin.X - 1, origin.Y + 1))).IsNull();
    }

    /// <summary>Movement and mutable ancestor transforms refresh placement without explicit layer updates.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task PlacementTracksMovementAndAncestorTransformMutation()
    {
        const double HorizontalScale = 2;
        const double VerticalScale = 3;
        const double DetachedScale = 4;
        var child = new Border { Width = ChildWidth, Height = ChildHeight };
        var scaling = new ScaleTransform(1, 1);
        var host = new TransformHost(child, scaling);
        var decorator = new AdornerDecorator { Child = host };
        var adorner = new PlacementAdorner(child, 1);
        decorator.AdornerLayer.Add(adorner);
        decorator.Measure(new(ContentWidth, ContentHeight));
        decorator.Arrange(new(0, 0, ContentWidth, ContentHeight));

        child.Arrange(new(ChildWidth, ChildHeight, ChildWidth, ChildHeight));

        await Assert.That(adorner.Placement!.Transform(default)).IsEqualTo(default(Point));

        scaling.ScaleX = HorizontalScale;
        scaling.ScaleY = VerticalScale;

        var expected = new Point(ChildWidth * (HorizontalScale - 1), ChildHeight * (VerticalScale - 1));
        await Assert.That(adorner.Placement!.Transform(default)).IsEqualTo(expected);
        await Assert.That(decorator.AdornerLayer.AdornerHitTest(new(expected.X + 1, expected.Y + 1))?.Adorner).IsSameReferenceAs(adorner);
        await Assert.That(decorator.AdornerLayer.AdornerHitTest(new(expected.X - 1, expected.Y + 1))).IsNull();

        decorator.AdornerLayer.Remove(adorner);
        scaling.ScaleX = DetachedScale;

        await Assert.That(decorator.AdornerLayer.AdornerHitTest(expected)).IsNull();
    }

    /// <summary>A size change at a fixed origin invalidates the adorner's cached measurement.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task SameOriginResizeUpdatesAdornerWithoutExplicitLayerUpdate()
    {
        var child = new Border();
        var decorator = new AdornerDecorator { Child = child };
        var adorner = new TestAdorner(child);
        decorator.AdornerLayer.Add(adorner);
        decorator.Measure(new(ContentWidth, ContentHeight));
        decorator.Arrange(new(0, 0, ContentWidth, ContentHeight));
        decorator.UpdateLayout();

        child.Arrange(new(0, 0, ChildWidth, ChildHeight));
        decorator.UpdateLayout();

        await Assert.That(child.Bounds.TopLeft).IsEqualTo(default(Point));
        await Assert.That(adorner.RenderSize).IsEqualTo(new(ChildWidth, ChildHeight));
        await Assert.That(decorator.AdornerLayer.AdornerHitTest(new(ChildWidth + 1, ChildHeight + 1))).IsNull();
    }

    /// <summary>Reentrant removal preserves WPF's live arrangement iteration semantics.</summary>
    /// <param name="duringMeasure">Whether removal occurs during measurement or arrangement.</param>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ReentrantSelfRemovalMatchesNativeSiblingArrangement(bool duringMeasure)
    {
        var child = new Border { Width = ChildWidth, Height = ChildHeight };
        var decorator = new AdornerDecorator { Child = child };
        decorator.Measure(new(ContentWidth, ContentHeight));
        decorator.Arrange(new(0, 0, ContentWidth, ContentHeight));
        var layer = decorator.AdornerLayer;
        var removed = new RemovingAdorner(child, layer, duringMeasure);
        var survivor = new TestAdorner(child);
        layer.Add(removed);
        layer.Add(survivor);

        decorator.UpdateLayout();

        await Assert.That(layer.GetAdorners(child)).IsNotNull();
        await Assert.That(layer.GetAdorners(child).Length).IsEqualTo(1);
        await Assert.That(layer.GetAdorners(child)[0]).IsSameReferenceAs(survivor);
        await Assert.That(survivor.ArrangeCount).IsEqualTo(duringMeasure ? 1 : 0);
        if (!duringMeasure)
        {
            await Assert.That(survivor.IsArrangeValid).IsFalse();
            return;
        }

        await Assert.That(survivor.RenderSize).IsEqualTo(child.RenderSize);
        await Assert.That(survivor.IsArrangeValid).IsTrue();
    }

    /// <summary>Detached adorned elements lose their retained adorners on the next layout update.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task LayoutUpdateRemovesOrphanedAdorners()
    {
        var child = new Border { Width = ChildWidth, Height = ChildHeight };
        var decorator = new AdornerDecorator { Child = child };
        var adorner = new TestAdorner(child);
        decorator.AdornerLayer.Add(adorner);
        decorator.Measure(new(ContentWidth, ContentHeight));
        decorator.Arrange(new(0, 0, ContentWidth, ContentHeight));
        decorator.UpdateLayout();

        decorator.Child = new Border();

        await Assert.That(decorator.AdornerLayer.GetAdorners(child)).IsNotNull();

        decorator.UpdateLayout();

        await Assert.That(decorator.AdornerLayer.GetAdorners(child)).IsNull();
        await Assert.That(VisualTreeHelper.GetChildrenCount(decorator.AdornerLayer)).IsEqualTo(0);
    }

    /// <summary>Discarding a decorated tree releases its layer and long-lived layout callback.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    [SuppressMessage("Performance", "PSH1021", Justification = "This lifetime regression requires explicit collection and finalization to verify abandoned layers and callbacks are collectible.")]
    public async Task DiscardedLayersDoNotLeaveLayoutDelegatesRetainedByDispatcher()
    {
        var (layer, callback) = CreateDiscardedLayer();

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        await Assert.That(layer.IsAlive).IsFalse();
        await Assert.That(callback.IsAlive).IsFalse();

        // A subsequent layout also compacts expired weak observations.
        var element = new Border();
        element.Measure(new(ContentWidth, ContentHeight));
        element.Arrange(new(0, 0, ContentWidth, ContentHeight));

        await Assert.That(callback.IsAlive).IsFalse();
    }

    /// <summary>Creates a fully arranged tree without retaining it on the calling stack.</summary>
    /// <returns>Weak references to its layer and registered layout delegate.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference Layer, WeakReference Callback) CreateDiscardedLayer()
    {
        var child = new Border { Width = ChildWidth, Height = ChildHeight };
        var decorator = new AdornerDecorator { Child = child };
        var layer = decorator.AdornerLayer;
        layer.Add(new TestAdorner(child));
        decorator.Measure(new(ContentWidth, ContentHeight));
        decorator.Arrange(new(0, 0, ContentWidth, ContentHeight));
        decorator.UpdateLayout();
        var callback = typeof(AdornerLayer).GetField("_layoutCallback", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(layer)!;
        return (new(layer), new(callback));
    }

    /// <summary>Hosts an adorned element beneath a public transform-bearing container visual.</summary>
    private sealed class TransformHost : FrameworkElement
    {
        /// <summary>Stores the adorned child.</summary>
        private readonly UIElement _child;

        /// <summary>Initializes a new instance of the <see cref="TransformHost"/> class.</summary>
        /// <param name="child">The adorned element.</param>
        /// <param name="transform">The mutable ancestor transform.</param>
        internal TransformHost(UIElement child, Transform transform)
        {
            _child = child;
            var container = new ContainerVisual { Transform = transform };
            _ = container.Children.Add(child);
            AddVisualChild(container);
        }

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize)
        {
            _child.Measure(availableSize);
            return _child.DesiredSize;
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize)
        {
            _child.Arrange(new(new Size(ChildWidth, ChildHeight)));
            return finalSize;
        }
    }

    /// <summary>Removes itself during a virtual layout callback.</summary>
    /// <param name="element">The adorned element.</param>
    /// <param name="layer">The owning layer.</param>
    /// <param name="duringMeasure">Whether removal occurs during measurement.</param>
    private sealed class RemovingAdorner(UIElement element, AdornerLayer layer, bool duringMeasure) : Adorner(element)
    {
        /// <summary>Tracks whether the callback already removed this instance.</summary>
        private bool _removed;

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size constraint)
        {
            if (duringMeasure && !_removed)
            {
                _removed = true;
                layer.Remove(this);
            }

            return base.MeasureOverride(constraint);
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize)
        {
            if (!duringMeasure && !_removed)
            {
                _removed = true;
                layer.Remove(this);
            }

            return finalSize;
        }
    }

    /// <summary>An adorner whose template extends beyond its adorned element.</summary>
    /// <param name="element">The adorned element.</param>
    /// <param name="scale">The desired rendering scale.</param>
    private sealed class PlacementAdorner(UIElement element, double scale) : Adorner(element)
    {
        /// <summary>Gets whether layout occurred before placement was requested.</summary>
        internal bool WasArrangedWhenTransformRequested { get; private set; }

        /// <summary>Gets the requested placement for inspecting its origin.</summary>
        internal GeneralTransform? Placement { get; private set; }

        /// <inheritdoc/>
        public override GeneralTransform GetDesiredTransform(GeneralTransform transform)
        {
            WasArrangedWhenTransformRequested = RenderSize == new Size(ContentWidth, ContentHeight);
            var group = new GeneralTransformGroup();
            group.Children.Add(transform);
            group.Children.Add(new ScaleTransform(scale, scale));
            group.Children.Add(new TranslateTransform(-ChildWidth, -ChildHeight));
            Placement = group;
            return group;
        }

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size constraint) => new(ContentWidth, ContentHeight);
    }

    /// <summary>A minimal concrete adorner for the layer tests.</summary>
    /// <param name="element">The element that the adorner decorates.</param>
    private sealed class TestAdorner(UIElement element) : Adorner(element)
    {
        /// <summary>Gets the number of actual arrangement callbacks.</summary>
        internal int ArrangeCount { get; private set; }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize)
        {
            ArrangeCount++;
            return finalSize;
        }
    }
}

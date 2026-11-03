// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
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

    /// <summary>A minimal concrete adorner for the layer tests.</summary>
    /// <param name="element">The element that the adorner decorates.</param>
    private sealed class TestAdorner(UIElement element) : Adorner(element)
    {
    }
}

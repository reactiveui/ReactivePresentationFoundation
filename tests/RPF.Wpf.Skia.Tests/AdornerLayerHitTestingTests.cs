// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies the adorner layer of a window, which covers its content, takes no pointer input of its own.</summary>
public sealed class AdornerLayerHitTestingTests
{
    /// <summary>The extent of the decorator.</summary>
    private const double DecoratorExtent = 100;

    /// <summary>The extent of the content.</summary>
    private const double ContentExtent = 40;

    /// <summary>A point of the content reaches the content, and a point beside it reaches no layer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentUnderTheAdornerLayerReceivesThePointer()
    {
        var content = new Controls.Border
        {
            Width = ContentExtent,
            Height = ContentExtent,
            Background = Brushes.Red,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };
        var decorator = new Documents.AdornerDecorator { Child = content };
        decorator.Measure(new(DecoratorExtent, DecoratorExtent));
        decorator.Arrange(new(0, 0, DecoratorExtent, DecoratorExtent));

        await Assert.That(VisualHitTester.HitTest(decorator, new(1, 1))).IsSameReferenceAs(content);
        await Assert.That(VisualHitTester.HitTest(decorator, new(DecoratorExtent - 1, DecoratorExtent - 1))).IsSameReferenceAs(decorator);
        await Assert.That(decorator.InputHitTest(new(1, 1))).IsSameReferenceAs(content);
    }
}

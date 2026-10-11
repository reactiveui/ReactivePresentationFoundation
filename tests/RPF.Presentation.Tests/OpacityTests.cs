// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies opacity dependency property behavior.</summary>
public sealed class OpacityTests
{
    /// <summary>Changing opacity invalidates the element and its visual ancestors.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task OpacityChangeInvalidatesElementAndAncestors()
    {
        const double ChangedOpacity = 0.5;
        var parent = new Grid();
        var child = new UIElement();
        _ = parent.Children.Add(child);
        var childInvalidations = 0;
        var parentInvalidations = 0;
        child.Invalidated += (_, _) => childInvalidations++;
        parent.Invalidated += (_, _) => parentInvalidations++;

        child.Opacity = ChangedOpacity;

        await Assert.That(childInvalidations).IsEqualTo(1);
        await Assert.That(parentInvalidations).IsEqualTo(1);
    }

    /// <summary>Style opacity is reactive and a local value takes precedence until cleared.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task OpacityStyleValuePublishesAndLocalValueWinsUntilCleared()
    {
        const double StyledOpacity = 0.5;
        const double LocalOpacity = 0.25;
        const int ExpectedValueCount = 3;
        var style = new Style(typeof(FrameworkElement));
        style.Setters.Add(new Setter(UIElement.OpacityProperty, StyledOpacity));
        var element = new FrameworkElement { Style = style };
        var values = new List<object?>();
        using var subscription = element.ObserveValue(UIElement.OpacityProperty).Subscribe(new Observer<object?>(values.Add));

        element.Opacity = LocalOpacity;
        var localOpacity = element.Opacity;
        element.ClearValue(UIElement.OpacityProperty);
        var restoredOpacity = element.Opacity;

        await Assert.That(values.Count).IsEqualTo(ExpectedValueCount);
        await Assert.That(values[0]).IsEqualTo(StyledOpacity);
        await Assert.That(values[1]).IsEqualTo(LocalOpacity);
        await Assert.That(values[2]).IsEqualTo(StyledOpacity);
        await Assert.That(localOpacity).IsEqualTo(LocalOpacity);
        await Assert.That(restoredOpacity).IsEqualTo(StyledOpacity);
    }
}

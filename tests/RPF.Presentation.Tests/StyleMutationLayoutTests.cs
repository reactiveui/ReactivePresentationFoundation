// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks mutable style changes invalidate retained descendant layout.</summary>
public sealed class StyleMutationLayoutTests
{
    /// <summary>The initial styled width.</summary>
    private const double InitialWidth = 40;

    /// <summary>The width applied after retained layout is valid.</summary>
    private const double ChangedWidth = 80;

    /// <summary>The unchanged available layout space.</summary>
    private static readonly Size Available = new(200, 200);

    /// <summary>A setter edit reaches a cached child without first reading its property.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task SetterValueMutationInvalidatesDescendant()
    {
        var style = new Style(typeof(FrameworkElement));
        var setter = new Setter(FrameworkElement.WidthProperty, InitialWidth);
        style.Setters.Add(setter);
        var child = new FrameworkElement { Style = style };
        var panel = new StackPanel();
        _ = panel.Children.Add(child);
        panel.Measure(Available);
        await Assert.That(child.DesiredSize.Width).IsEqualTo(InitialWidth);
        setter.Value = ChangedWidth;
        panel.Measure(Available);
        await Assert.That(child.DesiredSize.Width).IsEqualTo(ChangedWidth);
        await Assert.That(panel.DesiredSize.Width).IsEqualTo(ChangedWidth);
    }

    /// <summary>Changing an inherited style reaches a cached descendant.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task BasedOnMutationInvalidatesDescendant()
    {
        var first = new Style(typeof(FrameworkElement));
        first.Setters.Add(new(FrameworkElement.WidthProperty, InitialWidth));
        var replacement = new Style(typeof(FrameworkElement));
        replacement.Setters.Add(new(FrameworkElement.WidthProperty, ChangedWidth));
        var style = new Style(typeof(FrameworkElement), first);
        var child = new FrameworkElement { Style = style };
        var panel = new StackPanel();
        _ = panel.Children.Add(child);
        panel.Measure(Available);
        style.BasedOn = replacement;
        panel.Measure(Available);
        await Assert.That(child.DesiredSize.Width).IsEqualTo(ChangedWidth);
    }

    /// <summary>Adding and removing a setter updates cached child layout.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task SetterCollectionMutationInvalidatesDescendant()
    {
        var style = new Style(typeof(FrameworkElement));
        style.Setters.Add(new(FrameworkElement.WidthProperty, InitialWidth));
        var child = new FrameworkElement { Style = style };
        var panel = new StackPanel();
        _ = panel.Children.Add(child);
        panel.Measure(Available);
        style.Setters.Add(new(FrameworkElement.WidthProperty, ChangedWidth));
        panel.Measure(Available);
        await Assert.That(child.DesiredSize.Width).IsEqualTo(ChangedWidth);
        style.Setters.RemoveAt(1);
        panel.Measure(Available);
        await Assert.That(child.DesiredSize.Width).IsEqualTo(InitialWidth);
    }
}

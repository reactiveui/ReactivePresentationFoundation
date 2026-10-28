// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks pre-application style edits and replacement invalidate retained layout.</summary>
public sealed class StyleMutationLayoutTests
{
    /// <summary>The initial styled width.</summary>
    private const double InitialWidth = 40;

    /// <summary>The width applied after retained layout is valid.</summary>
    private const double ChangedWidth = 80;

    /// <summary>The unchanged available layout space.</summary>
    private static readonly Size Available = new(200, 200);

    /// <summary>A setter remains editable before application and immutable afterwards.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task SetterValueMutationBeforeApplicationIsRetained()
    {
        var style = new Style(typeof(FrameworkElement));
        var setter = new Setter(FrameworkElement.WidthProperty, InitialWidth);
        style.Setters.Add(setter);
        setter.Value = ChangedWidth;
        var child = new FrameworkElement { Style = style };
        var panel = new StackPanel();
        _ = panel.Children.Add(child);
        panel.Measure(Available);
        panel.UpdateLayout();
        await Assert.That(child.DesiredSize.Width).IsEqualTo(ChangedWidth);
        await Assert.That(panel.DesiredSize.Width).IsEqualTo(ChangedWidth);
        await Assert.That(() => setter.Value = InitialWidth).Throws<InvalidOperationException>();
    }

    /// <summary>Replacing an inherited style reaches a cached descendant.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task BasedOnStyleReplacementInvalidatesDescendant()
    {
        var first = new Style(typeof(FrameworkElement));
        first.Setters.Add(new Setter(FrameworkElement.WidthProperty, InitialWidth));
        var replacement = new Style(typeof(FrameworkElement));
        replacement.Setters.Add(new Setter(FrameworkElement.WidthProperty, ChangedWidth));
        var style = new Style(typeof(FrameworkElement), first);
        var child = new FrameworkElement { Style = style };
        var panel = new StackPanel();
        _ = panel.Children.Add(child);
        panel.Measure(Available);
        panel.UpdateLayout();
        child.Style = new(typeof(FrameworkElement), replacement);
        panel.Measure(Available);
        panel.UpdateLayout();
        await Assert.That(child.DesiredSize.Width).IsEqualTo(ChangedWidth);
    }

    /// <summary>Pre-application collection edits and replacement update cached child layout.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task SetterCollectionEditsBeforeReplacementInvalidateDescendant()
    {
        var style = new Style(typeof(FrameworkElement));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, InitialWidth));
        var child = new FrameworkElement { Style = style };
        var panel = new StackPanel();
        _ = panel.Children.Add(child);
        panel.Measure(Available);
        panel.UpdateLayout();
        var replacement = new Style(typeof(FrameworkElement));
        replacement.Setters.Add(new Setter(FrameworkElement.WidthProperty, InitialWidth));
        replacement.Setters.Add(new Setter(FrameworkElement.WidthProperty, ChangedWidth));
        replacement.Setters.RemoveAt(0);
        child.Style = replacement;
        panel.Measure(Available);
        panel.UpdateLayout();
        await Assert.That(child.DesiredSize.Width).IsEqualTo(ChangedWidth);
        child.Style = style;
        panel.Measure(Available);
        panel.UpdateLayout();
        await Assert.That(child.DesiredSize.Width).IsEqualTo(InitialWidth);
    }
}

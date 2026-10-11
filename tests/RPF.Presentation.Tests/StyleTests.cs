// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies styles, resource scopes, and live resource expressions.</summary>
public sealed class StyleTests
{
    /// <summary>Local assignments override inherited setters until cleared.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task BasedOnStylesPreserveLocalValuePrecedence()
    {
        const double InheritedWidth = 40;
        const double InheritedHeight = 20;
        const double StyledWidth = 60;
        const double LocalWidth = 80;
        var inherited = new Style(typeof(FrameworkElement));
        inherited.Setters.Add(new Setter(FrameworkElement.WidthProperty, InheritedWidth));
        inherited.Setters.Add(new Setter(FrameworkElement.HeightProperty, InheritedHeight));
        var style = new Style(typeof(FrameworkElement), inherited);
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, StyledWidth));
        var element = new FrameworkElement { Width = LocalWidth, Style = style };
        var local = element.Width;
        var height = element.Height;
        element.ClearValue(FrameworkElement.WidthProperty);
        var restored = element.Width;
        var hasLocal = element.HasLocalValue(FrameworkElement.WidthProperty);
        element.Style = null;
        var cleared = element.Width;
        await Assert.That(local).IsEqualTo(LocalWidth);
        await Assert.That(height).IsEqualTo(InheritedHeight);
        await Assert.That(restored).IsEqualTo(StyledWidth);
        await Assert.That(hasLocal).IsFalse();
        await Assert.That(double.IsNaN(cleared)).IsTrue();
    }

    /// <summary>Implicit styles resolve through ancestors and resource replacement.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ImplicitStyleResolvesThroughAncestorResources()
    {
        const double FirstWidth = 30;
        const double SecondWidth = 50;
        var first = new Style(typeof(FrameworkElement));
        first.Setters.Add(new Setter(FrameworkElement.WidthProperty, FirstWidth));
        var second = new Style(typeof(FrameworkElement));
        second.Setters.Add(new Setter(FrameworkElement.WidthProperty, SecondWidth));
        var panel = new StackPanel();
        panel.Resources[typeof(FrameworkElement)] = first;
        var child = new FrameworkElement();
        _ = panel.Children.Add(child);
        var initial = child.Width;
        var resolvedStyle = child.GetValue(FrameworkElement.StyleProperty);
        panel.Resources[typeof(FrameworkElement)] = second;
        var replaced = child.Width;
        child.Style = null;
        var disabled = child.Width;
        child.ClearValue(FrameworkElement.StyleProperty);
        var enabled = child.Width;
        await Assert.That(initial).IsEqualTo(FirstWidth);
        await Assert.That(replaced).IsEqualTo(SecondWidth);
        await Assert.That(resolvedStyle).IsSameReferenceAs(first);
        await Assert.That(double.IsNaN(disabled)).IsTrue();
        await Assert.That(enabled).IsEqualTo(SecondWidth);
    }

    /// <summary>Live resource expressions follow dictionary updates until overwritten.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DynamicResourceTracksUpdatesAndLocalAssignmentReplacesExpression()
    {
        const string ResourceKey = "width";
        const double FirstWidth = 20;
        const double SecondWidth = 35;
        const double LocalWidth = 70;
        const double LastWidth = 90;
        var parent = new StackPanel();
        var child = new FrameworkElement();
        parent.Resources[ResourceKey] = FirstWidth;
        _ = parent.Children.Add(child);
        child.SetResourceReference(FrameworkElement.WidthProperty, ResourceKey);
        var initial = child.Width;
        parent.Resources[ResourceKey] = SecondWidth;
        var changed = child.Width;
        child.Width = LocalWidth;
        parent.Resources[ResourceKey] = LastWidth;
        var local = child.Width;
        await Assert.That(initial).IsEqualTo(FirstWidth);
        await Assert.That(changed).IsEqualTo(SecondWidth);
        await Assert.That(local).IsEqualTo(LocalWidth);
    }

    /// <summary>Resource updates publish effective values through the reactive core.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DynamicResourcePublishesReactiveEffectiveValueChanges()
    {
        const double FirstWidth = 20;
        const double SecondWidth = 35;
        const int ExpectedValueCount = 2;
        const string ResourceKey = "observed-width";
        var element = new FrameworkElement();
        element.Resources[ResourceKey] = FirstWidth;
        element.SetResourceReference(FrameworkElement.WidthProperty, ResourceKey);
        var values = new List<object?>();
        var subscription = element.ObserveValue(FrameworkElement.WidthProperty).Subscribe(new Observer<object?>(values.Add));
        element.Resources[ResourceKey] = SecondWidth;
        subscription.Dispose();
        await Assert.That(values.Count).IsEqualTo(ExpectedValueCount);
        await Assert.That(values[0]).IsEqualTo(FirstWidth);
        await Assert.That(values[1]).IsEqualTo(SecondWidth);
    }

    /// <summary>Style cycles and incompatible targets fail before setters are applied.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task InvalidStylesAreRejected()
    {
        var cycle = new Style(typeof(FrameworkElement));
        await Assert.That(() => cycle.BasedOn = cycle).Throws<ArgumentException>();
        await Assert.That(static () => new FrameworkElement { Style = new(typeof(Button)) }).Throws<InvalidOperationException>();
    }

    /// <summary>Resources resolve through ancestry and names resolve through explicit registrations.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ResourcesSearchAncestorsAndNamesUseExplicitScope()
    {
        var parent = new StackPanel();
        var child = new FrameworkElement { Name = "child" };
        _ = parent.Children.Add(child);
        parent.Resources["message"] = "hello";
        var resource = child.FindResource("message");
        var unregistered = parent.FindName(nameof(child));
        NameScope.SetNameScope(parent, new NameScope());
        parent.RegisterName(nameof(child), child);
        var found = parent.FindName(nameof(child));
        var missing = child.TryFindResource("missing");
        await Assert.That(resource).IsEqualTo("hello");
        await Assert.That(unregistered).IsNull();
        await Assert.That(found).IsSameReferenceAs(child);
        await Assert.That(missing).IsNull();
    }

    /// <summary>Invalid setter values cannot replace an already applied style.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task InvalidSetterIsRejectedBeforeReplacingExistingStyle()
    {
        const double StyledWidth = 40;
        var valid = new Style(typeof(FrameworkElement));
        valid.Setters.Add(new Setter(FrameworkElement.WidthProperty, StyledWidth));
        var invalid = new Style(typeof(FrameworkElement));
        invalid.Setters.Add(new Setter(FrameworkElement.WidthProperty, "wrong type"));
        var element = new FrameworkElement { Style = valid };
        await Assert.That(() => element.Style = invalid).Throws<ArgumentException>();
        await Assert.That(element.Width).IsEqualTo(StyledWidth);
    }
}

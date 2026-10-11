// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace RPF.Presentation.Tests;

/// <summary>Checks parent-template style precedence without relying on a first-party control theme.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class FrameworkElementTemplateStyleTests
{
    /// <summary>The named styled child in the test template.</summary>
    private const string ChildName = "StyledChild";

    /// <summary>A template binding supplies both the public Style and its setters above implicit styles.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TemplateStyleOverridesImplicitStyleAndTracksSourceChanges()
    {
        var first = CreateStyle(Brushes.Red);
        var host = CreateHost(first);
        host.Resources[typeof(Border)] = CreateStyle(Brushes.Blue);
        _ = host.ApplyTemplate();
        var child = (Border)host.Template!.FindName(ChildName, host)!;
        await Assert.That(child.Style).IsSameReferenceAs(first);
        await Assert.That(child.Background).IsSameReferenceAs(Brushes.Red);
        await Assert.That(child.ReadLocalValue(FrameworkElement.StyleProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        var second = CreateStyle(Brushes.Green);
        host.Content = second;
        await Assert.That(child.Style).IsSameReferenceAs(second);
        await Assert.That(child.Background).IsSameReferenceAs(Brushes.Green);
    }

    /// <summary>A local style or null masks the parent template until the local value is cleared.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LocalStyleAndNullOverrideTemplateStyleUntilCleared()
    {
        var parentStyle = CreateStyle(Brushes.Red);
        var host = CreateHost(parentStyle);
        _ = host.ApplyTemplate();
        var child = (Border)host.Template!.FindName(ChildName, host)!;
        var local = CreateStyle(Brushes.Green);
        child.Style = local;
        await Assert.That(child.Style).IsSameReferenceAs(local);
        await Assert.That(child.Background).IsSameReferenceAs(Brushes.Green);
        child.Style = null!;
        await Assert.That(child.Style).IsNull();
        await Assert.That(child.Background).IsNull();
        child.ClearValue(FrameworkElement.StyleProperty);
        await Assert.That(child.Style).IsSameReferenceAs(parentStyle);
        await Assert.That(child.Background).IsSameReferenceAs(Brushes.Red);
    }

    /// <summary>An explicit template null masks implicit styles until its source changes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TemplateNullMasksImplicitStyle()
    {
        var host = CreateHost(null);
        host.Resources[typeof(Border)] = CreateStyle(Brushes.Blue);
        _ = host.ApplyTemplate();
        var child = (Border)host.Template!.FindName(ChildName, host)!;
        await Assert.That(child.Style).IsNull();
        await Assert.That(child.Background).IsNull();
        host.Content = CreateStyle(Brushes.Red);
        await Assert.That(child.Background).IsSameReferenceAs(Brushes.Red);
    }

    /// <summary>Builds a template binding to an object-valued property that carries a style.</summary>
    /// <param name="style">The parent-template style source.</param>
    /// <returns>The unapplied host.</returns>
    private static ContentControl CreateHost(Style? style)
    {
        var child = new FrameworkElementFactory(typeof(Border), ChildName);
        child.SetValue(FrameworkElement.StyleProperty, new TemplateBindingExtension(ContentControl.ContentProperty));
        return new() { Content = style, Template = new(typeof(ContentControl)) { VisualTree = child } };
    }

    /// <summary>Creates a style with an observable setter.</summary>
    /// <param name="background">The background brush.</param>
    /// <returns>The style to assign.</returns>
    private static Style CreateStyle(Brush background)
    {
        var style = new Style(typeof(Border));
        style.Setters.Add(new Setter(Border.BackgroundProperty, background));
        return style;
    }
}

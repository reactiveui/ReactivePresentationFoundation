// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies which element is the templated parent of content that is presented, as in WPF.</summary>
[NotInParallel]
public sealed class PresentedContentTemplatedParentTests
{
    /// <summary>The extent of the surface the content is laid out in.</summary>
    private const double SurfaceExtent = 300;

    /// <summary>The content an application gives is no part of a template: it has no templated parent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ElementContentOfAButtonHasNoTemplatedParent()
    {
        var content = new Border();
        var button = new Button { Content = content, Template = CreateTemplate(typeof(Button)) };
        button.Measure(new(SurfaceExtent, SurfaceExtent));

        await Assert.That(content.TemplatedParent).IsNull();
        await Assert.That(VisualTreeHelper.GetParent(content)).IsTypeOf<ContentPresenter>();
    }

    /// <summary>The content of an item container is the content of the application too.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ElementContentOfAContainerHasNoTemplatedParent()
    {
        var content = new Border();
        var container = new ListBoxItem { Content = content, Template = CreateTemplate(typeof(ListBoxItem)) };
        container.Measure(new(SurfaceExtent, SurfaceExtent));

        await Assert.That(content.TemplatedParent).IsNull();
        await Assert.That(VisualTreeHelper.GetParent(content)).IsTypeOf<ContentPresenter>();
    }

    /// <summary>The element an application gives as an item of an items control is no part of a template.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ElementItemOfAnItemsControlHasNoTemplatedParent()
    {
        var content = new Border();
        var list = new ListBox
        {
            ItemContainerStyle = new(typeof(ListBoxItem)) { Setters = { new Setter(Control.TemplateProperty, CreateTemplate(typeof(ListBoxItem))) } },
        };
        _ = list.Items.Add(content);
        list.Measure(new(SurfaceExtent, SurfaceExtent));

        await Assert.That(content.TemplatedParent).IsNull();
        await Assert.That(VisualTreeHelper.GetParent(content)).IsTypeOf<ContentPresenter>();
    }

    /// <summary>The content a template declares itself for a content control is a part of the template.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentDeclaredByTheTemplateKeepsTheTemplateOwner()
    {
        var declared = new Border();
        var template = new ControlTemplate(typeof(Control)) { Factory = owner => new ContentPresenter { Content = declared } };
        var control = new Control { Template = template };
        control.Measure(new(SurfaceExtent, SurfaceExtent));

        await Assert.That(declared.TemplatedParent).IsSameReferenceAs(control);
    }

    /// <summary>The tree a data template creates belongs to the template: its templated parent is the content presenter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TreeOfADataTemplateHasThePresenterAsTemplatedParent()
    {
        var data = new DataTemplate { VisualTree = new(typeof(Border)) };
        var button = new Button { Content = "item", ContentTemplate = data, Template = CreateTemplate(typeof(Button)) };
        button.Measure(new(SurfaceExtent, SurfaceExtent));
        var presenter = (ContentPresenter)VisualTreeHelper.GetChild(VisualTreeHelper.GetChild(button, 0), 0);
        var root = (FrameworkElement)VisualTreeHelper.GetChild(presenter, 0);

        await Assert.That(root.TemplatedParent).IsSameReferenceAs(presenter);
    }

    /// <summary>Creates a template that is a grid with a content presenter.</summary>
    /// <param name="targetType">The type of the control the template is for.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateTemplate(Type targetType) => new(targetType)
    {
        Factory = static owner =>
        {
            var grid = new Grid();
            _ = grid.Children.Add(new ContentPresenter());
            return grid;
        },
    };
}

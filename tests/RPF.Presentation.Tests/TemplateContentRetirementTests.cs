// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks that the content a retired template presented can be presented by the next template.</summary>
public sealed class TemplateContentRetirementTests
{
    /// <summary>The side of the content of the probes.</summary>
    private const double ContentSize = 10;

    /// <summary>The available side of the layout of the probes.</summary>
    private const double Extent = 100;

    /// <summary>Replacing the template of a control gives its content element to the presenter of the new template and releases the old presenter.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ReplacingTheTemplateMovesTheContentToTheNewPresenter()
    {
        var content = new Border { Width = ContentSize, Height = ContentSize };
        var button = new Button { Content = content, Template = new() { Factory = static _ => new ContentPresenter() } };
        Layout(button);
        var firstPresenter = content.VisualParent;
        button.Template = new() { Factory = static _ => new Border { Child = new ContentPresenter() } };
        Layout(button);
        var secondPresenter = content.VisualParent;
        await Assert.That(firstPresenter).IsTypeOf<ContentPresenter>();
        await Assert.That(secondPresenter).IsTypeOf<ContentPresenter>();
        await Assert.That(secondPresenter).IsNotSameReferenceAs(firstPresenter);
        await Assert.That(firstPresenter!.VisualParent).IsNull();
        await Assert.That(secondPresenter!.VisualParent).IsTypeOf<Border>();
        await Assert.That(content.RenderSize).IsEqualTo(new(ContentSize, ContentSize));
    }

    /// <summary>Puts a control in a panel and lays it out.</summary>
    /// <param name="control">The control.</param>
    private static void Layout(Control control)
    {
        if (control.VisualParent is null)
        {
            var host = new StackPanel();
            _ = host.Children.Add(control);
        }

        _ = control.ApplyTemplate();
        control.Measure(new(Extent, Extent));
        control.Arrange(new(0, 0, Extent, Extent));
    }
}

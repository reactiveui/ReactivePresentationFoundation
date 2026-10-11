// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Verifies a scroll viewer with a control template scrolls its content through the scroll content presenter of the template.</summary>
public sealed class TemplatedScrollViewerTests
{
    /// <summary>The width the viewer is laid out in.</summary>
    private const double ViewportWidth = 200;

    /// <summary>The height the viewer is laid out in.</summary>
    private const double ViewportHeight = 100;

    /// <summary>The width of the content.</summary>
    private const double ContentWidth = 120;

    /// <summary>The height of the content.</summary>
    private const double ContentHeight = 400;

    /// <summary>The name of a scroll viewer in a template.</summary>
    private const string ViewerName = "Viewer";

    /// <summary>An offset the content is scrolled to.</summary>
    private const double Offset = 50;

    /// <summary>The distance a line command scrolls.</summary>
    private const double Line = 16;

    /// <summary>Verifies the viewer takes its extent, its viewport and the visibility of its scroll bars from the presenter of its template.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MetricsComeFromThePresenterOfTheTemplate()
    {
        var viewer = CreateViewer(out _);
        Layout(viewer);
        var metrics = (viewer.ExtentHeight, viewer.ViewportHeight, viewer.ScrollableHeight, viewer.ExtentWidth, viewer.ViewportWidth, viewer.ScrollableWidth);
        var bars = (viewer.ComputedVerticalScrollBarVisibility, viewer.ComputedHorizontalScrollBarVisibility);

        await Assert.That(metrics).IsEqualTo((ContentHeight, ViewportHeight, ContentHeight - ViewportHeight, ContentWidth, ViewportWidth, 0));
        await Assert.That(bars).IsEqualTo((Visibility.Visible, Visibility.Collapsed));
    }

    /// <summary>Verifies scrolling moves the content, clamps to the scrollable range and reports the change.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScrollingMovesTheContent()
    {
        var viewer = CreateViewer(out var content);
        Layout(viewer);
        var changes = 0;
        viewer.ScrollChanged += (_, _) => changes++;

        viewer.ScrollToVerticalOffset(Offset);

        viewer.UpdateLayout();
        Layout(viewer);
        var scrolled = (viewer.VerticalOffset, VisualTreeHelper.GetOffset(content).Y, changes > 0);
        viewer.LineDown();
        viewer.UpdateLayout();
        var line = viewer.VerticalOffset;
        viewer.ScrollToBottom();
        viewer.UpdateLayout();
        var bottom = viewer.VerticalOffset;
        viewer.ScrollToHorizontalOffset(Offset);
        viewer.UpdateLayout();
        var horizontal = viewer.HorizontalOffset;
        viewer.ScrollToHome();
        viewer.UpdateLayout();
        var home = viewer.VerticalOffset;

        await Assert.That(scrolled).IsEqualTo((Offset, -Offset, true));
        await Assert.That(line).IsEqualTo(Offset + Line);
        await Assert.That(bottom).IsEqualTo(ContentHeight - ViewportHeight);
        await Assert.That(horizontal).IsEqualTo(0);
        await Assert.That(home).IsEqualTo(0);
    }

    /// <summary>Verifies the viewer answers the scroll bar commands, with a template and without one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScrollBarCommandsScrollTheViewer()
    {
        var templated = CreateViewer(out _);
        Layout(templated);
        var plain = new ScrollViewer { Content = new Border { Width = ContentWidth, Height = ContentHeight } };
        Layout(plain);

        ScrollBar.LineDownCommand.Execute(null, templated);
        ScrollBar.LineDownCommand.Execute(null, plain);
        templated.UpdateLayout();
        plain.UpdateLayout();
        var lines = (templated.VerticalOffset, plain.VerticalOffset);
        ScrollBar.ScrollToVerticalOffsetCommand.Execute(Offset, templated);
        ScrollBar.ScrollToBottomCommand.Execute(null, plain);
        templated.UpdateLayout();
        plain.UpdateLayout();
        var offsets = (templated.VerticalOffset, plain.VerticalOffset);
        ScrollBar.LineUpCommand.Execute(null, templated);
        templated.UpdateLayout();
        var up = templated.VerticalOffset;

        await Assert.That(lines).IsEqualTo((Line, Line));
        await Assert.That(offsets).IsEqualTo((Offset, ContentHeight - ViewportHeight));
        await Assert.That(up).IsEqualTo(Offset - Line);
    }

    /// <summary>Verifies an axis the viewer does not scroll gives the content the width of the viewport and no scroll bar.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisabledAxisDoesNotScroll()
    {
        var viewer = CreateViewer(out _);
        viewer.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
        Layout(viewer);
        viewer.ScrollToVerticalOffset(Offset);
        viewer.UpdateLayout();
        var result = (viewer.VerticalOffset, viewer.ScrollableHeight, viewer.ComputedVerticalScrollBarVisibility);

        await Assert.That(result).IsEqualTo((0, 0, Visibility.Collapsed));
    }

    /// <summary>
    /// Verifies content a template gives a templated scroll viewer stays a part of that template, and a binding of it finds another
    /// part of the template by name across the parts of the template of the viewer.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentDeclaredInATemplateBelongsToThatTemplate()
    {
        var button = new Button { Template = new(typeof(Button)) { Factory = CreateOuterTree } };
        _ = button.ApplyTemplate();
        button.Measure(new(ViewportWidth, ViewportHeight));
        button.Arrange(new(0, 0, ViewportWidth, ViewportHeight));
        button.UpdateLayout();
        var viewer = (ScrollViewer)button.Template!.FindName(ViewerName, button)!;
        var content = (Border)viewer.Content!;
        var owners = (ReferenceEquals(content.TemplatedParent, button), ReferenceEquals(viewer.TemplatedParent, button), VisualTreeHelper.GetParent(content) is ScrollContentPresenter);
        _ = content.SetBinding(FrameworkElement.TagProperty, new Binding { ElementName = ViewerName, Path = new(ScrollViewer.ViewportHeightProperty) });
        var byName = content.Tag;

        await Assert.That(owners).IsEqualTo((true, true, true));
        await Assert.That(byName).IsEqualTo(ViewportHeight);
    }

    /// <summary>Builds the tree of a template that holds a templated scroll viewer with content of its own.</summary>
    /// <param name="owner">The templated control.</param>
    /// <returns>The scroll viewer.</returns>
    private static ScrollViewer CreateOuterTree(Control owner)
    {
        var viewer = new ScrollViewer
        {
            Name = ViewerName,
            Template = new(typeof(ScrollViewer)) { Factory = CreatePresenter },
            Content = new Border { Width = ContentWidth, Height = ContentHeight },
        };
        var names = new NameScope();
        NameScope.SetNameScope(viewer, names);
        names.RegisterName(ViewerName, viewer);
        return viewer;
    }

    /// <summary>Creates a scroll viewer whose template is a scroll content presenter, with content taller than the viewport.</summary>
    /// <param name="content">The content.</param>
    /// <returns>The viewer.</returns>
    private static ScrollViewer CreateViewer(out Border content)
    {
        content = new() { Width = ContentWidth, Height = ContentHeight };
        return new()
        {
            Template = new(typeof(ScrollViewer)) { Factory = CreatePresenter },
            Content = content,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
        };
    }

    /// <summary>Builds the tree of the template: a presenter that shows the content of the viewer.</summary>
    /// <param name="owner">The viewer.</param>
    /// <returns>The presenter.</returns>
    private static ScrollContentPresenter CreatePresenter(Control owner)
    {
        var presenter = new ScrollContentPresenter();
        _ = presenter.SetTemplateBinding(ContentPresenter.ContentProperty, new Binding { Source = owner, Path = new(ContentControl.ContentProperty) });
        return presenter;
    }

    /// <summary>Measures and arranges a viewer in the viewport.</summary>
    /// <param name="viewer">The viewer.</param>
    private static void Layout(ScrollViewer viewer)
    {
        viewer.Measure(new(ViewportWidth, ViewportHeight));
        viewer.Arrange(new(0, 0, ViewportWidth, ViewportHeight));
        viewer.UpdateLayout();
    }
}

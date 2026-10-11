// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks the style that PresentationUI gives <see cref="FlowDocumentPageViewer"/>: its key, the parts of the template and its commands.</summary>
[NotInParallel]
public sealed class FlowDocumentPageViewerStyleTests
{
    /// <summary>The width of the hosted viewer.</summary>
    private const double ViewerWidth = 400;

    /// <summary>The height of the hosted viewer.</summary>
    private const double ViewerHeight = 300;

    /// <summary>The number of the second page.</summary>
    private const int SecondPage = 2;

    /// <summary>The zoom the tests set.</summary>
    private const double TestZoom = 150;

    /// <summary>The name of the host of the find tool bar.</summary>
    private const string FindHostName = "PART_FindToolBarHost";

    /// <summary>The number of items of the context menu.</summary>
    private const int MenuItemTotal = 2;

    /// <summary>The measurer that was registered before the test.</summary>
    private ITextMeasurer? _previous;

    /// <summary>Installs deterministic text metrics.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = new ContentPointerTextMeasurer();
    }

    /// <summary>Restores the text metrics of the process.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previous;

    /// <summary>The default style key of the viewer is the component key of PresentationUI.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DefaultStyleKeyIsThePresentationUIKey()
    {
        var key = new Probe().Key;
        await Assert.That(key).IsEqualTo(new ComponentResourceKey(typeof(PresentationUIStyleResources), "PUIFlowDocumentPageViewer"));
    }

    /// <summary>The template has the find tool bar host, the page buttons, the zoom buttons, the zoom slider and one master page view.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TemplateHasTheToolBarParts()
    {
        var viewer = Host(new FlowDocumentPageViewer { Document = new PagedTestDocument() });
        var find = viewer.Template!.FindName(FindHostName, viewer);
        await Assert.That(find).IsTypeOf<Border>();
        await Assert.That(((Border)find!).Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(CommandButton(viewer, NavigationCommands.PreviousPage).ToolTip).IsEqualTo("Previous Page");
        await Assert.That(CommandButton(viewer, NavigationCommands.NextPage).ToolTip).IsEqualTo("Next Page");
        await Assert.That(CommandButton(viewer, NavigationCommands.DecreaseZoom).ToolTip).IsEqualTo("Decrease Zoom");
        await Assert.That(CommandButton(viewer, NavigationCommands.IncreaseZoom).ToolTip).IsEqualTo("Increase Zoom");
        await Assert.That(Find<Slider>(viewer)).IsNotNull();
        await Assert.That(viewer.PageViews.Count).IsEqualTo(1);
        await Assert.That(DocumentViewerBase.GetIsMasterPage(viewer.PageViews[0])).IsTrue();
    }

    /// <summary>The next page button and the previous page button change the page through their commands.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PageButtonsChangeThePage()
    {
        var viewer = Host(new FlowDocumentPageViewer { Document = new PagedTestDocument() });
        await Assert.That(viewer.PageCount).IsGreaterThan(1);
        await Assert.That(CommandButton(viewer, NavigationCommands.PreviousPage).IsEnabled).IsFalse();
        Execute(viewer, NavigationCommands.NextPage);
        await Assert.That(viewer.MasterPageNumber).IsEqualTo(SecondPage);
        await Assert.That(NavigationCommands.PreviousPage.CanExecute(null, CommandButton(viewer, NavigationCommands.PreviousPage))).IsTrue();
        Execute(viewer, NavigationCommands.PreviousPage);
        await Assert.That(viewer.MasterPageNumber).IsEqualTo(1);
    }

    /// <summary>The page count text of the template shows the page number and the page count of the viewer.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PageCountTextShowsThePageNumberAndTheCount()
    {
        var viewer = Host(new FlowDocumentPageViewer { Document = new PagedTestDocument() });
        await Assert.That(HasText(viewer, "1")).IsTrue();
        await Assert.That(HasText(viewer, viewer.PageCount.ToString(System.Globalization.CultureInfo.InvariantCulture))).IsTrue();
        Execute(viewer, NavigationCommands.NextPage);
        Layout(viewer);
        await Assert.That(HasText(viewer, SecondPage.ToString(System.Globalization.CultureInfo.InvariantCulture))).IsTrue();
    }

    /// <summary>The zoom buttons run the zoom commands and the zoom slider follows the zoom in both directions.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ZoomControlsAreBoundToTheViewer()
    {
        var viewer = Host(new FlowDocumentPageViewer { Document = new PagedTestDocument() });
        var before = viewer.Zoom;
        Execute(viewer, NavigationCommands.IncreaseZoom);
        await Assert.That(viewer.Zoom).IsEqualTo(before + viewer.ZoomIncrement);
        Execute(viewer, NavigationCommands.DecreaseZoom);
        await Assert.That(viewer.Zoom).IsEqualTo(before);
        var slider = Find<Slider>(viewer)!;
        await Assert.That(slider.Minimum).IsEqualTo(viewer.MinZoom);
        await Assert.That(slider.Maximum).IsEqualTo(viewer.MaxZoom);
        slider.Value = TestZoom;
        await Assert.That(viewer.Zoom).IsEqualTo(TestZoom);
        viewer.Zoom = viewer.MinZoom;
        await Assert.That(slider.Value).IsEqualTo(viewer.MinZoom);
    }

    /// <summary>The zoom buttons are disabled at the ends of the zoom range.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ZoomButtonsFollowTheZoomRange()
    {
        var viewer = Host(new FlowDocumentPageViewer { Document = new PagedTestDocument() });
        viewer.Zoom = viewer.MaxZoom;
        await Assert.That(CommandButton(viewer, NavigationCommands.IncreaseZoom).IsEnabled).IsFalse();
        await Assert.That(CommandButton(viewer, NavigationCommands.DecreaseZoom).IsEnabled).IsTrue();
        viewer.Zoom = viewer.MinZoom;
        await Assert.That(CommandButton(viewer, NavigationCommands.DecreaseZoom).IsEnabled).IsFalse();
    }

    /// <summary>The viewer gets the context menu of PresentationUI with Copy and Select All.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StyleGivesTheContextMenu()
    {
        var viewer = Host(new FlowDocumentPageViewer { Document = new PagedTestDocument() });
        var menu = viewer.ContextMenu;
        await Assert.That(menu).IsNotNull();
        await Assert.That(menu!.Items.Count).IsEqualTo(MenuItemTotal);
        await Assert.That(((MenuItem)menu.Items[0]!).Command).IsSameReferenceAs(ApplicationCommands.Copy);
        await Assert.That(viewer.HorizontalContentAlignment).IsEqualTo(HorizontalAlignment.Center);
        await Assert.That(viewer.Background).IsEqualTo(Brushes.Transparent);
    }

    /// <summary>Puts a page viewer in a sized grid and runs the layout pass.</summary>
    /// <typeparam name="T">The type of the viewer.</typeparam>
    /// <param name="viewer">The viewer, hosted.</param>
    /// <returns>The viewer.</returns>
    internal static T Host<T>(T viewer)
        where T : FrameworkElement
    {
        var host = new Grid { Width = ViewerWidth, Height = ViewerHeight };
        _ = host.Children.Add(viewer);
        Layout(viewer);
        return viewer;
    }

    /// <summary>Measures and arranges the host of a viewer again.</summary>
    /// <param name="viewer">The viewer.</param>
    internal static void Layout(FrameworkElement viewer)
    {
        var host = (Grid)viewer.Parent;
        host.InvalidateMeasure();
        host.Measure(new(ViewerWidth, ViewerHeight));
        host.Arrange(new(0, 0, ViewerWidth, ViewerHeight));
        host.UpdateLayout();
    }

    /// <summary>Runs a command from its button in the template.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="command">The command.</param>
    internal static void Execute(FrameworkElement viewer, RoutedCommand command)
    {
        var button = CommandButton(viewer, command);
        command.Execute(null, button);
        Layout(viewer);
    }

    /// <summary>Finds the button of the template that runs a command.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="command">The command.</param>
    /// <returns>The button.</returns>
    internal static ButtonBase CommandButton(FrameworkElement viewer, ICommand command) =>
        Find<ButtonBase>(viewer, button => ReferenceEquals(button.Command, command)) ?? throw new InvalidOperationException("No button runs the command.");

    /// <summary>Finds the first element of a type in the visual tree of a viewer.</summary>
    /// <typeparam name="T">The type of the element.</typeparam>
    /// <param name="root">The root.</param>
    /// <param name="match">A test the element must pass, or null.</param>
    /// <returns>The element, or null.</returns>
    internal static T? Find<T>(DependencyObject root, Func<T, bool>? match = null)
        where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if (child is T found && (match is null || match(found)))
            {
                return found;
            }

            if (Find(child, match) is { } deeper)
            {
                return deeper;
            }
        }

        return null;
    }

    /// <summary>Gets whether a text block of the template shows a text.</summary>
    /// <param name="root">The root.</param>
    /// <param name="text">The text.</param>
    /// <returns>True when a text block shows it.</returns>
    internal static bool HasText(DependencyObject root, string text) => Find<TextBlock>(root, block => block.Text == text) is not null;

    /// <summary>Exposes the default style key of the viewer.</summary>
    private sealed class Probe : FlowDocumentPageViewer
    {
        /// <summary>Gets the default style key.</summary>
        internal object? Key => DefaultStyleKey;
    }
}
#endif

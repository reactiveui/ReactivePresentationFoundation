// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the theme styles of <see cref="TabControl"/> and <see cref="TabItem"/> from the Aero2 theme dictionary: the template trees, the
/// values the styles set, the triggers for each strip placement and each state, and what the control does with its template parts.
/// </summary>
[NotInParallel]
public sealed class Aero2TabThemeTests
{
    /// <summary>The width of the header of a probe tab.</summary>
    private const double HeaderWidth = 40;

    /// <summary>The height of the header of a probe tab.</summary>
    private const double HeaderHeight = 16;

    /// <summary>The side of the content of a probe tab.</summary>
    private const double ContentSize = 60;

    /// <summary>The size of the space a probe is laid out in.</summary>
    private const double Space = 400;

    /// <summary>The name of the outer border of a tab.</summary>
    private const string MainBorder = "mainBorder";

    /// <summary>The name of the inner border of a tab.</summary>
    private const string InnerBorder = "innerBorder";

    /// <summary>The name of the presenter of the header of a tab.</summary>
    private const string HeaderPresenter = "contentPresenter";

    /// <summary>The name of the panel of the headers.</summary>
    private const string HeaderPanel = "HeaderPanel";

    /// <summary>The name of the border of the content.</summary>
    private const string ContentPanel = "ContentPanel";

    /// <summary>The name of the presenter of the selected content.</summary>
    private const string SelectedHost = "PART_SelectedContentHost";

    /// <summary>The count of the columns and of the rows of the template.</summary>
    private const int Pair = 2;

    /// <summary>The number of tabs of a probe.</summary>
    private const int TabCount = 3;

    /// <summary>The opacity of the header of a disabled tab.</summary>
    private const double DisabledOpacity = 0.56;

    /// <summary>The color of the border brushes of the tab control and its tabs.</summary>
    private const string BorderColor = "#FFACACAC";

    /// <summary>The background of the tab control and the inside of a tab.</summary>
    private const string White = "#FFFFFFFF";

    /// <summary>The border of a tab under the mouse.</summary>
    private const string HoverBorder = "#FF7EB4EA";

    /// <summary>The background of a disabled tab.</summary>
    private const string DisabledBackground = "#FFF0F0F0";

    /// <summary>The border of a disabled tab.</summary>
    private const string DisabledBorder = "#FFD9D9D9";

    /// <summary>Stores the previous global text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Provides deterministic text measurement for the content that is text.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new TestTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>The template of a tab control is a grid with the header panel, which hosts the tabs, and a border around the content presenter.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ControlTemplateHasTheStripAndTheContentArea()
    {
        var tabs = CreateTabs();
        var root = (Grid)VisualTreeHelper.GetChild(tabs, 0);
        var panel = (TabPanel)VisualTreeHelper.GetChild(root, 0);
        var border = (Border)VisualTreeHelper.GetChild(root, 1);
        var presenter = (ContentPresenter)border.Child;
        await Assert.That(DependencyPropertyHelper.GetValueSource(tabs, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        await Assert.That(root.Name).IsEqualTo("templateRoot");
        await Assert.That(root.ClipToBounds).IsTrue();
        await Assert.That(root.SnapsToDevicePixels).IsTrue();
        await Assert.That(KeyboardNavigation.GetTabNavigation(root)).IsEqualTo(KeyboardNavigationMode.Local);
        await Assert.That((root.ColumnDefinitions.Count, root.RowDefinitions.Count)).IsEqualTo((Pair, Pair));
        await Assert.That(root.ColumnDefinitions[1].Width).IsEqualTo(new(0));
        await Assert.That(root.RowDefinitions[0].Height).IsEqualTo(GridLength.Auto);
        await Assert.That(root.RowDefinitions[1].Height).IsEqualTo(new(1, GridUnitType.Star));
        await Assert.That(panel.Name).IsEqualTo(HeaderPanel);
        await Assert.That(panel.IsItemsHost).IsTrue();
        await Assert.That(panel.Background).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(panel.Margin).IsEqualTo(Parse("2,2,2,0"));
        await Assert.That(Panel.GetZIndex(panel)).IsEqualTo(1);
        await Assert.That(KeyboardNavigation.GetTabIndex(panel)).IsEqualTo(1);
        await Assert.That(border.Name).IsEqualTo(ContentPanel);
        await Assert.That(KeyboardNavigation.GetDirectionalNavigation(border)).IsEqualTo(KeyboardNavigationMode.Contained);
        await Assert.That(KeyboardNavigation.GetTabNavigation(border)).IsEqualTo(KeyboardNavigationMode.Local);
        await Assert.That(KeyboardNavigation.GetTabIndex(border)).IsEqualTo(Pair);
        await Assert.That(border.BorderThickness).IsEqualTo(tabs.BorderThickness);
        await Assert.That(presenter.Name).IsEqualTo("PART_SelectedContentHost");
        await Assert.That(presenter.Margin).IsEqualTo(tabs.Padding);
        await Assert.That(Presenter(tabs)).IsSameReferenceAs(presenter);
    }

    /// <summary>The style of a tab control sets the padding, the alignments, the borders and the colors of the theme.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ControlStyleSetsTheThemeValues()
    {
        var tabs = CreateTabs();
        await Assert.That(tabs.Padding).IsEqualTo(Parse("2"));
        await Assert.That((tabs.HorizontalContentAlignment, tabs.VerticalContentAlignment)).IsEqualTo((HorizontalAlignment.Center, VerticalAlignment.Center));
        await Assert.That(tabs.BorderThickness).IsEqualTo(new(1));
        await Assert.That(Aero2ButtonThemeTests.ColorOf(tabs.Background)).IsEqualTo(White);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(tabs.BorderBrush)).IsEqualTo(BorderColor);
        await Assert.That(tabs.Foreground).IsSameReferenceAs(SystemColors.ControlTextBrush);
        await Assert.That(tabs.IsTabStop).IsFalse();
        await Assert.That(KeyboardNavigation.GetDirectionalNavigation(tabs)).IsEqualTo(KeyboardNavigationMode.Contained);
        await Assert.That(tabs.TabStripPlacement).IsEqualTo(Dock.Top);
    }

    /// <summary>The tabs are generated into the header panel of the template, and the panel is the items host of the tab control.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TabsAreHostedInTheHeaderPanel()
    {
        var tabs = CreateTabs();
        var panel = Aero2ButtonThemeTests.Part<TabPanel>(tabs, HeaderPanel);
        await Assert.That(panel.Children.Count).IsEqualTo(TabCount);
        await Assert.That(panel.Children[0]).IsSameReferenceAs(tabs.Items[0]);
        await Assert.That(ItemsControl.GetItemsOwner(panel)).IsSameReferenceAs(tabs);
        await Assert.That(tabs.ItemContainerGenerator.ContainerFromIndex(1)).IsSameReferenceAs(tabs.Items[1]);
    }

    /// <summary>The selected content presenter shows the content of the selected tab and follows the selection and the content.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SelectedContentPresenterShowsTheContentOfTheSelectedTab()
    {
        var tabs = CreateTabs();
        var presenter = Presenter(tabs);
        var first = ((TabItem)tabs.Items[0]!).Content;
        var second = ((TabItem)tabs.Items[1]!).Content;
        var initial = presenter.Content;
        tabs.SelectedIndex = 1;
        var moved = presenter.Content;
        var replacement = new Border { Width = ContentSize, Height = ContentSize };
        ((TabItem)tabs.Items[1]!).Content = replacement;
        await Assert.That(initial).IsSameReferenceAs(first);
        await Assert.That(moved).IsSameReferenceAs(second);
        await Assert.That(presenter.Content).IsSameReferenceAs(replacement);
        await Assert.That(tabs.SelectedContent).IsSameReferenceAs(replacement);
    }

    /// <summary>The selected content presenter takes the alignments of the selected tab, as <c>UpdateSelectedContent</c> of WPF does.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SelectedContentPresenterTakesTheContentAlignmentsOfTheSelectedTab()
    {
        var tabs = CreateTabs();
        var second = (TabItem)tabs.Items[1]!;
        second.HorizontalContentAlignment = HorizontalAlignment.Right;
        second.VerticalContentAlignment = VerticalAlignment.Bottom;
        tabs.SelectedIndex = 1;
        var presenter = Presenter(tabs);
        await Assert.That((presenter.HorizontalAlignment, presenter.VerticalAlignment)).IsEqualTo((HorizontalAlignment.Right, VerticalAlignment.Bottom));
    }

    /// <summary>The selected content presenter shows the content with the template, selector and format of the selected tab, else those of the tab control.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SelectedContentPresenterTakesTheTemplateOfTheTabOrTheControl()
    {
        var ownerTemplate = new DataTemplate { Factory = static value => new TextBlock { Text = $"owner:{value}" } };
        var tabTemplate = new DataTemplate { Factory = static value => new TextBlock { Text = $"tab:{value}" } };
        var tabs = new TabControl { ContentTemplate = ownerTemplate, ContentStringFormat = "owner {0}" };
        var plain = new TabItem { Header = "a", Content = "one" };
        var own = new TabItem { Header = "b", Content = "two", ContentTemplate = tabTemplate };
        var formatted = new TabItem { Header = "c", Content = "three", ContentStringFormat = "tab {0}" };
        _ = tabs.Items.Add(plain);
        _ = tabs.Items.Add(own);
        _ = tabs.Items.Add(formatted);
        Layout(tabs);
        var presenter = Presenter(tabs);
        var first = (presenter.ContentTemplate, presenter.ContentStringFormat);
        tabs.SelectedIndex = 1;
        var second = (presenter.ContentTemplate, presenter.ContentStringFormat);
        tabs.SelectedIndex = Pair;
        var third = (presenter.ContentTemplate, presenter.ContentStringFormat);
        await Assert.That(first.ContentTemplate).IsSameReferenceAs(ownerTemplate);
        await Assert.That(first.ContentStringFormat).IsEqualTo("owner {0}");
        await Assert.That(second.ContentTemplate).IsSameReferenceAs(tabTemplate);
        await Assert.That(second.ContentStringFormat).IsNull();
        await Assert.That(third.ContentTemplate).IsNull();
        await Assert.That(third.ContentStringFormat).IsEqualTo("tab {0}");
    }

    /// <summary>A strip at the bottom puts the header panel in the second row, with the content in the first row.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task BottomPlacementMovesTheStripBelowTheContent()
    {
        var tabs = CreateTabs();
        var top = Snapshot(tabs);
        tabs.TabStripPlacement = Dock.Bottom;
        var bottom = Snapshot(tabs);
        await Assert.That(top).IsEqualTo((0, 0, 0, 1, GridLength.Auto, new GridLength(1, GridUnitType.Star), Parse("2,2,2,0")));
        await Assert.That(bottom).IsEqualTo((1, 0, 0, 0, new GridLength(1, GridUnitType.Star), GridLength.Auto, Parse("2,0,2,2")));
    }

    /// <summary>A strip on the left puts the header panel in a column of its own, before the content, in the one row.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LeftPlacementMovesTheStripBesideTheContent()
    {
        var tabs = CreateTabs();
        tabs.TabStripPlacement = Dock.Left;
        var root = (Grid)VisualTreeHelper.GetChild(tabs, 0);
        var panel = Aero2ButtonThemeTests.Part<TabPanel>(tabs, HeaderPanel);
        var content = Aero2ButtonThemeTests.Part<Border>(tabs, ContentPanel);
        await Assert.That((Grid.GetRow(panel), Grid.GetColumn(panel), Grid.GetRow(content), Grid.GetColumn(content))).IsEqualTo((0, 0, 0, 1));
        await Assert.That((root.ColumnDefinitions[0].Width, root.ColumnDefinitions[1].Width)).IsEqualTo((GridLength.Auto, new GridLength(1, GridUnitType.Star)));
        await Assert.That((root.RowDefinitions[0].Height, root.RowDefinitions[1].Height)).IsEqualTo((new GridLength(1, GridUnitType.Star), new GridLength(0)));
        await Assert.That(panel.Margin).IsEqualTo(Parse("2,2,0,2"));
    }

    /// <summary>A strip on the right puts the header panel in the second column, after the content.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RightPlacementMovesTheStripAfterTheContent()
    {
        var tabs = CreateTabs();
        tabs.TabStripPlacement = Dock.Right;
        var root = (Grid)VisualTreeHelper.GetChild(tabs, 0);
        var panel = Aero2ButtonThemeTests.Part<TabPanel>(tabs, HeaderPanel);
        var content = Aero2ButtonThemeTests.Part<Border>(tabs, ContentPanel);
        await Assert.That((Grid.GetRow(panel), Grid.GetColumn(panel), Grid.GetRow(content), Grid.GetColumn(content))).IsEqualTo((0, 1, 0, 0));
        await Assert.That((root.ColumnDefinitions[0].Width, root.ColumnDefinitions[1].Width)).IsEqualTo((new GridLength(1, GridUnitType.Star), GridLength.Auto));
        await Assert.That(panel.Margin).IsEqualTo(Parse("0,2,2,2"));
    }

    /// <summary>Going back to the top restores the placement of the template.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ReturningToTheTopRestoresTheTemplatePlacement()
    {
        var tabs = CreateTabs();
        var top = Snapshot(tabs);
        tabs.TabStripPlacement = Dock.Left;
        tabs.TabStripPlacement = Dock.Top;
        await Assert.That(Snapshot(tabs)).IsEqualTo(top);
    }

    /// <summary>The text of a disabled tab control is gray, through the root of the template.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DisabledControlHasTheGrayTextBrush()
    {
        var tabs = CreateTabs();
        var root = (Grid)VisualTreeHelper.GetChild(tabs, 0);
        var enabled = TextElement.GetForeground(root);
        tabs.IsEnabled = false;
        var disabled = TextElement.GetForeground(root);
        tabs.IsEnabled = true;
        await Assert.That(enabled).IsNotSameReferenceAs(SystemColors.GrayTextBrush);
        await Assert.That(disabled).IsSameReferenceAs(SystemColors.GrayTextBrush);
        await Assert.That(TextElement.GetForeground(root)).IsNotSameReferenceAs(SystemColors.GrayTextBrush);
    }

    /// <summary>The template of a tab item is a grid with an outer border around an inner one, and the presenter of the header.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ItemTemplateHasTwoBordersAndTheHeader()
    {
        var tabs = CreateTabs();
        var item = (TabItem)tabs.Items[1]!;
        var root = (Grid)VisualTreeHelper.GetChild(item, 0);
        var main = (Border)VisualTreeHelper.GetChild(root, 0);
        var inner = (Border)main.Child;
        var presenter = (ContentPresenter)VisualTreeHelper.GetChild(root, 1);
        await Assert.That(DependencyPropertyHelper.GetValueSource(item, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        await Assert.That((root.Name, main.Name, inner.Name, presenter.Name)).IsEqualTo(("templateRoot", MainBorder, InnerBorder, HeaderPresenter));
        await Assert.That(root.SnapsToDevicePixels).IsTrue();
        await Assert.That(main.BorderThickness).IsEqualTo(new(1, 1, 1, 0));
        await Assert.That(inner.BorderThickness).IsEqualTo(new(1, 1, 1, 0));
        await Assert.That(inner.Margin).IsEqualTo(new(-1));
        await Assert.That(inner.Opacity).IsEqualTo(0.0);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(inner.Background)).IsEqualTo(White);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(inner.BorderBrush)).IsEqualTo(BorderColor);
        await Assert.That(main.Background).IsSameReferenceAs(item.Background);
        await Assert.That(main.BorderBrush).IsSameReferenceAs(item.BorderBrush);
        await Assert.That(presenter.Content).IsSameReferenceAs(item.Header);
        await Assert.That(presenter.Margin).IsEqualTo(item.Padding);
        await Assert.That(presenter.RecognizesAccessKey).IsTrue();
        await Assert.That(presenter.Focusable).IsFalse();
        await Assert.That((presenter.HorizontalAlignment, presenter.VerticalAlignment)).IsEqualTo((HorizontalAlignment.Center, VerticalAlignment.Center));
    }

    /// <summary>The style of a tab item sets the colors, the padding and the alignments of the theme.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ItemStyleSetsTheThemeValues()
    {
        var item = (TabItem)CreateTabs().Items[1]!;
        await Assert.That(Aero2ButtonThemeTests.ColorOf(item.Foreground)).IsEqualTo("#FF000000");
        await Assert.That(item.Background).IsTypeOf<LinearGradientBrush>();
        await Assert.That(Aero2ButtonThemeTests.ColorOf(item.BorderBrush)).IsEqualTo(BorderColor);
        await Assert.That(item.Margin).IsEqualTo(new(0));
        await Assert.That(item.Padding).IsEqualTo(Parse("6,2,6,2"));
        await Assert.That((item.HorizontalContentAlignment, item.VerticalContentAlignment)).IsEqualTo((HorizontalAlignment.Stretch, VerticalAlignment.Stretch));
        await Assert.That(item.FocusVisualStyle).IsNotNull();
        await Assert.That(KeyboardNavigation.GetDirectionalNavigation(item)).IsEqualTo(KeyboardNavigationMode.Contained);
        await Assert.That(KeyboardNavigation.GetTabNavigation(item)).IsEqualTo(KeyboardNavigationMode.Local);
        await Assert.That(System.Windows.Automation.AutomationProperties.GetIsOffscreenBehavior(item)).IsEqualTo(System.Windows.Automation.IsOffscreenBehavior.FromClip);
    }

    /// <summary>The selected tab is raised above its neighbors, overlaps them by its margin and shows its inner border; the others do not.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SelectedTabIsRaisedAndShowsItsInnerBorder()
    {
        var tabs = CreateTabs();
        var selected = (TabItem)tabs.Items[0]!;
        var other = (TabItem)tabs.Items[1]!;
        var selectedInner = Aero2ButtonThemeTests.Part<Border>(selected, InnerBorder);
        var otherInner = Aero2ButtonThemeTests.Part<Border>(other, InnerBorder);
        await Assert.That(selected.IsSelected).IsTrue();
        await Assert.That((Panel.GetZIndex(selected), selected.Margin, selectedInner.Opacity)).IsEqualTo((1, Parse("-2,-2,-2,0"), 1.0));
        await Assert.That((Panel.GetZIndex(other), other.Margin, otherInner.Opacity)).IsEqualTo((0, new Thickness(0), 0.0));
    }

    /// <summary>The selected tab has the margin and the border thickness of each strip placement, and the other tabs keep the border thickness.</summary>
    /// <param name="placement">The strip placement.</param>
    /// <param name="margin">The margin of the selected tab, as left, top, right, bottom.</param>
    /// <param name="border">The border thickness of a tab, as left, top, right, bottom.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(Dock.Top, "-2,-2,-2,0", "1,1,1,0")]
    [Arguments(Dock.Bottom, "-2,0,-2,-2", "1,0,1,1")]
    [Arguments(Dock.Left, "-2,-2,0,-2", "1,1,0,1")]
    [Arguments(Dock.Right, "0,-2,-2,-2", "0,1,1,1")]
    public async Task TabsTakeTheMarginAndBordersOfThePlacement(Dock placement, string margin, string border)
    {
        var tabs = CreateTabs();
        tabs.TabStripPlacement = placement;
        var selected = (TabItem)tabs.Items[0]!;
        var other = (TabItem)tabs.Items[1]!;
        var expectedBorder = (Thickness)new ThicknessConverter().ConvertFromInvariantString(border)!;
        var expectedMargin = (Thickness)new ThicknessConverter().ConvertFromInvariantString(margin)!;
        await Assert.That(selected.TabStripPlacement).IsEqualTo(placement);
        await Assert.That(selected.Margin).IsEqualTo(expectedMargin);
        await Assert.That(Aero2ButtonThemeTests.Part<Border>(selected, MainBorder).BorderThickness).IsEqualTo(expectedBorder);
        await Assert.That(Aero2ButtonThemeTests.Part<Border>(selected, InnerBorder).BorderThickness).IsEqualTo(expectedBorder);
        await Assert.That(Aero2ButtonThemeTests.Part<Border>(other, MainBorder).BorderThickness).IsEqualTo(expectedBorder);
        await Assert.That(other.Margin).IsEqualTo(new(0));
    }

    /// <summary>A tab under the mouse has the light blue background and border of the theme; leaving restores the others.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HoveringATabGivesItTheMouseOverBrushes()
    {
        var tabs = CreateTabs();
        var item = (TabItem)tabs.Items[1]!;
        var main = Aero2ButtonThemeTests.Part<Border>(item, MainBorder);
        var normal = main.Background;
        item.DispatchPointerMoved(new(1, 1));
        var hover = (main.Background, Pen: Aero2ButtonThemeTests.ColorOf(main.BorderBrush));
        item.DispatchPointerExited(new(-1, -1));
        new StackPanel().DispatchPointerMoved(new(1, 1));
        await Assert.That(hover.Background).IsNotSameReferenceAs(normal);
        await Assert.That(hover.Background).IsTypeOf<LinearGradientBrush>();
        await Assert.That(hover.Pen).IsEqualTo(HoverBorder);
        await Assert.That(main.Background).IsSameReferenceAs(item.Background);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(main.BorderBrush)).IsEqualTo(BorderColor);
    }

    /// <summary>A disabled tab fades its header and has the flat gray background and border of the theme.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DisabledTabIsFadedAndGray()
    {
        var tabs = CreateTabs();
        var item = (TabItem)tabs.Items[1]!;
        var main = Aero2ButtonThemeTests.Part<Border>(item, MainBorder);
        var presenter = Aero2ButtonThemeTests.Part<ContentPresenter>(item, HeaderPresenter);
        item.IsEnabled = false;
        var disabled = (presenter.Opacity, Aero2ButtonThemeTests.ColorOf(main.Background), Aero2ButtonThemeTests.ColorOf(main.BorderBrush));
        item.IsEnabled = true;
        await Assert.That(disabled).IsEqualTo((DisabledOpacity, DisabledBackground, DisabledBorder));
        await Assert.That(presenter.Opacity).IsEqualTo(1.0);
        await Assert.That(main.Background).IsSameReferenceAs(item.Background);
    }

    /// <summary>The border of a tab on a left strip leaves out the side that faces the content, also while the tab is disabled or hovered.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StatesKeepTheBorderOfThePlacement()
    {
        var tabs = CreateTabs();
        tabs.TabStripPlacement = Dock.Left;
        var item = (TabItem)tabs.Items[1]!;
        var main = Aero2ButtonThemeTests.Part<Border>(item, MainBorder);
        item.IsEnabled = false;
        var disabled = main.BorderThickness;
        item.IsEnabled = true;
        item.DispatchPointerMoved(new(1, 1));
        var hover = main.BorderThickness;
        item.DispatchPointerExited(new(-1, -1));
        new StackPanel().DispatchPointerMoved(new(1, 1));
        await Assert.That((disabled, hover)).IsEqualTo((new Thickness(1, 1, 0, 1), new Thickness(1, 1, 0, 1)));
    }

    /// <summary>The tab control draws only what its template draws: the border of the content area with the colors of the theme.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ContentPanelRendersTheBorderOfTheTheme()
    {
        var tabs = CreateTabs();
        var content = Aero2ButtonThemeTests.Part<Border>(tabs, ContentPanel);
        using var own = new DrawingRecorder();
        tabs.RenderDrawing(own);
        var normal = Aero2ButtonThemeTests.Record(content);
        tabs.Background = Brushes.Red;
        var changed = Aero2ButtonThemeTests.Record(content);
        await Assert.That(own.Commands.Count).IsEqualTo(0);
        await Assert.That((normal.Background, normal.Pen)).IsEqualTo((White, BorderColor));
        await Assert.That(changed.Background).IsEqualTo(Aero2ButtonThemeTests.ColorOf(Brushes.Red));
    }

    /// <summary>The selected tab is drawn with the inner border over its outer border, in the colors of the tab control, and an unselected one is not.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SelectedTabRendersItsInnerBorder()
    {
        var tabs = CreateTabs();
        var selected = (TabItem)tabs.Items[0]!;
        var other = (TabItem)tabs.Items[1]!;
        var selectedInner = Paints(Aero2ButtonThemeTests.Part<Border>(selected, InnerBorder));
        var selectedMain = Paints(Aero2ButtonThemeTests.Part<Border>(selected, MainBorder));
        await Assert.That(selectedInner).Contains(White);
        await Assert.That(Aero2ButtonThemeTests.Part<Border>(selected, InnerBorder).Opacity).IsEqualTo(1.0);
        await Assert.That(Aero2ButtonThemeTests.Part<Border>(other, InnerBorder).Opacity).IsEqualTo(0.0);
        await Assert.That(selectedMain).Contains(BorderColor);
    }

    /// <summary>Probes the values of the theme triggers of a tab strip at the top or the bottom, as the row of the header, the column, the row of the content, and the sizes.</summary>
    /// <param name="tabs">The tab control.</param>
    /// <returns>The row of the panel, the column of the panel, the row and column of the content, the heights of the two rows and the margin of the panel.</returns>
    private static (int PanelRow, int PanelColumn, int ContentColumn, int ContentRow, GridLength FirstRow, GridLength SecondRow, Thickness Margin) Snapshot(TabControl tabs)
    {
        var root = (Grid)VisualTreeHelper.GetChild(tabs, 0);
        var panel = Aero2ButtonThemeTests.Part<TabPanel>(tabs, HeaderPanel);
        var content = Aero2ButtonThemeTests.Part<Border>(tabs, ContentPanel);
        return (Grid.GetRow(panel), Grid.GetColumn(panel), Grid.GetColumn(content), Grid.GetRow(content), root.RowDefinitions[0].Height, root.RowDefinitions[1].Height, panel.Margin);
    }

    /// <summary>Converts a thickness from its XAML notation.</summary>
    /// <param name="text">The thickness, such as 2,2,2,0.</param>
    /// <returns>The thickness.</returns>
    private static Thickness Parse(string text) => (Thickness)new ThicknessConverter().ConvertFromInvariantString(text)!;

    /// <summary>Finds the presenter of the content of the selected tab in the template.</summary>
    /// <param name="tabs">The tab control.</param>
    /// <returns>The presenter.</returns>
    private static ContentPresenter Presenter(TabControl tabs) => Aero2ButtonThemeTests.Part<ContentPresenter>(tabs, SelectedHost);

    /// <summary>Lays a tab control out in a panel.</summary>
    /// <param name="tabs">The tab control.</param>
    private static void Layout(TabControl tabs)
    {
        var host = new StackPanel();
        _ = host.Children.Add(tabs);
        _ = tabs.ApplyTemplate();
        tabs.Measure(new(Space, Space));
        tabs.Arrange(new(0, 0, Space, Space));
        tabs.UpdateLayout();
    }

    /// <summary>Lists the colors of the brushes and pens a border draws.</summary>
    /// <param name="border">The border.</param>
    /// <returns>The colors of the fills and of the strokes of its drawing commands.</returns>
    private static List<string?> Paints(Border border)
    {
        using var drawing = new DrawingRecorder();
        border.RenderDrawing(drawing);
        var paints = new List<string?>();
        foreach (var command in drawing.Commands)
        {
            if (command is RectangleDrawCommand rectangle)
            {
                paints.Add(Aero2ButtonThemeTests.ColorOf(rectangle.Brush));
                paints.Add(Aero2ButtonThemeTests.ColorOf(rectangle.Pen?.Brush));
            }
            else if (command is GeometryDrawCommand geometry)
            {
                paints.Add(Aero2ButtonThemeTests.ColorOf(geometry.Brush));
                paints.Add(Aero2ButtonThemeTests.ColorOf(geometry.Pen?.Brush));
            }
        }

        return paints;
    }

    /// <summary>Creates a tab control with three tabs, laid out in a panel.</summary>
    /// <returns>The tab control.</returns>
    private static TabControl CreateTabs()
    {
        var tabs = new TabControl();
        for (var index = 0; index < TabCount; index++)
        {
            _ = tabs.Items.Add(new TabItem
            {
                Header = new Border { Width = HeaderWidth, Height = HeaderHeight },
                Content = new Border { Width = ContentSize, Height = ContentSize },
            });
        }

        Layout(tabs);
        return tabs;
    }

    /// <summary>Provides deterministic text dimensions independently of a native text backend.</summary>
    private sealed class TestTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
}
#endif

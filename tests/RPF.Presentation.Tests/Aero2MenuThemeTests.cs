// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the theme styles of <see cref="Menu"/>, <see cref="MenuItem"/> and <see cref="ContextMenu"/> from the Aero2 theme dictionary: the template
/// trees of the four roles of an item, the values the styles set, the triggers of the templates, the popup of the submenu and the separators.
/// </summary>
[NotInParallel]
public sealed class Aero2MenuThemeTests
{
    /// <summary>The width a menu is laid out in.</summary>
    private const double SurfaceWidth = 400;

    /// <summary>The height a menu is laid out in.</summary>
    private const double SurfaceHeight = 200;

    /// <summary>The side of the sized header content.</summary>
    private const double ContentSize = 20;

    /// <summary>The name of the root of the templates of the items.</summary>
    private const string RootName = "templateRoot";

    /// <summary>The name of the popup of the templates of the headers.</summary>
    private const string PopupName = "PART_Popup";

    /// <summary>The name of the presenter of the icon.</summary>
    private const string IconName = "Icon";

    /// <summary>The name of the check mark.</summary>
    private const string GlyphPanelName = "GlyphPanel";

    /// <summary>The background of a menu.</summary>
    private const string MenuBackground = "#FFF0F0F0";

    /// <summary>The text color of a menu.</summary>
    private const string MenuForeground = "#FF212121";

    /// <summary>The background of a highlighted item.</summary>
    private const string HighlightBackground = "#3D26A0DA";

    /// <summary>The border of a highlighted item.</summary>
    private const string HighlightBorder = "#FF26A0DA";

    /// <summary>The text color of a disabled item.</summary>
    private const string DisabledForeground = "#FF707070";

    /// <summary>The background of a highlighted item that is disabled.</summary>
    private const string DisabledHighlightBackground = "#0A000000";

    /// <summary>The border of a highlighted item that is disabled.</summary>
    private const string DisabledHighlightBorder = "#21000000";

    /// <summary>A border thickness of one and a padding of two, in the notation of the thickness.</summary>
    private const string BorderAndPadding = "1,1,1,1;2,2,2,2";

    /// <summary>The number of columns of a top level item.</summary>
    private const int TopLevelColumns = 2;

    /// <summary>The index of the column of the gesture of a submenu item.</summary>
    private const int GestureColumnIndex = 4;

    /// <summary>The width of the check mark of a submenu item.</summary>
    private const double CheckWidth = 10;

    /// <summary>The number of columns of a submenu item.</summary>
    private const int SubmenuColumns = 6;

    /// <summary>Stores the previous global text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Provides deterministic text measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new TestTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>A menu has a border around the presenter of its items, from the theme template, and the text of the system menu font.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MenuTemplateIsABorderAroundTheItems()
    {
        var (menu, _, _) = CreateMenu();
        var border = (Border)VisualTreeHelper.GetChild(menu, 0);
        await Assert.That(DependencyPropertyHelper.GetValueSource(menu, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        await Assert.That(border.SnapsToDevicePixels).IsTrue();
        await Assert.That(border.Child).IsTypeOf<ItemsPresenter>();
        await Assert.That(Aero2ButtonThemeTests.ColorOf(menu.Background)).IsEqualTo(MenuBackground);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(menu.Foreground)).IsEqualTo(MenuForeground);
        await Assert.That(menu.VerticalContentAlignment).IsEqualTo(VerticalAlignment.Center);
        await Assert.That(menu.FontFamily).IsEqualTo(SystemFonts.MenuFontFamily);
        await Assert.That(menu.FontSize).IsEqualTo(SystemFonts.MenuFontSize);
        await Assert.That(menu.FontStyle).IsEqualTo(SystemFonts.MenuFontStyle);
        await Assert.That(menu.FontWeight).IsEqualTo(SystemFonts.MenuFontWeight);
        await Assert.That(ThemeTemplateTree.FindDescendant<WrapPanel>(menu)).IsNotNull();
    }

    /// <summary>The role of an item selects its template: a top level item, a top level header and, below a header, a submenu item and a submenu header.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RoleSelectsTheTemplate()
    {
        var (menu, header, leaf) = CreateMenu();
        var item = (MenuItem)menu.Items[1]!;
        var nested = new MenuItem { Header = CreateContent() };
        _ = nested.Items.Add(new MenuItem { Header = CreateContent() });
        _ = header.Items.Add(nested);
        Layout(menu);
        await Assert.That((header.Role, item.Role, leaf.Role, nested.Role)).IsEqualTo((MenuItemRole.TopLevelHeader, MenuItemRole.TopLevelItem, MenuItemRole.SubmenuItem, MenuItemRole.SubmenuHeader));
        await Assert.That(header.Template).IsSameReferenceAs(menu.FindResource(MenuItem.TopLevelHeaderTemplateKey));
        await Assert.That(item.Template).IsSameReferenceAs(menu.FindResource(MenuItem.TopLevelItemTemplateKey));
        await Assert.That(nested.Template).IsSameReferenceAs(menu.FindResource(MenuItem.SubmenuHeaderTemplateKey));
        await Assert.That(leaf.Template).IsSameReferenceAs(menu.FindResource(MenuItem.SubmenuItemTemplateKey));
    }

    /// <summary>A top level item and a top level header have the horizontal padding of 6, and a submenu item has none.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TopLevelItemsHaveThePaddingOfTheTheme()
    {
        var (menu, header, leaf) = CreateMenu();
        var item = (MenuItem)menu.Items[1]!;
        await Assert.That($"{Fmt(header.Padding)};{Fmt(item.Padding)};{Fmt(leaf.Padding)}").IsEqualTo("6,0,6,0;6,0,6,0;0,0,0,0");
        await Assert.That(item.Background).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(item.BorderBrush).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(Fmt(item.BorderThickness)).IsEqualTo("1,1,1,1");
    }

    /// <summary>The template of a top level item is a border around a grid of the icon, the check mark and the header.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TopLevelItemTemplateTree()
    {
        var (menu, _, _) = CreateMenu();
        var item = (MenuItem)menu.Items[1]!;
        var root = (Border)VisualTreeHelper.GetChild(item, 0);
        var grid = (Grid)root.Child;
        await Assert.That(root.Name).IsEqualTo(RootName);
        await Assert.That(root.SnapsToDevicePixels).IsTrue();
        await Assert.That(root.BorderThickness).IsEqualTo(item.BorderThickness);
        await Assert.That(grid.VerticalAlignment).IsEqualTo(VerticalAlignment.Center);
        await Assert.That(grid.ColumnDefinitions.Count).IsEqualTo(TopLevelColumns);
        var icon = (ContentPresenter)grid.Children[0];
        var glyph = (Path)grid.Children[1];
        var header = (ContentPresenter)grid.Children[2];
        await Assert.That((icon.Name, glyph.Name)).IsEqualTo((IconName, GlyphPanelName));
        await Assert.That($"{icon.Width},{icon.Height},{Fmt(icon.Margin)}").IsEqualTo("16,16,3,3,3,3");
        await Assert.That(glyph.Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(glyph.Fill)).IsEqualTo(MenuForeground);
        await Assert.That(header.Content).IsSameReferenceAs(item.Header);
        await Assert.That(Grid.GetColumn(header)).IsEqualTo(1);
        await Assert.That(header.RecognizesAccessKey).IsTrue();
        await Assert.That(header.Margin).IsEqualTo(item.Padding);
    }

    /// <summary>The template of a top level header has the popup that shows the submenu below the root of the template, with the items in it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TopLevelHeaderTemplateHasThePopup()
    {
        var (_, header, leaf) = CreateMenu();
        var popup = Aero2ButtonThemeTests.Part<Popup>(header, PopupName);
        var border = (Border)popup.Child!;
        var viewer = (ScrollViewer)border.Child;
        await Assert.That(popup.AllowsTransparency).IsTrue();
        await Assert.That(popup.Focusable).IsFalse();
        await Assert.That(popup.Placement).IsEqualTo(PlacementMode.Bottom);
        await Assert.That(popup.PlacementTarget).IsSameReferenceAs(Aero2ButtonThemeTests.Part<Border>(header, RootName));
        await Assert.That(border.Name).IsEqualTo("SubMenuBorder");
        await Assert.That(Aero2ButtonThemeTests.ColorOf(border.Background)).IsEqualTo(MenuBackground);
        await Assert.That($"{Fmt(border.BorderThickness)};{Fmt(border.Padding)}").IsEqualTo(BorderAndPadding);
        await Assert.That(viewer.Name).IsEqualTo("SubMenuScrollViewer");
        await Assert.That(viewer.Style).IsSameReferenceAs(header.FindResource(new ComponentResourceKey(typeof(FrameworkElement), "MenuScrollViewer")));
        await Assert.That(((Grid)viewer.Content).Children[^1]).IsTypeOf<ItemsPresenter>();
        await Assert.That(leaf.VisualParent is not null).IsTrue();
    }

    /// <summary>A submenu item has six columns, a box for the check mark, the header and the text of its gesture.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SubmenuItemTemplateTree()
    {
        var (_, _, leaf) = CreateMenu();
        leaf.InputGestureText = "Ctrl+O";
        _ = Realize(leaf);
        var root = (Border)VisualTreeHelper.GetChild(leaf, 0);
        var grid = (Grid)root.Child;
        var box = Aero2ButtonThemeTests.Part<Border>(leaf, GlyphPanelName);
        var gesture = Aero2ButtonThemeTests.Part<TextBlock>(leaf, "menuGestureText");
        var headerHost = Aero2ButtonThemeTests.Part<ContentPresenter>(leaf, "menuHeaderContainer");
        await Assert.That(grid.ColumnDefinitions.Count).IsEqualTo(SubmenuColumns);
        await Assert.That(Fmt(grid.Margin)).IsEqualTo("-1,-1,-1,-1");
        await Assert.That($"{grid.ColumnDefinitions[0].MinWidth},{grid.ColumnDefinitions[0].SharedSizeGroup}").IsEqualTo("22,MenuItemIconColumnGroup");
        await Assert.That(grid.ColumnDefinitions[GestureColumnIndex].SharedSizeGroup).IsEqualTo("MenuItemIGTColumnGroup");
        await Assert.That($"{box.Visibility},{box.Width},{box.Height}").IsEqualTo("Hidden,22,22");
        await Assert.That(Aero2ButtonThemeTests.ColorOf(box.Background)).IsEqualTo(HighlightBackground);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(box.BorderBrush)).IsEqualTo(HighlightBorder);
        await Assert.That(Aero2ButtonThemeTests.Part<Path>(leaf, "Glyph").Width).IsEqualTo(CheckWidth);
        await Assert.That($"{gesture.Text},{gesture.Opacity},{Grid.GetColumn(gesture)}").IsEqualTo("Ctrl+O,0.7,4");
        await Assert.That($"{Grid.GetColumn(headerHost)},{headerHost.HorizontalAlignment}").IsEqualTo("2,Left");
    }

    /// <summary>A submenu header has the arrow and the popup that shows the submenu to its right.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SubmenuHeaderTemplateTree()
    {
        var (_, header, _) = CreateMenu();
        var nested = new MenuItem { Header = CreateContent() };
        _ = nested.Items.Add(new MenuItem { Header = CreateContent() });
        _ = header.Items.Add(nested);
        _ = Realize(nested);
        var arrow = Aero2ButtonThemeTests.Part<Path>(nested, "RightArrow");
        var popup = Aero2ButtonThemeTests.Part<Popup>(nested, PopupName);
        await Assert.That($"{Grid.GetColumn(arrow)},{Fmt(arrow.Margin)}").IsEqualTo("5,10,0,0,0");
        await Assert.That(Aero2ButtonThemeTests.ColorOf(arrow.Fill)).IsEqualTo(MenuForeground);
        await Assert.That($"{popup.Placement},{popup.HorizontalOffset},{popup.VerticalOffset}").IsEqualTo("Right,-2,-3");
    }

    /// <summary>An item without an icon collapses the presenter of the icon, and a checked item shows the check mark in place of the icon.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task IconAndCheckTriggers()
    {
        var (menu, _, leaf) = CreateMenu();
        var item = (MenuItem)menu.Items[1]!;
        _ = Realize(leaf);
        var itemIcon = Aero2ButtonThemeTests.Part<ContentPresenter>(item, IconName);
        var leafIcon = Aero2ButtonThemeTests.Part<ContentPresenter>(leaf, IconName);
        var without = (itemIcon.Visibility, leafIcon.Visibility);
        item.Icon = CreateContent();
        leaf.Icon = CreateContent();
        var with = (itemIcon.Visibility, leafIcon.Visibility, itemIcon.Content is Border);
        item.IsChecked = true;
        leaf.IsChecked = true;
        var itemChecked = (Aero2ButtonThemeTests.Part<Path>(item, GlyphPanelName).Visibility, itemIcon.Visibility);
        var leafChecked = (Aero2ButtonThemeTests.Part<Border>(leaf, GlyphPanelName).Visibility, leafIcon.Visibility);
        await Assert.That(without).IsEqualTo((Visibility.Collapsed, Visibility.Collapsed));
        await Assert.That(with).IsEqualTo((Visibility.Visible, Visibility.Visible, true));
        await Assert.That(itemChecked).IsEqualTo((Visibility.Visible, Visibility.Collapsed));
        await Assert.That(leafChecked).IsEqualTo((Visibility.Visible, Visibility.Collapsed));
    }

    /// <summary>A highlighted item has the light blue background and border of the theme; a disabled one has gray text and, highlighted, a faint gray.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HighlightAndDisabledTriggers()
    {
        var (menu, _, _) = CreateMenu();
        var item = (MenuItem)menu.Items[1]!;
        var root = Aero2ButtonThemeTests.Part<Border>(item, RootName);
        var glyph = Aero2ButtonThemeTests.Part<Path>(item, GlyphPanelName);
        var normal = root.Background;
        item.DispatchPointerEntered(new(1, 1));
        var highlighted = (Aero2ButtonThemeTests.ColorOf(root.Background), Aero2ButtonThemeTests.ColorOf(root.BorderBrush));
        item.IsEnabled = false;
        var disabledHighlighted = (Aero2ButtonThemeTests.ColorOf(root.Background), Aero2ButtonThemeTests.ColorOf(root.BorderBrush));
        item.DispatchPointerExited(new(-1, -1));
        var disabled = (Aero2ButtonThemeTests.ColorOf(TextElement.GetForeground(root)), Aero2ButtonThemeTests.ColorOf(glyph.Fill));
        await Assert.That(normal).IsSameReferenceAs(item.Background);
        await Assert.That(highlighted).IsEqualTo((HighlightBackground, HighlightBorder));
        await Assert.That(disabledHighlighted).IsEqualTo((DisabledHighlightBackground, DisabledHighlightBorder));
        await Assert.That(disabled).IsEqualTo((DisabledForeground, DisabledForeground));
    }

    /// <summary>A highlighted submenu header keeps a transparent background and takes the blue border.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HighlightedSubmenuHeaderKeepsATransparentBackground()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var (menu, header, _) = CreateMenu(false);
            var nested = new MenuItem { Header = CreateContent() };
            _ = nested.Items.Add(new MenuItem { Header = CreateContent() });
            _ = header.Items.Add(nested);
            var window = new Window { Content = menu };
            window.Show();
            Layout(menu);
            header.IsSubmenuOpen = true;
            var root = Aero2ButtonThemeTests.Part<Border>(Realize(nested), RootName);
            var before = root.Background;
            nested.DispatchPointerEntered(new(1, 1));
            var highlighted = (root.Background, Aero2ButtonThemeTests.ColorOf(root.BorderBrush));
            window.Close();
            return (before, highlighted);
        });

        await Assert.That(result.highlighted.Background).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(result.highlighted.Item2).IsEqualTo(HighlightBorder);
        await Assert.That(result.before).IsSameReferenceAs(Brushes.Transparent);
    }

    /// <summary>Opening the submenu of a header opens the popup of the template, which shows the items.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OpeningTheSubmenuOpensThePopupOfTheTemplate()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var (menu, header, _) = CreateMenu(false);
            var window = new Window { Content = menu };
            window.Show();
            menu.Measure(new(SurfaceWidth, SurfaceHeight));
            menu.Arrange(new(0, 0, SurfaceWidth, SurfaceHeight));
            var popup = Aero2ButtonThemeTests.Part<Popup>(header, PopupName);
            header.IsSubmenuOpen = true;
            var open = (header.IsSubmenuOpen, popup.IsOpen);
            header.IsSubmenuOpen = false;
            var closed = (header.IsSubmenuOpen, popup.IsOpen);
            window.Close();
            return (open, closed);
        });

        await Assert.That(result.open).IsEqualTo((true, true));
        await Assert.That(result.closed).IsEqualTo((false, false));
    }

    /// <summary>A separator among the items of a submenu takes the separator style of menu items, which starts the line after the column of the icons.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SeparatorTakesTheMenuItemSeparatorStyle()
    {
        var (menu, header, _) = CreateMenu();
        var separator = new Separator();
        _ = header.Items.Add(separator);
        Layout(menu);
        separator.Measure(new(SurfaceWidth, SurfaceHeight));
        var border = (Border)VisualTreeHelper.GetChild(separator, 0);
        await Assert.That(separator.Style).IsSameReferenceAs(menu.FindResource(MenuItem.SeparatorStyleKey));
        await Assert.That(Aero2ButtonThemeTests.ColorOf(separator.Background)).IsEqualTo("#FFD7D7D7");
        await Assert.That($"{separator.MinHeight};{Fmt(border.Margin)}").IsEqualTo("1;30,0,0,0");
    }

    /// <summary>The style of a context menu sets the colors, the font and the padding of the theme, and its template has the shadow, the border, the scroll viewer and the items.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ContextMenuStyleAndTemplate()
    {
        var menu = new ContextMenu();
        _ = menu.Items.Add(new MenuItem { Header = CreateContent() });
        var host = new StackPanel();
        _ = host.Children.Add(menu);
        Layout(menu);
        var shadow = (Decorator)VisualTreeHelper.GetChild(menu, 0);
        var border = (Border)shadow.Child;
        var viewer = (ScrollViewer)border.Child;
        await Assert.That($"{shadow.GetType().Name},{shadow.Name}").IsEqualTo("SystemDropShadowChrome,Shdw");
        await Assert.That($"{border.Name},{viewer.Name}").IsEqualTo("ContextMenuBorder,ContextMenuScrollViewer");
        await Assert.That(Aero2ButtonThemeTests.ColorOf(menu.Background)).IsEqualTo("#FFF5F5F5");
        await Assert.That(Aero2ButtonThemeTests.ColorOf(menu.BorderBrush)).IsEqualTo("#FF959595");
        await Assert.That($"{Fmt(menu.BorderThickness)};{Fmt(menu.Padding)}").IsEqualTo(BorderAndPadding);
        await Assert.That(menu.Foreground).IsSameReferenceAs(SystemColors.MenuTextBrush);
        await Assert.That(menu.FontFamily).IsEqualTo(SystemFonts.MenuFontFamily);
        await Assert.That(Grid.GetIsSharedSizeScope(menu)).IsTrue();
        await Assert.That(menu.HasDropShadow).IsEqualTo(SystemParameters.DropShadow);
        await Assert.That(Fmt(viewer.Margin)).IsEqualTo("1,0,1,0");
        await Assert.That(ThemeTemplateTree.FindDescendant<ItemsPresenter>(viewer)).IsNotNull();
    }

    /// <summary>A context menu with a drop shadow takes the margin and the color of the shadow from the template.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ContextMenuDropShadowTrigger()
    {
        var menu = new ContextMenu { HasDropShadow = false };
        var host = new StackPanel();
        _ = host.Children.Add(menu);
        Layout(menu);
        var shadow = Aero2ButtonThemeTests.Part<Decorator>(menu, "Shdw");
        var without = Fmt(shadow.Margin);
        menu.HasDropShadow = true;
        var with = Fmt(shadow.Margin);
        await Assert.That(without).IsEqualTo("0,0,0,0");
        await Assert.That(with).IsEqualTo("0,0,5,5");
    }

    /// <summary>The template of the content of a submenu is a border around a lighter border around the content.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SubmenuContentTemplate()
    {
        var control = new ContentControl { Content = CreateContent() };
        var host = new StackPanel();
        _ = host.Children.Add(control);
        control.Template = (ControlTemplate)control.FindResource(new ComponentResourceKey(typeof(FrameworkElement), "SubmenuContent"));
        Layout(control);
        var outer = (Border)VisualTreeHelper.GetChild(control, 0);
        var inner = (Border)outer.Child;
        await Assert.That($"{Fmt(outer.BorderThickness)};{Fmt(outer.Padding)}").IsEqualTo(BorderAndPadding);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(inner.Background)).IsEqualTo(MenuBackground);
        await Assert.That(inner.Child).IsTypeOf<ContentPresenter>();
    }

    /// <summary>Writes a thickness in the notation of the theme sources.</summary>
    /// <param name="thickness">The thickness.</param>
    /// <returns>The thickness as left, top, right and bottom.</returns>
    private static string Fmt(Thickness thickness) => $"{thickness.Left},{thickness.Top},{thickness.Right},{thickness.Bottom}";

    /// <summary>Measures an item of a submenu, which is not laid out by its popup while that is closed, so that it takes its theme template.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The same item.</returns>
    private static MenuItem Realize(MenuItem item)
    {
        item.Measure(new(SurfaceWidth, SurfaceHeight));
        return item;
    }

    /// <summary>Creates sized content that needs no text measurement.</summary>
    /// <returns>The content.</returns>
    private static Border CreateContent() => new() { Width = ContentSize, Height = ContentSize };

    /// <summary>Lays out an element in a deterministic rectangle.</summary>
    /// <param name="element">The element.</param>
    private static void Layout(FrameworkElement element)
    {
        element.Measure(new(SurfaceWidth, SurfaceHeight));
        element.Arrange(new(0, 0, SurfaceWidth, SurfaceHeight));
        element.UpdateLayout();
    }

    /// <summary>Creates a menu in a panel with a header that has one item, and a second item without items, laid out.</summary>
    /// <param name="hosted">Whether the menu is put in a panel, as most of the probes need it for its theme template.</param>
    /// <returns>The menu, the header and the item of the header.</returns>
    private static (Menu Menu, MenuItem Header, MenuItem Leaf) CreateMenu(bool hosted = true)
    {
        var menu = new Menu();
        var header = new MenuItem { Header = CreateContent() };
        var leaf = new MenuItem { Header = CreateContent() };
        _ = header.Items.Add(leaf);
        _ = menu.Items.Add(header);
        _ = menu.Items.Add(new MenuItem { Header = CreateContent() });
        if (hosted)
        {
            _ = new StackPanel().Children.Add(menu);
        }

        Layout(menu);
        return (menu, header, leaf);
    }

    /// <summary>Provides deterministic text dimensions independently of a native text backend.</summary>
    private sealed class TestTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
}
#endif

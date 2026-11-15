// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using WpfRibbon = System.Windows.Controls.Ribbon.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the split menu item of the ribbon: its properties, default styles and templates, its two parts, its keys and its key tips.</summary>
[NotInParallel]
public sealed class RibbonSplitMenuItemTests
{
    /// <summary>A header.</summary>
    private const string Header = "Paste";

    /// <summary>A title of a tooltip.</summary>
    private const string Title = "Paste options";

    /// <summary>A key tip.</summary>
    private const string KeyTip = "V";

    /// <summary>The name of the button of the header.</summary>
    private const string HeaderName = "PART_HeaderButton";

    /// <summary>The name of the toggle button that opens the submenu.</summary>
    private const string ArrowName = "PART_ArrowToggleButton";

    /// <summary>The name of the border behind the header button.</summary>
    private const string LeftName = "HighlightLeftBorder";

    /// <summary>The name of the border behind the arrow button.</summary>
    private const string RightName = "HighlightRightBorder";

    /// <summary>The name of the overlay of the border behind the arrow button.</summary>
    private const string RightOverlayName = "HighlightRightBorderOverlay";

    /// <summary>The name of the overlay of the border behind the header button.</summary>
    private const string LeftOverlayName = "HighlightLeftBorderOverlay";

    /// <summary>The name of the check mark.</summary>
    private const string CheckMarkName = "CheckMark";

    /// <summary>The name of the image.</summary>
    private const string ImageName = "Image";

    /// <summary>The name of the side bar.</summary>
    private const string SideBarName = "PART_SideBarBorder";

    /// <summary>The initial delay of the tooltip of a ribbon control.</summary>
    private const int ShowDelay = 900;

    /// <summary>The left padding of the header of an item.</summary>
    private const double HeaderPadding = 3;

    /// <summary>The opacity of the parts of a disabled item.</summary>
    private const double DisabledOpacity = 0.5;

    /// <summary>The width of the window.</summary>
    private const double WindowWidth = 400;

    /// <summary>The height of the window.</summary>
    private const double WindowHeight = 300;

    /// <summary>The first thickness of the tests of the border: left, top, right, bottom.</summary>
    private static readonly Thickness FirstThickness = new(1, 2, 3, 4);

    /// <summary>The second thickness of the tests of the border: left, top, right, bottom.</summary>
    private static readonly Thickness SecondThickness = new(5, 6, 7, 8);

    /// <summary>Verifies the properties are the ones of the split button, and their defaults.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PropertiesAreThoseOfTheSplitButton()
    {
        var item = new RibbonSplitMenuItem { HeaderKeyTip = KeyTip, DropDownToolTipTitle = Title };

        await Assert.That(RibbonSplitMenuItem.DropDownToolTipTitleProperty).IsSameReferenceAs(RibbonSplitButton.DropDownToolTipTitleProperty);
        await Assert.That(RibbonSplitMenuItem.HeaderKeyTipProperty).IsSameReferenceAs(RibbonSplitButton.HeaderKeyTipProperty);
        await Assert.That(RibbonSplitMenuItem.HeaderQuickAccessToolBarIdProperty).IsSameReferenceAs(RibbonSplitButton.HeaderQuickAccessToolBarIdProperty);
        await Assert.That(item.HeaderKeyTip).IsEqualTo(KeyTip);
        await Assert.That(item.DropDownToolTipTitle).IsEqualTo(Title);
        await Assert.That(item.DropDownToolTipDescription).IsNull();
        await Assert.That(item.DropDownToolTipImageSource).IsNull();
        await Assert.That(item.DropDownToolTipFooterTitle).IsNull();
        await Assert.That(item.DropDownToolTipFooterDescription).IsNull();
        await Assert.That(item.DropDownToolTipFooterImageSource).IsNull();
        await Assert.That(item.HeaderQuickAccessToolBarId).IsNull();
    }

    /// <summary>Verifies the item stays enabled while its command cannot run, because its header button shows the state of the command.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ItemIsEnabledWhileItsCommandCannotRun()
    {
        var item = Prepare(new RibbonSplitMenuItem { Header = Header, Command = new NeverCommand() });
        var header = Find<ButtonBase>(item, HeaderName);

        await Assert.That(item.IsEnabled).IsTrue();
        await Assert.That(header.IsEnabled).IsFalse();
    }

    /// <summary>Verifies the default style: a transparent item with the brushes of its states from its ribbon.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultStyleIsTheOneOfTheTheme()
    {
        var ribbon = new WpfRibbon { MouseOverBackground = Brushes.Orange, PressedBorderBrush = Brushes.Brown };
        var item = Prepare(new RibbonSplitMenuItem { Header = Header });
        SetRibbon(item, ribbon);

        await Assert.That(item.Background).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(item.BorderBrush).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(item.FocusVisualStyle).IsNull();
        await Assert.That(item.Padding.Left).IsEqualTo(HeaderPadding);
        await Assert.That(item.MouseOverBackground).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(item.PressedBorderBrush).IsSameReferenceAs(Brushes.Brown);
        await Assert.That(ToolTipService.GetInitialShowDelay(item)).IsEqualTo(ShowDelay);
        await Assert.That(ToolTipService.GetIsEnabled(item)).IsFalse();
    }

    /// <summary>Verifies the template has the two parts, and the header button shows the header and the image of the item.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TemplateHasTheTwoPartsAndTheHeaderButtonFollowsTheItem()
    {
        var image = new DrawingImage();
        var item = Prepare(new RibbonSplitMenuItem { Header = Header, ImageSource = image, HeaderKeyTip = KeyTip, HeaderQuickAccessToolBarId = "id" });
        var header = Find<RibbonButton>(item, HeaderName);
        var arrow = Find<RibbonToggleButton>(item, ArrowName);

        await Assert.That(header.Content).IsEqualTo(Header);
        await Assert.That(header.SmallImageSource).IsSameReferenceAs(image);
        await Assert.That(KeyTipService.GetKeyTip(header)).IsEqualTo(KeyTip);
        await Assert.That(RibbonControlService.GetQuickAccessToolBarId(header)).IsEqualTo("id");
        await Assert.That(header.Focusable).IsFalse();
        await Assert.That(arrow.Focusable).IsFalse();
        await Assert.That(arrow.ClickMode).IsEqualTo(ClickMode.Press);
        await Assert.That(Internal<ButtonBase>(item, "HeaderButton")).IsSameReferenceAs(header);
        await Assert.That(Internal<RibbonToggleButton>(item, "ArrowToggleButton")).IsSameReferenceAs(arrow);
    }

    /// <summary>Verifies the arrow button shows only while the item has items, and its tooltip properties follow the drop down tooltip properties.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ArrowButtonShowsWithItemsAndHasItsOwnToolTip()
    {
        var item = Prepare(new RibbonSplitMenuItem { Header = Header, DropDownToolTipTitle = Title, DropDownToolTipDescription = "More" });
        var arrow = Find<RibbonToggleButton>(item, ArrowName);
        var without = arrow.Visibility;

        _ = item.Items.Add(new RibbonMenuItem { Header = "Cut" });
        var with = arrow.Visibility;
        item.DropDownToolTipTitle = "Other";

        await Assert.That(without).IsEqualTo(Visibility.Collapsed);
        await Assert.That(with).IsEqualTo(Visibility.Visible);
        await Assert.That(arrow.ToolTipTitle).IsEqualTo("Other");
        await Assert.That(arrow.ToolTipDescription).IsEqualTo("More");
        await Assert.That(Internal<bool>(item, "CanOpenSubMenu")).IsTrue();
    }

    /// <summary>Verifies the arrow button follows the submenu of the item both ways.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ArrowButtonFollowsTheSubmenu()
    {
        var (window, item) = Show();
        var arrow = Find<RibbonToggleButton>(item, ArrowName);

        item.IsSubmenuOpen = true;
        var checkedWhileOpen = arrow.IsChecked;
        arrow.IsChecked = false;
        var closed = item.IsSubmenuOpen;
        window.Close();

        await Assert.That(checkedWhileOpen).IsTrue();
        await Assert.That(closed).IsFalse();
    }

    /// <summary>Verifies the border thickness of the item goes to the two highlight borders without the edge they share.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task BorderThicknessIsSplitBetweenTheHighlightBorders()
    {
        var item = Prepare(new RibbonSplitMenuItem { Header = Header, BorderThickness = FirstThickness });
        var left = Find<Border>(item, LeftName);
        var right = Find<Border>(item, RightName);

        item.BorderThickness = SecondThickness;

        await Assert.That(left.BorderThickness).IsEqualTo(new(SecondThickness.Left, SecondThickness.Top, 0, SecondThickness.Bottom));
        await Assert.That(right.BorderThickness).IsEqualTo(new(0, SecondThickness.Top, SecondThickness.Right, SecondThickness.Bottom));
    }

    /// <summary>Verifies a click of the header button clicks the item and runs its command.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task HeaderClickClicksTheItem()
    {
        var command = new CountingCommand();
        var item = Prepare(new RibbonSplitMenuItem { Header = Header, Command = command });
        var clicks = 0;
        item.Click += (_, _) => clicks++;
        var header = Find<RibbonButton>(item, HeaderName);

        header.RaiseEvent(new(ButtonBase.ClickEvent, header));

        await Assert.That(clicks).IsEqualTo(1);
        await Assert.That(command.Count).IsEqualTo(1);
    }

    /// <summary>Verifies the header of a checkable item is a toggle button that is checked with the item.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CheckableItemHasAToggleButtonAsHeader()
    {
        var item = Prepare(new RibbonSplitMenuItem { Header = Header, IsCheckable = true, ImageSource = new DrawingImage() });
        var header = Find<RibbonToggleButton>(item, HeaderName);

        item.IsChecked = true;
        var mark = Find<System.Windows.Shapes.Path>(item, CheckMarkName);
        var image = Find<Image>(item, ImageName);

        await Assert.That(header.IsChecked).IsTrue();
        await Assert.That(mark.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(image.Visibility).IsEqualTo(Visibility.Hidden);
        await Assert.That(Internal<ButtonBase>(item, "HeaderButton")).IsSameReferenceAs(header);
    }

    /// <summary>Verifies the item is pressed while its header button is pressed.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ItemIsPressedWhileTheHeaderButtonIs()
    {
        var item = Prepare(new RibbonSplitMenuItem { Header = Header });
        var header = Find<RibbonButton>(item, HeaderName);
        var left = Find<Border>(item, LeftName);
        item.PressedBackground = Brushes.Green;

        SetPressed(header, true);
        var pressed = (item.IsPressed, left.Background);
        SetPressed(header, false);

        await Assert.That(pressed.IsPressed).IsTrue();
        await Assert.That(pressed.Background).IsSameReferenceAs(Brushes.Green);
        await Assert.That(item.IsPressed).IsFalse();
    }

    /// <summary>Verifies the highlight colors go to the parts: the right part when the item is highlighted, and the left part while the header button is enabled.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task HighlightColorsGoToTheParts()
    {
        var (window, item) = Show();
        item.MouseOverBackground = Brushes.Orange;
        item.MouseOverBorderBrush = Brushes.Red;
        var left = Find<Border>(item, LeftName);
        var right = Find<Border>(item, RightName);
        var rightOverlay = Find<Border>(item, RightOverlayName);
        var sideBar = Find<Border>(item, SideBarName);

        SetHighlighted(item, true);
        var highlighted = (Left: left.Background, Right: right.Background, Edge: right.BorderBrush, SideBar: sideBar.Background, Overlay: rightOverlay.Background);
        item.IsSubmenuOpen = true;
        var open = rightOverlay.Background;
        window.Close();

        await Assert.That(highlighted.Left).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(highlighted.Right).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(highlighted.Edge).IsSameReferenceAs(Brushes.Red);
        await Assert.That(highlighted.SideBar).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(((SolidColorBrush)highlighted.Overlay!).Color).IsEqualTo(Color.FromArgb(0x80, 0xFF, 0xFF, 0xFF));
        await Assert.That(open).IsSameReferenceAs(Brushes.Transparent);
    }

    /// <summary>Verifies a disabled header button dims the image and the text, and a disabled item dims the arrow.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DisabledStatesDimTheParts()
    {
        var item = Prepare(new RibbonSplitMenuItem { Header = Header, Command = new NeverCommand() });
        _ = item.Items.Add(new RibbonMenuItem { Header = "Cut" });
        var image = Find<Image>(item, ImageName);
        var header = Find<RibbonButton>(item, HeaderName);
        var arrow = Find<RibbonToggleButton>(item, ArrowName);

        var headerDisabled = (image.Opacity, ((SolidColorBrush)TextElement.GetForeground(header)).Color);
        item.IsEnabled = false;

        await Assert.That(headerDisabled.Opacity).IsEqualTo(DisabledOpacity);
        await Assert.That(headerDisabled.Color).IsEqualTo(Color.FromArgb(0xFF, 0x9E, 0x9E, 0x9E));
        await Assert.That(arrow.Opacity).IsEqualTo(DisabledOpacity);
    }

    /// <summary>Verifies the header can only be added to the quick access tool bar by itself when it has an identifier.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task HeaderCanBeAddedToTheToolBarWithAnIdentifier()
    {
        var item = Prepare(new RibbonSplitMenuItem { Header = Header });
        var header = Find<RibbonButton>(item, HeaderName);
        var without = RibbonControlService.GetCanAddToQuickAccessToolBarDirectly(header);

        item.HeaderQuickAccessToolBarId = "id";

        await Assert.That(without).IsFalse();
        await Assert.That(RibbonControlService.GetCanAddToQuickAccessToolBarDirectly(header)).IsTrue();
    }

    /// <summary>Verifies the enter key clicks an item that has a submenu, instead of opening it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EnterClicksAnItemWithItems()
    {
        var item = Prepare(new RibbonSplitMenuItem { Header = Header });
        _ = item.Items.Add(new RibbonMenuItem { Header = "Cut" });
        var clicks = 0;
        item.Click += (_, _) => clicks++;

        var enter = PressKey(item, Key.Enter);

        await Assert.That((clicks, enter.Handled, item.IsSubmenuOpen)).IsEqualTo((1, true, false));
    }

    /// <summary>Verifies the key tip of the item is placed at the arrow button, and the key tip of the header button at the side bar.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task KeyTipsAreAtTheTwoParts()
    {
        var item = Prepare(new RibbonSplitMenuItem { Header = Header });
        _ = item.Items.Add(new RibbonMenuItem { Header = "Cut" });
        var header = Find<RibbonButton>(item, HeaderName);
        var arrow = Find<RibbonToggleButton>(item, ArrowName);
        var sideBar = Find<Border>(item, SideBarName);
        var own = new ActivatingKeyTipEventArgs { RoutedEvent = KeyTipService.ActivatingKeyTipEvent, Source = item };
        var headers = new ActivatingKeyTipEventArgs { RoutedEvent = KeyTipService.ActivatingKeyTipEvent, Source = header };

        item.RaiseEvent(own);
        item.RaiseEvent(headers);
        var leaf = new RibbonSplitMenuItem();
        var none = new ActivatingKeyTipEventArgs { RoutedEvent = KeyTipService.ActivatingKeyTipEvent, Source = leaf };
        leaf.RaiseEvent(none);

        await Assert.That(own.PlacementTarget).IsSameReferenceAs(arrow);
        await Assert.That(own.KeyTipHorizontalPlacement).IsEqualTo(KeyTipHorizontalPlacement.KeyTipCenterAtTargetCenter);
        await Assert.That(headers.PlacementTarget).IsSameReferenceAs(sideBar);
        await Assert.That(headers.KeyTipHorizontalPlacement).IsEqualTo(KeyTipHorizontalPlacement.KeyTipLeftAtTargetCenter);
        await Assert.That(none.KeyTipVisibility).IsEqualTo(Visibility.Collapsed);
    }

    /// <summary>Verifies accessing the key tip of the item opens its submenu and makes the popup the scope of the key tips, while the item without items does nothing but handle it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task AccessingTheKeyTipOpensTheSubmenu()
    {
        var item = new RibbonSplitMenuItem { Header = Header };
        _ = item.Items.Add(new RibbonMenuItem { Header = "Cut" });
        var window = new Window { Content = item, Width = WindowWidth, Height = WindowHeight };
        window.Show();
        RibbonMenuScene.Pump();
        var accessed = new KeyTipAccessedEventArgs { RoutedEvent = KeyTipService.KeyTipAccessedEvent, Source = item };

        item.RaiseEvent(accessed);
        var opened = (item.IsSubmenuOpen, accessed.Handled, accessed.TargetKeyTipScope is not null);
        var leaf = new RibbonSplitMenuItem();
        var leafAccessed = new KeyTipAccessedEventArgs { RoutedEvent = KeyTipService.KeyTipAccessedEvent, Source = leaf };
        leaf.RaiseEvent(leafAccessed);
        window.Close();

        await Assert.That(opened).IsEqualTo((true, true, true));
        await Assert.That((leafAccessed.Handled, leaf.IsSubmenuOpen)).IsEqualTo((true, false));
    }

    /// <summary>Verifies a click on the arrow does not dismiss the popups above the item, and a click elsewhere does.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ClickOnTheArrowDoesNotDismissThePopups()
    {
        var item = Prepare(new RibbonSplitMenuItem { Header = Header });
        _ = item.Items.Add(new RibbonMenuItem { Header = "Cut" });
        var arrow = Find<RibbonToggleButton>(item, ArrowName);
        var header = Find<RibbonButton>(item, HeaderName);

        var fromArrow = new RibbonDismissPopupEventArgs(RibbonDismissPopupMode.Always) { RoutedEvent = RibbonControlService.DismissPopupEvent, Source = arrow };
        item.RaiseEvent(fromArrow);
        var fromHeader = new RibbonDismissPopupEventArgs(RibbonDismissPopupMode.Always) { RoutedEvent = RibbonControlService.DismissPopupEvent, Source = header };
        item.RaiseEvent(fromHeader);

        await Assert.That(fromArrow.Handled).IsTrue();
        await Assert.That(fromHeader.Handled).IsFalse();
    }

    /// <summary>Verifies the submenu of the item opens from the arrow button in a shown window and shows the items.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ArrowOpensThePopupInAWindow()
    {
        var item = new RibbonSplitMenuItem { Header = Header };
        _ = item.Items.Add(new RibbonMenuItem { Header = "Cut" });
        var window = new Window { Content = item, Width = WindowWidth, Height = WindowHeight };
        window.Show();
        RibbonMenuScene.Pump();
        var arrow = Find<RibbonToggleButton>(item, ArrowName);
        var popup = Find<Popup>(item, "PART_Popup");

        arrow.IsChecked = true;
        RibbonMenuScene.Pump();
        var state = (item.IsSubmenuOpen, popup.IsOpen);
        var container = item.ItemContainerGenerator.ContainerFromIndex(0);
        window.Close();

        await Assert.That(state).IsEqualTo((true, true));
        await Assert.That(container).IsTypeOf<RibbonMenuItem>();
    }

    /// <summary>Verifies the checkable template replaces the template of the item, and the high contrast borders are drawn by none of the two.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CheckableTemplateReplacesTheTemplate()
    {
        var item = Prepare(new RibbonSplitMenuItem { Header = Header });
        var plain = item.Template;

        item.IsCheckable = true;
        _ = item.ApplyTemplate();
        var left = Find<Border>(item, LeftOverlayName);

        await Assert.That(item.Template).IsNotSameReferenceAs(plain);
        await Assert.That(left).IsNotNull();
    }

    /// <summary>Verifies the item has a peer of a menu item.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ItemCreatesItsPeer()
    {
        var item = new RibbonSplitMenuItem();

        await Assert.That(System.Windows.Automation.Peers.UIElementAutomationPeer.CreatePeerForElement(item)).IsTypeOf<System.Windows.Automation.Peers.RibbonMenuItemAutomationPeer>();
    }

    /// <summary>Reads an internal property of an item.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="item">The item.</param>
    /// <param name="name">The name of the property.</param>
    /// <returns>The value.</returns>
    private static T? Internal<T>(object item, string name) => (T?)item.GetType().GetProperty(name, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(item);

    /// <summary>Shows an item with a submenu in a window.</summary>
    /// <returns>The window and the item.</returns>
    private static (Window Window, RibbonSplitMenuItem Item) Show()
    {
        var item = new RibbonSplitMenuItem { Header = Header };
        _ = item.Items.Add(new RibbonMenuItem { Header = "Cut" });
        var window = new Window { Content = item, Width = WindowWidth, Height = WindowHeight };
        window.Show();
        RibbonMenuScene.Pump();
        return (window, item);
    }

    /// <summary>Makes a menu item highlighted, the way a selection does.</summary>
    /// <param name="item">The item.</param>
    /// <param name="value">Whether it is highlighted.</param>
    private static void SetHighlighted(RibbonMenuItem item, bool value) =>
        _ = typeof(MenuItem).GetMethod("SetHighlight", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(item, [value]);

    /// <summary>Presses or releases a button.</summary>
    /// <param name="button">The button.</param>
    /// <param name="value">Whether it is pressed.</param>
    private static void SetPressed(ButtonBase button, bool value) =>
        button.SetValue((DependencyPropertyKey)typeof(ButtonBase).GetField("IsPressedPropertyKey", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!, value);

    /// <summary>Gives an element the ribbon that owns it, the way the ribbon does.</summary>
    /// <param name="element">The element.</param>
    /// <param name="ribbon">The ribbon.</param>
    private static void SetRibbon(DependencyObject element, WpfRibbon ribbon) =>
        _ = typeof(RibbonControlService).GetMethod(nameof(SetRibbon), BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [element, ribbon]);

    /// <summary>Raises a key press at an item.</summary>
    /// <param name="item">The item.</param>
    /// <param name="key">The key.</param>
    /// <returns>The event data.</returns>
    private static KeyEventArgs PressKey(RibbonMenuItem item, Key key)
    {
        var e = new KeyEventArgs(key) { RoutedEvent = Keyboard.KeyDownEvent, Source = item };
        item.RaiseEvent(e);
        return e;
    }

    /// <summary>Gives an item its default style and builds the visual tree of its template.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The same item, with its template applied.</returns>
    private static RibbonSplitMenuItem Prepare(RibbonSplitMenuItem item)
    {
        item.UpdateDefaultStyle();
        _ = item.ApplyTemplate();
        return item;
    }

    /// <summary>Finds a part of the template of an item.</summary>
    /// <typeparam name="T">The type of the part.</typeparam>
    /// <param name="item">The item.</param>
    /// <param name="name">The name of the part.</param>
    /// <returns>The part.</returns>
    private static T Find<T>(RibbonSplitMenuItem item, string name)
        where T : FrameworkElement => (T)item.Template!.FindName(name, item)!;

    /// <summary>A command that can never run.</summary>
    private sealed class NeverCommand : ICommand
    {
        /// <inheritdoc/>
        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        /// <inheritdoc/>
        public bool CanExecute(object? parameter) => false;

        /// <inheritdoc/>
        public void Execute(object? parameter)
        {
        }
    }

    /// <summary>A command that counts how often it ran.</summary>
    private sealed class CountingCommand : ICommand
    {
        /// <inheritdoc/>
        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        /// <summary>Gets how often the command ran.</summary>
        public int Count { get; private set; }

        /// <inheritdoc/>
        public bool CanExecute(object? parameter) => true;

        /// <inheritdoc/>
        public void Execute(object? parameter) => Count++;
    }
}

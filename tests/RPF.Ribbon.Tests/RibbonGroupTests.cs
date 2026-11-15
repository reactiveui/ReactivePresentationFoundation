// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Media;
using WpfRibbon = System.Windows.Controls.Ribbon.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the ribbon group: its properties, its default style, its containers and the sizes that are derived for its controls.</summary>
public sealed class RibbonGroupTests
{
    /// <summary>The space the group is laid out in.</summary>
    private const double Available = 600;

    /// <summary>The time in milliseconds before the tooltip of a ribbon control opens.</summary>
    private const int InitialShowDelay = 900;

    /// <summary>The time in milliseconds the tooltip of a ribbon control stays open.</summary>
    private const int ShowDuration = 20_000;

    /// <summary>The number of controls in a group that reduces three controls at a time.</summary>
    private const int Four = 4;

    /// <summary>The number of controls in a group that reduces all its controls at once.</summary>
    private const int Three = 3;

    /// <summary>The number of controls that become smaller together.</summary>
    private const int Pair = 2;

    /// <summary>The name of the internal method that applies the next smaller size of a group.</summary>
    private const string DecreaseGroupSize = "DecreaseGroupSize";

    /// <summary>The name of the internal method that prepares a group the way its tab does.</summary>
    private const string PrepareRibbonGroup = "PrepareRibbonGroup";

    /// <summary>The header of a group.</summary>
    private const string Header = "Clipboard";

    /// <summary>The binding flags of the internal members.</summary>
    private const BindingFlags Internal = BindingFlags.NonPublic | BindingFlags.Instance;

    /// <summary>The padding of a group.</summary>
    private static readonly Thickness GroupPadding = new(3, 0, 3, 0);

    /// <summary>The margin of a group.</summary>
    private static readonly Thickness GroupMargin = new(1);

    /// <summary>Verifies the group shares the properties of the ribbon control service, and has the defaults of WPF.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task HasTheDefaultsOfWpf()
    {
        var group = new RibbonGroup();

        await Assert.That(RibbonGroup.SmallImageSourceProperty).IsSameReferenceAs(RibbonControlService.SmallImageSourceProperty);
        await Assert.That(RibbonGroup.LargeImageSourceProperty).IsSameReferenceAs(RibbonControlService.LargeImageSourceProperty);
        await Assert.That(RibbonGroup.RibbonProperty).IsSameReferenceAs(RibbonControlService.RibbonProperty);
        await Assert.That(RibbonGroup.IsInQuickAccessToolBarProperty).IsSameReferenceAs(RibbonControlService.IsInQuickAccessToolBarProperty);
        await Assert.That(RibbonGroup.QuickAccessToolBarIdProperty).IsSameReferenceAs(RibbonControlService.QuickAccessToolBarIdProperty);
        await Assert.That(RibbonGroup.MouseOverBackgroundProperty).IsSameReferenceAs(RibbonControlService.MouseOverBackgroundProperty);
        await Assert.That(RibbonGroup.MouseOverBorderBrushProperty).IsSameReferenceAs(RibbonControlService.MouseOverBorderBrushProperty);
        await Assert.That(RibbonGroup.KeyTipProperty).IsSameReferenceAs(KeyTipService.KeyTipProperty);
        await Assert.That(RibbonGroup.ToolTipTitleProperty).IsSameReferenceAs(RibbonControlService.ToolTipTitleProperty);
        await Assert.That(group.IsCollapsed).IsFalse();
        await Assert.That(group.IsDropDownOpen).IsFalse();
        await Assert.That(group.IsInQuickAccessToolBar).IsFalse();
        await Assert.That(group.CanAddToQuickAccessToolBarDirectly).IsTrue();
        await Assert.That(group.Focusable).IsFalse();
        await Assert.That(group.GroupSizeDefinitions).IsNotNull();
        await Assert.That(group.GroupSizeDefinitions).IsEmpty();
        await Assert.That(ToolTipService.GetShowOnDisabled(group)).IsTrue();
        await Assert.That(ContextMenuService.GetShowOnDisabled(group)).IsTrue();
        await Assert.That(AutomationProperties.GetIsOffscreenBehavior(group)).IsEqualTo(IsOffscreenBehavior.FromClip);
        await Assert.That(group.Ribbon).IsNull();
    }

    /// <summary>Verifies the properties that forward to the ribbon control service and the key tip round-trip.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ForwardsItsPropertiesToTheService()
    {
        var image = new DrawingImage();
        var group = new RibbonGroup
        {
            SmallImageSource = image,
            LargeImageSource = image,
            ToolTipTitle = "T",
            ToolTipDescription = "D",
            ToolTipImageSource = image,
            ToolTipFooterTitle = "FT",
            ToolTipFooterDescription = "FD",
            ToolTipFooterImageSource = image,
            MouseOverBackground = Brushes.Red,
            MouseOverBorderBrush = Brushes.Blue,
            QuickAccessToolBarId = "id",
            CanAddToQuickAccessToolBarDirectly = false,
            KeyTip = "ZC",
        };

        await Assert.That(RibbonControlService.GetSmallImageSource(group)).IsSameReferenceAs(image);
        await Assert.That(RibbonControlService.GetLargeImageSource(group)).IsSameReferenceAs(image);
        await Assert.That(RibbonControlService.GetToolTipTitle(group)).IsEqualTo("T");
        await Assert.That(RibbonControlService.GetToolTipDescription(group)).IsEqualTo("D");
        await Assert.That(RibbonControlService.GetToolTipFooterTitle(group)).IsEqualTo("FT");
        await Assert.That(RibbonControlService.GetToolTipFooterDescription(group)).IsEqualTo("FD");
        await Assert.That(RibbonControlService.GetMouseOverBackground(group)).IsSameReferenceAs(Brushes.Red);
        await Assert.That(RibbonControlService.GetMouseOverBorderBrush(group)).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(RibbonControlService.GetQuickAccessToolBarId(group)).IsEqualTo("id");
        await Assert.That(RibbonControlService.GetCanAddToQuickAccessToolBarDirectly(group)).IsFalse();
        await Assert.That(KeyTipService.GetKeyTip(group)).IsEqualTo("ZC");
    }

    /// <summary>Verifies the default style builds the template of a group that shows its controls, with its named parts and its brushes.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultStyleBuildsTheTemplateOfTheTheme()
    {
        var ribbon = new WpfRibbon { BorderBrush = Brushes.Green };
        var group = new RibbonGroup { Header = Header };
        _ = group.Items.Add(new RibbonButton { Label = "Paste" });
        SetRibbon(group, ribbon);
        Create(group);
        var border = (Border)group.Template!.FindName("GroupBorder", group)!;
        var hot = (Border)group.Template.FindName("PART_HotBackground", group)!;
        var separator = (Border)group.Template.FindName("SeparatorBorder", group)!;
        var presenter = (ContentPresenter)group.Template.FindName("PART_Header", group)!;
        var itemsPresenter = (ItemsPresenter)group.Template.FindName(nameof(ItemsPresenter), group)!;
        var templateContent = (ContentControl)group.Template.FindName("PART_TemplateContentControl", group)!;
        var panel = FindPanel(itemsPresenter);

        await Assert.That(group.Margin).IsEqualTo(GroupMargin);
        await Assert.That(group.Padding).IsEqualTo(GroupPadding);
        await Assert.That(group.Background).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(group.BorderBrush).IsSameReferenceAs(Brushes.Green);
        await Assert.That(group.MouseOverBorderBrush).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(group.MouseOverBackground).IsTypeOf<LinearGradientBrush>();
        await Assert.That(ToolTipService.GetInitialShowDelay(group)).IsEqualTo(InitialShowDelay);
        await Assert.That(ToolTipService.GetShowDuration(group)).IsEqualTo(ShowDuration);
        await Assert.That(ToolTipService.GetBetweenShowDelay(group)).IsEqualTo(0);
        await Assert.That(VisualTreeHelper.GetChild(group, 0)).IsSameReferenceAs(border);
        await Assert.That(hot.Opacity).IsEqualTo(0);
        await Assert.That(hot.Background).IsSameReferenceAs(group.MouseOverBackground);
        await Assert.That(separator.Background).IsSameReferenceAs(Brushes.Green);
        await Assert.That(separator.Width).IsEqualTo(1);
        await Assert.That(presenter.Content).IsEqualTo(Header);
        await Assert.That(templateContent.Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(panel).IsNotNull();
        await Assert.That(InternalProperty(group, nameof(ItemsPresenter))).IsSameReferenceAs(itemsPresenter);
        await Assert.That(InternalProperty(group, "HeaderContentPresenter")).IsSameReferenceAs(presenter);
        await Assert.That(InternalProperty(group, "CollapsedDropDownButton")).IsNull();
    }

    /// <summary>Verifies a ribbon control is its own container, and any other item is wrapped in a new ribbon control.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task GeneratesRibbonControlsAsContainers()
    {
        var own = new RibbonControl();
        var button = new RibbonButton();
        var group = new RibbonGroup();
        _ = group.Items.Add(own);
        _ = group.Items.Add(button);
        Create(group);

        var first = group.ItemContainerGenerator.ContainerFromIndex(0);
        var second = group.ItemContainerGenerator.ContainerFromIndex(1);

        await Assert.That(first).IsSameReferenceAs(own);
        await Assert.That(second).IsTypeOf<RibbonControl>();
        await Assert.That(second).IsNotSameReferenceAs(button);
        await Assert.That(group.ItemContainerGenerator.ItemFromContainer(second!)).IsSameReferenceAs(button);
    }

    /// <summary>Verifies the group derives sizes for four controls: large, a size that makes three of them small, one without labels, and collapsed.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DerivesSizesForFourControls()
    {
        var group = CreatePrepared(Four);

        var sizes = group.GroupSizeDefinitions;
        var count = sizes.Count;
        var large = Describe(sizes[0]);
        var medium = Describe(sizes[1]);
        var small = Describe(sizes[Pair]);
        var collapsed = sizes[Three].IsCollapsed;
        var frozen = sizes.IsFrozen;

        await Assert.That(count).IsEqualTo(Four);
        await Assert.That(large).IsEqualTo("L+ L+ L+ L+");
        await Assert.That(medium).IsEqualTo("L+ S+ S+ S+");
        await Assert.That(small).IsEqualTo("L+ S- S- S-");
        await Assert.That(collapsed).IsTrue();
        await Assert.That(frozen).IsTrue();
    }

    /// <summary>Verifies the group derives sizes for one, two and three controls.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DerivesSizesForFewerControls()
    {
        var one = CreatePrepared(1).GroupSizeDefinitions;
        var two = CreatePrepared(Pair).GroupSizeDefinitions;
        var three = CreatePrepared(Three).GroupSizeDefinitions;
        var summary = (one.Count, two.Count, three.Count, Describe(two[1]), Describe(three[1]), two[Pair].IsCollapsed, three[Pair].IsCollapsed, one[1].IsCollapsed);

        await Assert.That(summary).IsEqualTo((Pair, Three, Three, "S+ S+", "S+ S+ S+", true, true, true));
    }

    /// <summary>Verifies a group without items has no derived sizes, and an assigned collection is kept.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task KeepsAnAssignedCollectionOfSizes()
    {
        var empty = new RibbonGroup();
        Create(empty);
        var assigned = new RibbonGroupSizeDefinitionBaseCollection { new RibbonGroupSizeDefinition(), new RibbonGroupSizeDefinition { IsCollapsed = true } };
        var group = CreatePrepared(Three);

        group.GroupSizeDefinitions = assigned;
        group.CoerceValue(RibbonGroup.GroupSizeDefinitionsProperty);

        await Assert.That(empty.GroupSizeDefinitions).IsEmpty();
        await Assert.That(group.GroupSizeDefinitions).IsSameReferenceAs(assigned);
    }

    /// <summary>Verifies the group applies the sizes of the first size to its containers, and the collapsed size makes the group collapsed with its own template.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task AppliesTheSizesToTheContainers()
    {
        var group = CreatePrepared(Three);
        var sizeOfFirst = Describe(group.ItemContainerGenerator.ContainerFromIndex(0));

        var decreased = new List<(bool Result, string Sizes, bool Collapsed)>();
        for (var i = 0; i < Three; i++)
        {
            var result = (bool)Invoke(group, DecreaseGroupSize)!;
            decreased.Add((result, Describe(group.ItemContainerGenerator.ContainerFromIndex(0)), group.IsCollapsed));
        }

        Create(group);
        var button = group.Template!.FindName("PART_ToggleButton", group);
        var increased = (bool)Invoke(group, "IncreaseGroupSize", true)!;
        var increasedFlag = group.IsCollapsed;

        await Assert.That(sizeOfFirst).IsEqualTo("L+");
        await Assert.That(decreased[0]).IsEqualTo((true, "S+", false));
        await Assert.That(decreased[1].Result).IsTrue();
        await Assert.That(decreased[1].Collapsed).IsTrue();
        await Assert.That(decreased[Pair].Result).IsFalse();
        await Assert.That(button).IsTypeOf<RibbonToggleButton>();
        await Assert.That(increased).IsTrue();
        await Assert.That(increasedFlag).IsFalse();
    }

    /// <summary>Verifies a group in the quick access toolbar is collapsed.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task AGroupInTheQuickAccessToolBarIsCollapsed()
    {
        var group = new RibbonGroup { Header = Header, SmallImageSource = new DrawingImage() };
        _ = group.Items.Add(new RibbonButton());
        Create(group);

        SetQuickAccessToolBar(group);
        Create(group);
        var toggle = (RibbonToggleButton)group.Template!.FindName("PART_ToggleButton", group)!;

        await Assert.That(group.IsInQuickAccessToolBar).IsTrue();
        await Assert.That(group.IsCollapsed).IsTrue();
        await Assert.That(toggle.Content).IsEqualTo(Header);
        await Assert.That(toggle.SmallImageSource).IsSameReferenceAs(group.SmallImageSource);
    }

    /// <summary>Verifies the key tips of the controls of the group, and of a control group in it that is no scope, are listed as siblings of the group.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ListsTheKeyTipsOfItsControlsAsSiblings()
    {
        var withTip = new RibbonButton { KeyTip = "V" };
        var withoutTip = new RibbonButton();
        var controlGroup = new RibbonControlGroup();
        var inner = new RibbonButton { KeyTip = "X" };
        _ = controlGroup.Items.Add(inner);
        var group = new RibbonGroup();
        _ = group.Items.Add(withTip);
        _ = group.Items.Add(withoutTip);
        _ = group.Items.Add(controlGroup);
        var siblings = KeyTipSiblings(group);

        SetQuickAccessToolBar(group);
        var inQuickAccessToolBar = KeyTipSiblings(group);

        await Assert.That(siblings.Count).IsEqualTo(Pair);
        await Assert.That(siblings[0]).IsSameReferenceAs(withTip);
        await Assert.That(siblings[1]).IsSameReferenceAs(inner);
        await Assert.That(inQuickAccessToolBar).IsEmpty();
    }

    /// <summary>Verifies the panel of a group reports the group as the element the star layout measures.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ThePanelOfAGroupReportsTheGroupAsItsTarget()
    {
        var group = new RibbonGroup();
        _ = group.Items.Add(new RibbonButton());
        Create(group);
        var itemsPresenter = (ItemsPresenter)group.Template!.FindName(nameof(ItemsPresenter), group)!;
        var panel = FindPanel(itemsPresenter)!;

        await Assert.That(panel.TargetElement).IsSameReferenceAs(group);
    }

    /// <summary>Verifies the sizes of a group that are given by the application are applied to the containers.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task AppliesTheSizesOfTheApplication()
    {
        var small = new RibbonControlSizeDefinition { ImageSize = RibbonImageSize.Small, IsLabelVisible = false };
        var large = new RibbonControlSizeDefinition();
        var group = new RibbonGroup
        {
            GroupSizeDefinitions = [new RibbonGroupSizeDefinition { ControlSizeDefinitions = { large, small } }, new RibbonGroupSizeDefinition { IsCollapsed = true }],
        };
        _ = group.Items.Add(new RibbonButton());
        _ = group.Items.Add(new RibbonButton());
        _ = group.Items.Add(new RibbonButton());
        Create(group);
        _ = Invoke(group, PrepareRibbonGroup);
        KeyTipScene.Pump();

        var first = Describe(group.ItemContainerGenerator.ContainerFromIndex(0));
        var second = Describe(group.ItemContainerGenerator.ContainerFromIndex(1));
        var third = RibbonControlService.GetControlSizeDefinition(group.ItemContainerGenerator.ContainerFromIndex(Pair)!);
        var canShrink = (bool)Invoke(group, DecreaseGroupSize)!;
        var cannotShrink = (bool)Invoke(group, DecreaseGroupSize)!;

        await Assert.That(first).IsEqualTo("L+");
        await Assert.That(second).IsEqualTo("S-");
        await Assert.That(third).IsNotSameReferenceAs(small);
        await Assert.That(third).IsNotSameReferenceAs(large);
        await Assert.That(canShrink).IsTrue();
        await Assert.That(cannotShrink).IsFalse();
        await Assert.That(group.IsCollapsed).IsTrue();
    }

    /// <summary>Verifies a template size definition shows its template in place of the controls of the group.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ATemplateSizeDefinitionReplacesTheControls()
    {
        DataTemplate template = new() { Factory = static _ => new TextBlock { Text = Header } };
        var group = new RibbonGroup { GroupSizeDefinitions = [new RibbonGroupTemplateSizeDefinition { ContentTemplate = template }] };
        _ = group.Items.Add(new RibbonButton());
        Create(group);
        _ = Invoke(group, PrepareRibbonGroup);
        KeyTipScene.Pump();

        var itemsPresenter = (ItemsPresenter)group.Template!.FindName(nameof(ItemsPresenter), group)!;
        var content = (ContentControl)group.Template.FindName("PART_TemplateContentControl", group)!;

        await Assert.That(itemsPresenter.Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(content.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(content.ContentTemplate).IsSameReferenceAs(template);
    }

    /// <summary>Creates a group with buttons, which have a large image and a label, and has its sizes derived and applied.</summary>
    /// <param name="count">The number of buttons.</param>
    /// <returns>The group.</returns>
    private static RibbonGroup CreatePrepared(int count)
    {
        var group = new RibbonGroup { Header = Header };
        for (var i = 0; i < count; i++)
        {
            _ = group.Items.Add(new RibbonButton { Label = "Button", LargeImageSource = new DrawingImage() });
        }

        Create(group);
        _ = Invoke(group, PrepareRibbonGroup);
        KeyTipScene.Pump();
        Create(group);
        KeyTipScene.Pump();
        return group;
    }

    /// <summary>Activates the default style of a group, applies its template and lays it out.</summary>
    /// <param name="group">The group.</param>
    private static void Create(RibbonGroup group)
    {
        group.UpdateDefaultStyle();
        _ = group.ApplyTemplate();
        group.Measure(new(Available, Available));
        group.Arrange(new(0, 0, Available, Available));
    }

    /// <summary>Reads an internal property of a group.</summary>
    /// <param name="group">The group.</param>
    /// <param name="name">The name of the property.</param>
    /// <returns>The value.</returns>
    private static object? InternalProperty(RibbonGroup group, string name) => typeof(RibbonGroup).GetProperty(name, Internal)!.GetValue(group);

    /// <summary>Calls an internal method of a group.</summary>
    /// <param name="group">The group.</param>
    /// <param name="name">The name of the method.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The result of the method.</returns>
    private static object? Invoke(RibbonGroup group, string name, params object[] arguments) => typeof(RibbonGroup).GetMethod(name, Internal)!.Invoke(group, arguments);

    /// <summary>Gives an element the ribbon, which is set by the ribbon that contains it.</summary>
    /// <param name="element">The element.</param>
    /// <param name="ribbon">The ribbon.</param>
    private static void SetRibbon(DependencyObject element, WpfRibbon ribbon) =>
        _ = typeof(RibbonControlService).GetMethod(nameof(SetRibbon), BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [element, ribbon]);

    /// <summary>Puts a group in the quick access toolbar.</summary>
    /// <param name="group">The group.</param>
    private static void SetQuickAccessToolBar(RibbonGroup group) =>
        _ = typeof(RibbonControlService).GetMethod("SetIsInQuickAccessToolBar", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [group, true]);

    /// <summary>Gets the elements that show their key tips together with those of a group.</summary>
    /// <param name="group">The group.</param>
    /// <returns>The elements.</returns>
    private static List<DependencyObject> KeyTipSiblings(RibbonGroup group)
    {
        var elements = (IEnumerable<DependencyObject>)typeof(KeyTipService).GetMethod("GetCustomSiblingKeyTipElements", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [group])!;
        return [.. elements];
    }

    /// <summary>Finds the panel that holds the controls of a group.</summary>
    /// <param name="itemsPresenter">The items presenter of the group.</param>
    /// <returns>The panel, or null.</returns>
    private static RibbonGroupItemsPanel? FindPanel(ItemsPresenter itemsPresenter) =>
        VisualTreeHelper.GetChildrenCount(itemsPresenter) > 0 ? VisualTreeHelper.GetChild(itemsPresenter, 0) as RibbonGroupItemsPanel : null;

    /// <summary>Describes a size of a group as the sizes of its controls: L, S or - for the image, + when the label shows.</summary>
    /// <param name="definition">The size of the group.</param>
    /// <returns>The description.</returns>
    private static string Describe(RibbonGroupSizeDefinitionBase definition)
    {
        List<string> parts = [];
        foreach (var control in ((RibbonGroupSizeDefinition)definition).ControlSizeDefinitions)
        {
            parts.Add(Describe(control));
        }

        return string.Join(' ', parts);
    }

    /// <summary>Describes the size of a container.</summary>
    /// <param name="container">The container.</param>
    /// <returns>The description.</returns>
    private static string Describe(DependencyObject? container) => Describe(RibbonControlService.GetControlSizeDefinition(container!));

    /// <summary>Describes the size of a control: L, S or - for the image, + when the label shows.</summary>
    /// <param name="control">The size.</param>
    /// <returns>The description.</returns>
    private static string Describe(RibbonControlSizeDefinition control)
    {
        var image = control.ImageSize switch { RibbonImageSize.Large => "L", RibbonImageSize.Small => "S", _ => "-" };
        return control.IsLabelVisible ? $"{image}+" : $"{image}-";
    }
}

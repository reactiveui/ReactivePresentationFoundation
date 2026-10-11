// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using WpfRibbon = System.Windows.Controls.Ribbon.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the copies of controls the ribbon makes when a control is added to the quick access toolbar.</summary>
public sealed class RibbonQuickAccessToolBarCloneTests
{
    /// <summary>A label.</summary>
    private const string Label = "Paste";

    /// <summary>A key tip.</summary>
    private const string KeyTip = "V";

    /// <summary>An identifier in the toolbar.</summary>
    private const string Identifier = "PasteId";

    /// <summary>A width.</summary>
    private const double Width = 77;

    /// <summary>The number of items of the menus of the tests.</summary>
    private const int Two = 2;

    /// <summary>Verifies the copy of a button has the type of the button and the properties that were set on it, but no key tip, as the toolbar generates its own.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ButtonIsCopiedWithItsProperties()
    {
        var command = new RoutedCommand("Paste", typeof(RibbonQuickAccessToolBarCloneTests));
        var original = new RibbonButton
        {
            Label = Label,
            KeyTip = KeyTip,
            Width = Width,
            Command = command,
            CommandParameter = Identifier,
            Background = Brushes.Red,
            ToolTipTitle = Label,
        };
        RibbonControlService.SetQuickAccessToolBarId(original, Identifier);

        var clone = (RibbonButton)CreateClone(original, false);

        await Assert.That(clone).IsNotSameReferenceAs(original);
        await Assert.That(clone.Label).IsEqualTo(Label);
        await Assert.That(clone.Width).IsEqualTo(Width);
        await Assert.That(clone.Command).IsSameReferenceAs(command);
        await Assert.That(clone.CommandParameter).IsEqualTo(Identifier);
        await Assert.That(clone.Background).IsSameReferenceAs(Brushes.Red);
        await Assert.That(clone.ToolTipTitle).IsEqualTo(Label);
        await Assert.That(RibbonControlService.GetQuickAccessToolBarId(clone)).IsEqualTo(Identifier);
        await Assert.That(clone.KeyTip).IsNull();
    }

    /// <summary>Verifies a property that is bound, or refers to a dynamic resource, is bound or refers again in the copy.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task BindingsAndResourceReferencesAreCopied()
    {
        var source = new RibbonButton { Label = Label };
        var original = new RibbonButton();
        _ = BindingOperations.SetBinding(original, RibbonControlService.LabelProperty, new Binding { Source = source, Path = new(RibbonControlService.LabelProperty) });
        original.SetResourceReference(Control.ForegroundProperty, "Brush");
        var resources = new ResourceDictionary { ["Brush"] = Brushes.Green };

        var clone = (RibbonButton)CreateClone(original, false);
        clone.Resources = resources;

        await Assert.That(BindingOperations.GetBinding(clone, RibbonControlService.LabelProperty)).IsNotNull();
        await Assert.That(clone.Label).IsEqualTo(Label);
        await Assert.That(clone.ReadLocalValue(Control.ForegroundProperty)).IsAssignableTo<Expression>();
        await Assert.That(clone.Foreground).IsSameReferenceAs(Brushes.Green);
    }

    /// <summary>Verifies the state of toggle controls, the text of a text box and the content of a content control are copied.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task StateAndContentAreCopied()
    {
        var toggle = new RibbonToggleButton { IsChecked = true, Label = Label };
        var check = new RibbonCheckBox { IsChecked = true };
        var text = new RibbonTextBox { Text = Label };
        var radio = new RibbonRadioButton { IsChecked = true, Content = Label };

        var toggleClone = (RibbonToggleButton)CreateClone(toggle, false);
        var checkClone = (RibbonCheckBox)CreateClone(check, false);
        var textClone = (RibbonTextBox)CreateClone(text, false);
        var radioClone = (RibbonRadioButton)CreateClone(radio, false);

        await Assert.That(toggleClone.IsChecked).IsTrue();
        await Assert.That(toggleClone.Label).IsEqualTo(Label);
        await Assert.That(checkClone.IsChecked).IsTrue();
        await Assert.That(textClone.Text).IsEqualTo(Label);
        await Assert.That(radioClone.IsChecked).IsTrue();
        await Assert.That(radioClone.Content).IsEqualTo(Label);
    }

    /// <summary>Verifies the items of a group, a control group and the other items controls are copied, each as a copy.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ItemsAreCopied()
    {
        var group = new RibbonGroup { Header = Label };
        var first = new RibbonButton { Label = Label };
        _ = group.Items.Add(first);
        _ = group.Items.Add(new RibbonCheckBox());
        var controlGroup = new RibbonControlGroup();
        _ = controlGroup.Items.Add(new RibbonButton());

        var clone = (RibbonGroup)CreateClone(group, false);
        var controlGroupClone = (RibbonControlGroup)CreateClone(controlGroup, false);

        await Assert.That(clone.Header).IsEqualTo(Label);
        await Assert.That(clone.Items.Count).IsEqualTo(Two);
        await Assert.That(clone.Items[0]).IsTypeOf<RibbonButton>();
        await Assert.That(clone.Items[0]).IsNotSameReferenceAs(first);
        await Assert.That(((RibbonButton)clone.Items[0]!).Label).IsEqualTo(Label);
        await Assert.That(clone.Items[1]).IsTypeOf<RibbonCheckBox>();
        await Assert.That(controlGroupClone.Items.Count).IsEqualTo(1);
    }

    /// <summary>Verifies a gallery is copied as a gallery, and with transformations is held by a menu button, because a gallery cannot be in the toolbar directly.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task GalleryIsWrappedInAMenuButtonWhenTransformed()
    {
        var gallery = new RibbonGallery { MinColumnCount = Two };

        RibbonControlService.SetLabel(gallery, Label);
        var plain = CreateClone(gallery, false);
        var wrapped = CreateClone(gallery, true);
        var button = (RibbonMenuButton)wrapped;
        var inner = (RibbonGallery)button.Items[0]!;

        await Assert.That(plain).IsTypeOf<RibbonGallery>();
        await Assert.That(((RibbonGallery)plain).MinColumnCount).IsEqualTo(Two);
        await Assert.That(button.Items.Count).IsEqualTo(1);
        await Assert.That(inner.MinColumnCount).IsEqualTo(Two);
        await Assert.That(RibbonControlService.GetLabel(button)).IsEqualTo(Label);
    }

    /// <summary>Verifies menu items become the matching controls: a check box, a button or a menu button, and for a split menu item a toggle button, a button or a split button.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MenuItemsBecomeTheMatchingControls()
    {
        var plain = new RibbonMenuItem { Header = Label };
        var checkable = new RibbonMenuItem { Header = Label, IsCheckable = true, IsChecked = true };
        var withItems = new RibbonMenuItem { Header = Label };
        _ = withItems.Items.Add(new RibbonMenuItem { Header = Label });
        var split = new RibbonSplitMenuItem { Header = Label };
        var checkableSplit = new RibbonSplitMenuItem { Header = Label, IsCheckable = true };
        var splitWithItems = new RibbonSplitMenuItem { Header = Label };
        _ = splitWithItems.Items.Add(new RibbonMenuItem { Header = Label });

        var plainClone = CreateClone(plain, true);
        var checkableClone = CreateClone(checkable, true);
        var withItemsClone = CreateClone(withItems, true);
        var splitClone = CreateClone(split, true);
        var checkableSplitClone = CreateClone(checkableSplit, true);
        var splitWithItemsClone = CreateClone(splitWithItems, true);
        var untransformed = CreateClone(plain, false);

        await Assert.That(plainClone).IsTypeOf<RibbonButton>();
        await Assert.That(RibbonControlService.GetLabel((DependencyObject)plainClone)).IsEqualTo(Label);
        await Assert.That(checkableClone).IsTypeOf<RibbonCheckBox>();
        await Assert.That(((RibbonCheckBox)checkableClone).IsChecked).IsTrue();
        await Assert.That(withItemsClone).IsTypeOf<RibbonMenuButton>();
        await Assert.That(((RibbonMenuButton)withItemsClone).Items.Count).IsEqualTo(1);
        await Assert.That(splitClone).IsTypeOf<RibbonButton>();
        await Assert.That(checkableSplitClone).IsTypeOf<RibbonToggleButton>();
        await Assert.That(splitWithItemsClone).IsTypeOf<RibbonSplitButton>();
        await Assert.That(untransformed).IsTypeOf<RibbonMenuItem>();
    }

    /// <summary>Verifies a part of a template is copied with the properties of the control it is a part of.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PartOfATemplateTakesThePropertiesOfItsControl()
    {
        var button = new RibbonButton
        {
            Background = Brushes.Red,
            Template = new(typeof(RibbonButton)) { Factory = static _ => new RibbonToggleButton() },
        };
        _ = button.ApplyTemplate();
        var part = (RibbonToggleButton)VisualTreeHelper.GetChild(button, 0);

        var clone = (RibbonToggleButton)CreateClone(part, false);

        await Assert.That(part.TemplatedParent).IsSameReferenceAs(button);
        await Assert.That(clone.Background).IsSameReferenceAs(Brushes.Red);
    }

    /// <summary>Verifies values that are no elements are shared, except a freezable that cannot be frozen, which is copied.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ValuesAreSharedUnlessTheyCannotBeFrozen()
    {
        const string text = "text";
        var brush = Brushes.Red;
        var animated = new SolidColorBrush(Colors.Blue);
        animated.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(Colors.Red, TimeSpan.FromSeconds(1)));

        var sharedText = CreateClone(text, false);
        var sharedBrush = CreateClone(brush, false);
        var copiedBrush = CreateClone(animated, false);

        await Assert.That(sharedText).IsSameReferenceAs(text);
        await Assert.That(sharedBrush).IsSameReferenceAs(brush);
        await Assert.That(copiedBrush).IsNotSameReferenceAs(animated);
        await Assert.That(copiedBrush).IsTypeOf<SolidColorBrush>();
    }

    /// <summary>Verifies the helper finds out whether the toolbar of the ribbon of an element holds a control with the identifier of the element.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ExistsInToolBarComparesTheIdentifiers()
    {
        var qat = new RibbonQuickAccessToolBar();
        var inToolBar = new RibbonButton();
        RibbonControlService.SetQuickAccessToolBarId(inToolBar, Identifier);
        _ = qat.Items.Add(inToolBar);
        var ribbon = new WpfRibbon { QuickAccessToolBar = qat };
        var original = new RibbonButton();
        RibbonControlService.SetQuickAccessToolBarId(original, Identifier);
        var other = new RibbonButton();
        RibbonControlService.SetQuickAccessToolBarId(other, Label);
        var withoutIdentifier = new RibbonButton();
        var outsideRibbon = new RibbonButton();
        RibbonControlService.SetQuickAccessToolBarId(outsideRibbon, Identifier);
        RibbonQuickAccessToolBarScene.SetRibbon(original, ribbon);
        RibbonQuickAccessToolBarScene.SetRibbon(other, ribbon);
        RibbonQuickAccessToolBarScene.SetRibbon(withoutIdentifier, ribbon);

        await Assert.That(ExistsInToolBar(original)).IsTrue();
        await Assert.That(ExistsInToolBar(other)).IsFalse();
        await Assert.That(ExistsInToolBar(withoutIdentifier)).IsFalse();
        await Assert.That(ExistsInToolBar(outsideRibbon)).IsFalse();
    }

    /// <summary>Copies a value with the helper of the ribbon.</summary>
    /// <param name="original">The value.</param>
    /// <param name="allowTransformations">Whether menu items and galleries may turn into other controls.</param>
    /// <returns>The copy.</returns>
    private static object CreateClone(object original, bool allowTransformations) =>
        Helper().GetMethod(nameof(CreateClone), BindingFlags.NonPublic | BindingFlags.Static, [typeof(object), typeof(bool)])!.Invoke(null, [original, allowTransformations])!;

    /// <summary>Asks the helper of the ribbon whether the toolbar holds a control with the identifier of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>Whether the toolbar holds the control.</returns>
    private static bool ExistsInToolBar(DependencyObject element) =>
        (bool)Helper().GetMethod("ExistsInQAT", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [element])!;

    /// <summary>Gets the internal helper type of the ribbon.</summary>
    /// <returns>The type.</returns>
    private static Type Helper() => typeof(RibbonQuickAccessToolBar).Assembly.GetType("System.Windows.Controls.Ribbon.RibbonHelper")!;
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the combo box of the ribbon: its properties, its template and its selection box.</summary>
public sealed class RibbonComboBoxTests
{
    /// <summary>The width of the selection box in the default style.</summary>
    private const double DefaultSelectionBoxWidth = 80;

    /// <summary>The name of the part that shows the selection of a combo box that is not editable.</summary>
    private const string ContentHostName = "PART_ContentHost";

    /// <summary>The name of the part that is the text box of an editable combo box.</summary>
    private const string TextBoxName = "PART_EditableTextBox";

    /// <summary>The name of the part that is the toggle button.</summary>
    private const string ToggleName = "PART_ToggleButton";

    /// <summary>The name of the border around the combo box.</summary>
    private const string MainBorderName = "MainBorder";

    /// <summary>The name of the border around the box.</summary>
    private const string BoxName = "Border";

    /// <summary>The name of the image.</summary>
    private const string ImageName = "Image";

    /// <summary>The name of the label.</summary>
    private const string TwoLineTextName = "TwoLineText";

    /// <summary>The name of the panel of the label.</summary>
    private const string LabelPanelName = "TwoLineTextPanel";

    /// <summary>The name of the rectangle that shows the keyboard focus.</summary>
    private const string FocusVisualName = "FocusVisual";

    /// <summary>The height of a combo box with a large image.</summary>
    private const double LargeHeight = 66;

    /// <summary>The height of a combo box with a small image.</summary>
    private const double SmallHeight = 22;

    /// <summary>The side of the large image.</summary>
    private const double LargeImageSide = 32;

    /// <summary>The side of the small image.</summary>
    private const double SmallImageSide = 16;

    /// <summary>The opacity of the image of a disabled combo box.</summary>
    private const double DisabledOpacity = 0.5;

    /// <summary>The width of the element that is an item.</summary>
    private const double ElementWidth = 30;

    /// <summary>The height of the element that is an item.</summary>
    private const double ElementHeight = 12;

    /// <summary>A number that is the content of an item.</summary>
    private const int Number = 42;

    /// <summary>The label.</summary>
    private const string Label = "Font";

    /// <summary>The first text.</summary>
    private const string Alpha = "Alpha";

    /// <summary>The second text.</summary>
    private const string Beta = "Beta";

    /// <summary>The third text.</summary>
    private const string Gamma = "Gamma";

    /// <summary>The padding in the default style.</summary>
    private static readonly Thickness DefaultPadding = new(2, 1, 2, 1);

    /// <summary>The border of the default style.</summary>
    private static readonly Thickness DefaultBorder = new(1);

    /// <summary>The border of a combo box in a control group.</summary>
    private static readonly Thickness GroupBorder = new(0, 0, 1, 0);

    /// <summary>The margin of the picture of the sizes of the image.</summary>
    private static readonly Color DisabledBackground = Color.FromArgb(0x90, 0xDE, 0xDE, 0xDE);

    /// <summary>The color of the border of the box of a disabled combo box.</summary>
    private static readonly Color DisabledBorder = Color.FromArgb(0x90, 0xB1, 0xBB, 0xC6);

    /// <summary>Verifies the defaults of the properties.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PropertiesHaveTheirDefaults()
    {
        var comboBox = new RibbonComboBox();

        var state = (comboBox.IsEditable, comboBox.IsReadOnly, comboBox.StaysOpenOnEdit, comboBox.Text, comboBox.IsTextSearchEnabled);
        var item = comboBox.SelectionBoxItem;
        var template = comboBox.SelectionBoxItemTemplate;
        var selector = comboBox.SelectionBoxItemTemplateSelector;
        var format = comboBox.SelectionBoxItemStringFormat;
        var cues = comboBox.ShowKeyboardCues;

        await Assert.That(state).IsEqualTo((false, false, false, string.Empty, true));
        await Assert.That(RibbonComboBox.SelectionBoxWidthProperty.GetMetadata(typeof(RibbonComboBox)).DefaultValue).IsEqualTo(0.0);
        await Assert.That(item).IsEqualTo(string.Empty);
        await Assert.That(template).IsNull();
        await Assert.That(selector).IsNull();
        await Assert.That(format).IsNull();
        await Assert.That(cues).IsFalse();
    }

    /// <summary>Verifies the properties of the combo box are those of the combo box and the text box of the framework, and read only where WPF has them so.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PropertiesAreOwnedByTheFrameworkProperties()
    {
        var text = RibbonComboBox.TextProperty == ComboBox.TextProperty;
        var editable = RibbonComboBox.IsEditableProperty == ComboBox.IsEditableProperty;
        var readOnly = RibbonComboBox.IsReadOnlyProperty == TextBox.IsReadOnlyProperty;
        var staysOpen = RibbonComboBox.StaysOpenOnEditProperty == ComboBox.StaysOpenOnEditProperty;
        var item = RibbonComboBox.SelectionBoxItemProperty.ReadOnly;
        var template = RibbonComboBox.SelectionBoxItemTemplateProperty.ReadOnly;
        var selector = RibbonComboBox.SelectionBoxItemTemplateSelectorProperty.ReadOnly;
        var format = RibbonComboBox.SelectionBoxItemStringFormatProperty.ReadOnly;
        var width = RibbonComboBox.SelectionBoxWidthProperty.ReadOnly;

        await Assert.That(text).IsTrue();
        await Assert.That(editable).IsTrue();
        await Assert.That(readOnly).IsTrue();
        await Assert.That(staysOpen).IsTrue();
        await Assert.That(item).IsTrue();
        await Assert.That(template).IsTrue();
        await Assert.That(selector).IsTrue();
        await Assert.That(format).IsTrue();
        await Assert.That(width).IsFalse();
    }

    /// <summary>Verifies the properties that can be set keep what they are set to, and the text binds two ways by default.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PropertiesKeepTheirValues()
    {
        var comboBox = new RibbonComboBox { IsEditable = true, IsReadOnly = true, StaysOpenOnEdit = true, Text = Label, SelectionBoxWidth = DefaultSelectionBoxWidth };
        var metadata = (FrameworkPropertyMetadata)RibbonComboBox.TextProperty.GetMetadata(typeof(RibbonComboBox));

        var state = (comboBox.IsEditable, comboBox.IsReadOnly, comboBox.StaysOpenOnEdit, comboBox.Text, comboBox.SelectionBoxWidth);
        var twoWay = metadata.BindsTwoWayByDefault;

        await Assert.That(state).IsEqualTo((true, true, true, Label, DefaultSelectionBoxWidth));
        await Assert.That(twoWay).IsTrue();
    }

    /// <summary>Verifies the default style gives the combo box the width of the selection box, the padding and the alignments.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultStyleSetsTheProperties()
    {
        var comboBox = RibbonComboBoxScene.Prepare(new());

        var state = (comboBox.SelectionBoxWidth, comboBox.HorizontalContentAlignment, comboBox.VerticalContentAlignment, comboBox.AllowDrop);
        var padding = comboBox.Padding;
        var border = comboBox.BorderThickness;
        var focusVisualStyle = comboBox.FocusVisualStyle;
        var qat = comboBox.QuickAccessToolBarControlSizeDefinition;

        await Assert.That(state).IsEqualTo((DefaultSelectionBoxWidth, HorizontalAlignment.Center, VerticalAlignment.Center, true));
        await Assert.That(padding).IsEqualTo(DefaultPadding);
        await Assert.That(border).IsEqualTo(DefaultBorder);
        await Assert.That(focusVisualStyle).IsNull();
        await Assert.That(qat.ImageSize).IsEqualTo(RibbonImageSize.Small);
        await Assert.That(qat.IsLabelVisible).IsFalse();
    }

    /// <summary>Verifies a combo box that is not editable shows its selection in a content host and has a toggle button and a popup, and no text box.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TemplateOfAComboBoxThatIsNotEditable()
    {
        var comboBox = RibbonComboBoxScene.Prepare(RibbonComboBoxScene.Create(false, ["One", "Two"]));

        var host = comboBox.Template!.FindName(ContentHostName, comboBox);
        var textBox = comboBox.Template.FindName(TextBoxName, comboBox);
        var toggle = comboBox.Template.FindName(ToggleName, comboBox);
        var popup = comboBox.Template.FindName("PART_Popup", comboBox);
        var site = RibbonComboBoxScene.TextBox(comboBox);

        await Assert.That(host).IsTypeOf<ContentPresenter>();
        await Assert.That(textBox).IsNull();
        await Assert.That(toggle).IsTypeOf<RibbonToggleButton>();
        await Assert.That(popup).IsTypeOf<Popup>();
        await Assert.That(site).IsNull();
    }

    /// <summary>Verifies an editable combo box has a text box where the other has the selection, and switches the template when it changes.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TemplateOfAnEditableComboBox()
    {
        var comboBox = RibbonComboBoxScene.Prepare(RibbonComboBoxScene.Create(true, ["One", "Two"]));
        var first = comboBox.Template;
        var textBox = comboBox.Template!.FindName(TextBoxName, comboBox);
        var host = comboBox.Template.FindName(ContentHostName, comboBox);
        var site = RibbonComboBoxScene.TextBox(comboBox);

        comboBox.IsEditable = false;
        _ = comboBox.ApplyTemplate();
        var switched = !ReferenceEquals(first, comboBox.Template);
        var siteAfter = RibbonComboBoxScene.TextBox(comboBox);
        var hostAfter = comboBox.Template!.FindName(ContentHostName, comboBox);

        await Assert.That(textBox).IsTypeOf<TextBox>();
        await Assert.That(host).IsNull();
        await Assert.That(site).IsSameReferenceAs(textBox);
        await Assert.That(switched).IsTrue();
        await Assert.That(siteAfter).IsNull();
        await Assert.That(hostAfter).IsTypeOf<ContentPresenter>();
    }

    /// <summary>Verifies the text box of an editable combo box is read only when the combo box is, and takes the width of the selection box and the padding as margin.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TextBoxFollowsTheComboBox()
    {
        var comboBox = RibbonComboBoxScene.Prepare(RibbonComboBoxScene.Create(true, ["One"]));
        var textBox = RibbonComboBoxScene.TextBox(comboBox)!;
        var before = (textBox.IsReadOnly, textBox.Width);
        var margin = textBox.Margin;

        comboBox.IsReadOnly = true;
        comboBox.SelectionBoxWidth = DefaultSelectionBoxWidth;
        var after = (textBox.IsReadOnly, textBox.Width);

        await Assert.That(before).IsEqualTo((false, RibbonComboBoxScene.SelectionWidth));
        await Assert.That(margin).IsEqualTo(comboBox.Padding);
        await Assert.That(after).IsEqualTo((true, DefaultSelectionBoxWidth));
    }

    /// <summary>Verifies the combo box finds the first gallery of its items once the template is applied, and none without a gallery.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FindsTheFirstGallery()
    {
        var comboBox = RibbonComboBoxScene.Prepare(RibbonComboBoxScene.Create(false, ["One"]));
        _ = comboBox.Items.Add(new RibbonGallery());
        _ = comboBox.ApplyTemplate();
        var plain = RibbonComboBoxScene.Prepare(new());
        _ = plain.Items.Add(new RibbonMenuItem());

        var gallery = RibbonComboBoxScene.FirstGallery(comboBox);
        var none = RibbonComboBoxScene.FirstGallery(plain);

        await Assert.That(gallery).IsSameReferenceAs(comboBox.Items[0]);
        await Assert.That(none).IsNull();
    }

    /// <summary>Verifies the items of the first gallery do not take the focus, and the combo box lets them take it again when the gallery is removed.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ItemsOfTheFirstGalleryDoNotAcquireFocus()
    {
        var comboBox = RibbonComboBoxScene.Prepare(RibbonComboBoxScene.Create(false, ["One"]));
        var gallery = RibbonComboBoxScene.FirstGallery(comboBox)!;
        var acquire = AcquiresFocus(gallery);

        comboBox.Items.Clear();
        var after = AcquiresFocus(gallery);

        await Assert.That(acquire).IsFalse();
        await Assert.That(after).IsTrue();
        await Assert.That(RibbonComboBoxScene.FirstGallery(comboBox)).IsNull();
    }

    /// <summary>Verifies the selection of an item of the gallery is the text of the combo box and the content of the selection box.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SelectionOfTheGalleryIsTheTextAndTheSelectionBox()
    {
        var comboBox = RibbonComboBoxScene.Prepare(RibbonComboBoxScene.Create(false, [Alpha, Beta], [Gamma]));
        var gallery = RibbonComboBoxScene.FirstGallery(comboBox)!;

        gallery.SelectedItem = RibbonComboBoxScene.Item(gallery, 1, 0);
        var state = (comboBox.Text, comboBox.SelectionBoxItem);
        var template = comboBox.SelectionBoxItemTemplate;
        gallery.SelectedItem = null;
        var cleared = comboBox.Text;

        await Assert.That(state).IsEqualTo((Gamma, (object)Gamma));
        await Assert.That(template).IsNull();
        await Assert.That(cleared).IsEqualTo(string.Empty);
    }

    /// <summary>Verifies clearing the selection of the gallery from code empties the selection box of a combo box that is not editable.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ClearingTheSelectionOfTheGalleryEmptiesTheSelectionBox()
    {
        var comboBox = RibbonComboBoxScene.Prepare(RibbonComboBoxScene.Create(false, [Alpha, Beta], [Gamma]));
        var gallery = RibbonComboBoxScene.FirstGallery(comboBox)!;
        gallery.SelectedItem = RibbonComboBoxScene.Item(gallery, 1, 0);
        var selected = comboBox.SelectionBoxItem;

        gallery.SelectedItem = null;

        await Assert.That(selected).IsEqualTo(Gamma);
        await Assert.That(comboBox.Text).IsEqualTo(string.Empty);
        await Assert.That(comboBox.SelectionBoxItem).IsEqualTo(string.Empty);
    }

    /// <summary>Verifies a selection that exists when the template is applied is shown at once, before the combo box is measured.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SelectionBeforeTheTemplateIsShownAtOnce()
    {
        var comboBox = RibbonComboBoxScene.Create(false, [Alpha, Beta]);
        var gallery = (RibbonGallery)comboBox.Items[0];
        gallery.SelectedItem = RibbonComboBoxScene.Item(gallery, 0, 1);

        comboBox.UpdateDefaultStyle();
        _ = comboBox.ApplyTemplate();

        await Assert.That(comboBox.Text).IsEqualTo(Beta);
        await Assert.That(comboBox.SelectionBoxItem).IsEqualTo(Beta);
    }

    /// <summary>Verifies setting the text highlights the item with exactly that text, and clears the highlight for a text no item has.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SettingTheTextHighlightsTheMatchingItem()
    {
        var comboBox = RibbonComboBoxScene.Prepare(RibbonComboBoxScene.Create(false, [Alpha, Beta], [Gamma]));
        var gallery = RibbonComboBoxScene.FirstGallery(comboBox)!;

        comboBox.Text = Gamma;
        var exact = gallery.HighlightedItem;
        comboBox.Text = "Gam";
        var partial = gallery.HighlightedItem;
        comboBox.Text = "Nothing";
        var none = gallery.HighlightedItem;

        await Assert.That(exact).IsSameReferenceAs(RibbonComboBoxScene.Item(gallery, 1, 0));
        await Assert.That(partial).IsNull();
        await Assert.That(none).IsNull();
    }

    /// <summary>Verifies the text search can be turned off: the text does not highlight an item then.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TextSearchCanBeTurnedOff()
    {
        var comboBox = RibbonComboBoxScene.Prepare(RibbonComboBoxScene.Create(false, [Alpha, Beta]));
        comboBox.IsTextSearchEnabled = false;
        var gallery = RibbonComboBoxScene.FirstGallery(comboBox)!;

        comboBox.Text = Beta;

        await Assert.That(gallery.HighlightedItem).IsNull();
        await Assert.That(comboBox.Text).IsEqualTo(Beta);
    }

    /// <summary>Verifies typing in the text box highlights the first item that starts with the text, and the text of the combo box is the text that was typed.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TypingHighlightsTheMatchingItem()
    {
        const string Typed = "Gam";
        var comboBox = RibbonComboBoxScene.Prepare(RibbonComboBoxScene.Create(true, [Alpha, Beta], [Gamma]));
        var gallery = RibbonComboBoxScene.FirstGallery(comboBox)!;
        var textBox = RibbonComboBoxScene.TextBox(comboBox)!;

        Type(textBox, Typed);
        var highlighted = gallery.HighlightedItem;
        var text = comboBox.Text;

        await Assert.That(highlighted).IsSameReferenceAs(RibbonComboBoxScene.Item(gallery, 1, 0));
        await Assert.That(text).IsEqualTo(textBox.Text);
        await Assert.That(text.StartsWith(Typed, StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>
    /// Verifies the text is completed when the user types at the end of the text: the text of the item that matched replaces it, and the part the user
    /// did not type is selected.
    /// </summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TypingAtTheEndCompletesTheText()
    {
        const string Typed = "Gam";
        var comboBox = RibbonComboBoxScene.Prepare(RibbonComboBoxScene.Create(true, [Alpha, Beta], [Gamma]));
        var textBox = RibbonComboBoxScene.TextBox(comboBox)!;
        Type(textBox, Typed);
        var completed = (textBox.Text, textBox.SelectionStart, textBox.SelectionLength);

        await Assert.That(completed).IsEqualTo((Gamma, Typed.Length, Gamma.Length - Typed.Length));
        await Assert.That(comboBox.Text).IsEqualTo(Gamma);
    }

    /// <summary>Verifies deleting the completed part of the text does not complete it again: the selection of the text box did not move forwards.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DeletingTheTextDoesNotCompleteIt()
    {
        const string Deleted = "Alph";
        var comboBox = RibbonComboBoxScene.Prepare(RibbonComboBoxScene.Create(true, [Alpha, Beta]));
        var textBox = RibbonComboBoxScene.TextBox(comboBox)!;
        Type(textBox, Deleted);
        var completed = textBox.Text;

        textBox.SelectedText = string.Empty;

        await Assert.That(completed).IsEqualTo(Alpha);
        await Assert.That(textBox.Text).IsEqualTo(Deleted);
        await Assert.That(comboBox.Text).IsEqualTo(Deleted);
    }

    /// <summary>Verifies the text of the combo box is the text of the text box, and the text box follows the text of the combo box.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TextAndTextBoxFollowEachOther()
    {
        const string Typed = "Typed";
        const string Other = "Other";
        var comboBox = RibbonComboBoxScene.Prepare(RibbonComboBoxScene.Create(true, [Alpha]));
        var textBox = RibbonComboBoxScene.TextBox(comboBox)!;

        comboBox.Text = Typed;
        var fromProperty = textBox.Text;
        textBox.Text = Other;
        var fromTextBox = comboBox.Text;

        await Assert.That(fromProperty).IsEqualTo(Typed);
        await Assert.That(fromTextBox).IsEqualTo(Other);
    }

    /// <summary>Verifies the selection of the gallery is shown in the text box of an editable combo box, with the text selected.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SelectionIsShownInTheTextBox()
    {
        var comboBox = RibbonComboBoxScene.Prepare(RibbonComboBoxScene.Create(true, [Alpha, Beta]));
        var gallery = RibbonComboBoxScene.FirstGallery(comboBox)!;
        var textBox = RibbonComboBoxScene.TextBox(comboBox)!;

        gallery.SelectedItem = RibbonComboBoxScene.Item(gallery, 0, 1);

        await Assert.That(textBox.Text).IsEqualTo(Beta);
        await Assert.That(textBox.SelectionLength).IsEqualTo(Beta.Length);
    }

    /// <summary>Verifies an item that is a content control shows its content and string format in the selection box.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SelectionBoxShowsTheContentOfAContentControl()
    {
        const string Format = "N0";
        var comboBox = RibbonComboBoxScene.Prepare(RibbonComboBoxScene.Create(false));
        var gallery = RibbonComboBoxScene.FirstGallery(comboBox)!;
        var category = new RibbonGalleryCategory();
        var item = new RibbonGalleryItem { Content = Number, ContentStringFormat = Format };
        _ = category.Items.Add(item);
        _ = gallery.Items.Add(category);
        comboBox.Measure(new(RibbonComboBoxScene.WindowWidth, RibbonComboBoxScene.WindowHeight));

        gallery.SelectedItem = item;

        await Assert.That(comboBox.SelectionBoxItem).IsEqualTo(Number);
        await Assert.That(comboBox.SelectionBoxItemStringFormat).IsEqualTo(Format);
    }

    /// <summary>Verifies the template, the selector and the format of the category of the selected item are those of the selection box.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SelectionBoxTakesTheTemplateOfTheCategory()
    {
        const string Format = "{0}!";
        var comboBox = RibbonComboBoxScene.Prepare(RibbonComboBoxScene.Create(false, [Alpha]));
        var gallery = RibbonComboBoxScene.FirstGallery(comboBox)!;
        var category = (RibbonGalleryCategory)gallery.Items[0];
        var template = new DataTemplate();
        category.ItemTemplate = template;
        category.ItemStringFormat = Format;

        gallery.SelectedItem = RibbonComboBoxScene.Item(gallery, 0, 0);

        await Assert.That(comboBox.SelectionBoxItem).IsEqualTo(Alpha);
        await Assert.That(comboBox.SelectionBoxItemTemplate).IsSameReferenceAs(template);
        await Assert.That(comboBox.SelectionBoxItemStringFormat).IsEqualTo(Format);
    }

    /// <summary>Verifies an item that is a UI element is shown as a picture of the element.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SelectionBoxShowsAPictureOfAnElement()
    {
        var comboBox = RibbonComboBoxScene.Prepare(RibbonComboBoxScene.Create(false));
        var gallery = RibbonComboBoxScene.FirstGallery(comboBox)!;
        var category = new RibbonGalleryCategory();
        var element = new Border { Width = ElementWidth, Height = ElementHeight, Background = Brushes.Red };
        _ = category.Items.Add(element);
        _ = gallery.Items.Add(category);
        comboBox.Measure(new(RibbonComboBoxScene.WindowWidth, RibbonComboBoxScene.WindowHeight));
        comboBox.Arrange(new(0, 0, RibbonComboBoxScene.WindowWidth, RibbonComboBoxScene.WindowHeight));

        gallery.SelectedItem = element;
        var picture = comboBox.SelectionBoxItem as Rectangle;

        await Assert.That(picture).IsNotNull();
        await Assert.That(picture!.Fill).IsTypeOf<VisualBrush>();
        await Assert.That(comboBox.SelectionBoxItemTemplate).IsNull();
    }

    /// <summary>Verifies the label, the image and the box are laid out for each size the ribbon gives the combo box.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SizeVariantsArrangeTheParts()
    {
        var large = Sized(RibbonImageSize.Large, true);
        var small = Sized(RibbonImageSize.Small, true);
        var collapsed = Sized(RibbonImageSize.Collapsed, false);
        var largeImage = RibbonComboBoxScene.Find<Image>(large, ImageName);
        var smallImage = RibbonComboBoxScene.Find<Image>(small, ImageName);
        var collapsedImage = RibbonComboBoxScene.Find<Image>(collapsed, ImageName);
        var largeLabel = RibbonComboBoxScene.Find<RibbonTwoLineText>(large, TwoLineTextName);
        var smallLabel = RibbonComboBoxScene.Find<RibbonTwoLineText>(small, TwoLineTextName);
        var collapsedPanel = RibbonComboBoxScene.Find<Panel>(collapsed, LabelPanelName);

        await Assert.That(large.DesiredSize.Height).IsEqualTo(LargeHeight);
        await Assert.That(small.DesiredSize.Height).IsEqualTo(SmallHeight);
        await Assert.That(largeImage.Width).IsEqualTo(LargeImageSide);
        await Assert.That(smallImage.Width).IsEqualTo(SmallImageSide);
        await Assert.That(Grid.GetColumn(smallImage)).IsEqualTo(0);
        await Assert.That(Grid.GetRow(smallImage)).IsEqualTo(1);
        await Assert.That(collapsedImage.Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(RibbonTwoLineText.GetHasTwoLines(largeLabel)).IsTrue();
        await Assert.That(RibbonTwoLineText.GetHasTwoLines(smallLabel)).IsFalse();
        await Assert.That(collapsedPanel.Visibility).IsEqualTo(Visibility.Collapsed);
    }

    /// <summary>Verifies a combo box that has a star width gives the box the room that is left.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task StarWidthStretchesTheBox()
    {
        var comboBox = RibbonComboBoxScene.Create(false, ["One"]);
        comboBox.ControlSizeDefinition = new() { ImageSize = RibbonImageSize.Small, Width = new(1, RibbonControlLengthUnitType.Star) };
        _ = RibbonComboBoxScene.Prepare(comboBox);
        var host = RibbonComboBoxScene.Find<ContentPresenter>(comboBox, ContentHostName);

        comboBox.Measure(new(RibbonComboBoxScene.WindowWidth, RibbonComboBoxScene.WindowHeight));
        comboBox.Arrange(new(0, 0, RibbonComboBoxScene.WindowWidth, RibbonComboBoxScene.WindowHeight));

        await Assert.That(host.HorizontalAlignment).IsEqualTo(HorizontalAlignment.Stretch);
        await Assert.That(double.IsNaN(host.Width)).IsTrue();
        await Assert.That(comboBox.RenderSize.Width).IsGreaterThan(RibbonComboBoxScene.WindowWidth - 1);
    }

    /// <summary>Verifies the keyboard cues show the rectangle that shows the focus.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task KeyboardCuesShowTheFocusRectangle()
    {
        var comboBox = RibbonComboBoxScene.Prepare(RibbonComboBoxScene.Create(false, ["One"]));
        var rectangle = RibbonComboBoxScene.Find<Rectangle>(comboBox, FocusVisualName);
        var before = rectangle.Visibility;

        SetService(comboBox, "SetShowKeyboardCues", true);
        var shown = (rectangle.Visibility, comboBox.ShowKeyboardCues);
        SetService(comboBox, "SetShowKeyboardCues", false);

        await Assert.That(before).IsEqualTo(Visibility.Collapsed);
        await Assert.That(shown).IsEqualTo((Visibility.Visible, true));
        await Assert.That(rectangle.Visibility).IsEqualTo(Visibility.Collapsed);
    }

    /// <summary>Verifies the box and the image look disabled while the combo box is disabled.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DisabledComboBoxLooksDisabled()
    {
        var comboBox = RibbonComboBoxScene.Prepare(RibbonComboBoxScene.Create(false, ["One"]));
        var box = RibbonComboBoxScene.Find<Border>(comboBox, BoxName);
        var image = RibbonComboBoxScene.Find<Image>(comboBox, ImageName);
        var enabledBackground = box.Background;

        comboBox.IsEnabled = false;
        var background = (box.Background as SolidColorBrush)?.Color;
        var border = (box.BorderBrush as SolidColorBrush)?.Color;
        var opacity = image.Opacity;

        await Assert.That(enabledBackground).IsSameReferenceAs(comboBox.Background);
        await Assert.That(background).IsEqualTo(DisabledBackground);
        await Assert.That(border).IsEqualTo(DisabledBorder);
        await Assert.That(opacity).IsEqualTo(DisabledOpacity);
    }

    /// <summary>Verifies a combo box in a control group takes a border on its right side only.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ControlGroupGivesTheBorder()
    {
        var comboBox = RibbonComboBoxScene.Prepare(RibbonComboBoxScene.Create(false, ["One"]));
        var border = RibbonComboBoxScene.Find<Border>(comboBox, MainBorderName);
        var before = border.BorderThickness;

        SetService(comboBox, "SetIsInControlGroup", true);
        var grouped = border.BorderThickness;

        await Assert.That(before).IsEqualTo(default(Thickness));
        await Assert.That(grouped).IsEqualTo(GroupBorder);
    }

    /// <summary>Verifies the size a combo box has in the quick access toolbar is small without a label, and the template lays it out accordingly.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task QuickAccessToolBarGivesTheSmallSize()
    {
        var comboBox = RibbonComboBoxScene.Create(false, ["One"]);
        comboBox.Label = Label;
        _ = RibbonComboBoxScene.Prepare(comboBox);
        var panel = RibbonComboBoxScene.Find<Panel>(comboBox, LabelPanelName);
        var before = panel.Visibility;

        // The toolbar gives its copy of a control the size the control has there.
        comboBox.ControlSizeDefinition = comboBox.QuickAccessToolBarControlSizeDefinition;
        _ = RibbonComboBoxScene.Prepare(comboBox);
        var definition = comboBox.ControlSizeDefinition;

        await Assert.That(before).IsEqualTo(Visibility.Visible);
        await Assert.That(definition.ImageSize).IsEqualTo(RibbonImageSize.Small);
        await Assert.That(definition.IsLabelVisible).IsFalse();
        await Assert.That(panel.Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(comboBox.DesiredSize.Height).IsEqualTo(SmallHeight);
    }

    /// <summary>Verifies the drop down shows the resize control for a gallery that can be resized, and uses the thumb that resizes vertically only when the width is fixed.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ResizeControlShowsForAResizableGallery()
    {
        var comboBox = RibbonComboBoxScene.Prepare(RibbonComboBoxScene.Create(false, ["One"]));
        var resize = RibbonComboBoxScene.Find<Border>(comboBox, "ResizeControl");
        var thumb = RibbonComboBoxScene.Find<Thumb>(comboBox, "PART_ResizeThumb");
        var before = resize.Visibility;
        var cornerStyle = thumb.Style;

        comboBox.CanUserResizeVertically = true;
        var vertical = (resize.Visibility, thumb.Style);
        comboBox.CanUserResizeHorizontally = true;
        var both = (resize.Visibility, thumb.Style);

        await Assert.That(before).IsEqualTo(Visibility.Collapsed);
        await Assert.That(vertical.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(vertical.Style).IsNotSameReferenceAs(cornerStyle);
        await Assert.That(both.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(both.Style).IsSameReferenceAs(cornerStyle);
    }

    /// <summary>Verifies the toggle button draws the brushes of the combo box for its states: the checked state takes the pressed brushes of the combo box.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ToggleButtonDrawsTheCheckedState()
    {
        var editable = RibbonComboBoxScene.Create(true, ["One"]);
        editable.PressedBackground = Brushes.Orange;
        editable.PressedBorderBrush = Brushes.Green;
        var plain = RibbonComboBoxScene.Create(false, ["One"]);
        plain.PressedBackground = Brushes.Orange;
        _ = RibbonComboBoxScene.Prepare(editable);
        _ = RibbonComboBoxScene.Prepare(plain);
        var editableToggle = RibbonComboBoxScene.Find<RibbonToggleButton>(editable, ToggleName);
        var plainToggle = RibbonComboBoxScene.Find<RibbonToggleButton>(plain, ToggleName);
        var editableOuter = (Border)editableToggle.Template!.FindName("OuterBorder", editableToggle)!;
        var plainOuter = (Border)plainToggle.Template!.FindName("OuterBorder", plainToggle)!;
        var before = editableOuter.Background;

        editableToggle.IsChecked = true;
        plainToggle.IsChecked = true;

        await Assert.That(before).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(editableOuter.Background).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(editableOuter.BorderBrush).IsSameReferenceAs(Brushes.Green);
        await Assert.That(plainOuter.Background).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(editableToggle.ClickMode).IsEqualTo(ClickMode.Press);
        await Assert.That(plainToggle.ClickMode).IsEqualTo(ClickMode.Press);
    }

    /// <summary>Verifies an editable combo box is as high as the box, and the text box of its template shows the text in a scroll viewer without scroll bars.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EditableComboBoxLaysOutTheTextBox()
    {
        var comboBox = Sized(RibbonImageSize.Small, false);
        comboBox.IsEditable = true;
        _ = RibbonComboBoxScene.Prepare(comboBox);
        var textBox = RibbonComboBoxScene.TextBox(comboBox)!;
        var host = textBox.Template!.FindName(ContentHostName, textBox) as ScrollViewer;

        await Assert.That(comboBox.DesiredSize.Height).IsEqualTo(SmallHeight);
        await Assert.That(textBox.ActualWidth).IsEqualTo(RibbonComboBoxScene.SelectionWidth);
        await Assert.That(host).IsNotNull();
        await Assert.That(host!.HorizontalScrollBarVisibility).IsEqualTo(ScrollBarVisibility.Hidden);
        await Assert.That(textBox.MinWidth).IsEqualTo(0.0);
    }

    /// <summary>Verifies the quick access toolbar copies a combo box with its editing properties and its gallery.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CopyKeepsTheEditingProperties()
    {
        var original = RibbonComboBoxScene.Create(true, [Alpha, Beta]);
        original.IsReadOnly = true;
        original.StaysOpenOnEdit = true;
        original.Text = Alpha;

        var clone = (RibbonComboBox)typeof(RibbonQuickAccessToolBar).Assembly.GetType("System.Windows.Controls.Ribbon.RibbonHelper")!
            .GetMethod("CreateClone", BindingFlags.NonPublic | BindingFlags.Static, [typeof(object), typeof(bool)])!.Invoke(null, [original, false])!;

        await Assert.That(clone).IsNotSameReferenceAs(original);
        await Assert.That((clone.IsEditable, clone.IsReadOnly, clone.StaysOpenOnEdit, clone.Text)).IsEqualTo((true, true, true, Alpha));
        await Assert.That(clone.Items.Count).IsEqualTo(1);
        await Assert.That(clone.Items[0]).IsTypeOf<RibbonGallery>();
    }

    /// <summary>Types text at the end of the text of a text box, the way the user does: the caret moves behind it.</summary>
    /// <param name="textBox">The text box.</param>
    /// <param name="text">The text.</param>
    private static void Type(TextBox textBox, string text)
    {
        textBox.Select(textBox.Text.Length, 0);
        TextCompositionEventArgs e = new(Keyboard.PrimaryDevice, new(InputManager.Current, textBox, text)) { RoutedEvent = TextCompositionManager.TextInputEvent, Source = textBox };
        textBox.RaiseEvent(e);
    }

    /// <summary>Tells whether the items of a gallery take the focus.</summary>
    /// <param name="gallery">The gallery.</param>
    /// <returns>True when they do.</returns>
    private static bool AcquiresFocus(RibbonGallery gallery) =>
        (bool)typeof(RibbonGallery).GetProperty("ShouldGalleryItemsAcquireFocus", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(gallery)!;

    /// <summary>Creates a combo box with a size definition and lays it out.</summary>
    /// <param name="imageSize">The size of the image.</param>
    /// <param name="isLabelVisible">Whether the label shows.</param>
    /// <returns>The combo box.</returns>
    private static RibbonComboBox Sized(RibbonImageSize imageSize, bool isLabelVisible)
    {
        var comboBox = RibbonComboBoxScene.Create(false, ["One"]);
        comboBox.Label = Label;
        comboBox.ControlSizeDefinition = new() { ImageSize = imageSize, IsLabelVisible = isLabelVisible };
        return RibbonComboBoxScene.Prepare(comboBox);
    }

    /// <summary>Calls an internal setter of the service of the ribbon controls.</summary>
    /// <param name="comboBox">The combo box.</param>
    /// <param name="setter">The name of the setter.</param>
    /// <param name="value">The value.</param>
    private static void SetService(RibbonComboBox comboBox, string setter, bool value) =>
        _ = typeof(RibbonControlService).GetMethod(setter, BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [comboBox, value]);
}

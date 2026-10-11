// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Media;
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the label of ribbon controls, which spreads its text over two lines.</summary>
public sealed class RibbonTwoLineTextTests
{
    /// <summary>A label of two words.</summary>
    private const string TwoWords = "Conditional Formatting";

    /// <summary>A label of one word.</summary>
    private const string OneWord = "Paste";

    /// <summary>A label of four words.</summary>
    private const string FourWords = "Send to the back";

    /// <summary>A width that takes the first word of the label of two words, and not the second.</summary>
    private const double NarrowWidth = 150;

    /// <summary>Verifies the label shares the text properties of the text block, has attached accessors and is not focusable.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PropertiesAreTheTextBlockProperties()
    {
        var label = new RibbonTwoLineText();
        var host = new Button();
        var geometry = Geometry.Parse("M 0,0 L 5,0 2.5,3 Z");
        RibbonTwoLineText.SetHasTwoLines(host, true);
        RibbonTwoLineText.SetPathData(host, geometry);

        await Assert.That(RibbonTwoLineText.TextProperty).IsSameReferenceAs(TextBlock.TextProperty);
        await Assert.That(RibbonTwoLineText.TextTrimmingProperty).IsSameReferenceAs(TextBlock.TextTrimmingProperty);
        await Assert.That(RibbonTwoLineText.LineHeightProperty).IsSameReferenceAs(TextBlock.LineHeightProperty);
        await Assert.That(RibbonTwoLineText.PaddingProperty).IsSameReferenceAs(TextBlock.PaddingProperty);
        await Assert.That(label.Text).IsEqualTo(string.Empty);
        await Assert.That(label.Focusable).IsFalse();
        await Assert.That(RibbonTwoLineText.GetHasTwoLines(label)).IsFalse();
        await Assert.That(RibbonTwoLineText.GetHasTwoLines(host)).IsTrue();
        await Assert.That(RibbonTwoLineText.GetPathData(host)).IsSameReferenceAs(geometry);
        await Assert.That(static () => RibbonTwoLineText.GetPathData(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => RibbonTwoLineText.SetHasTwoLines(null!, true)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the default style centers the label and gives it the template with two lines and a shape, which is hidden without a geometry.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultStyleSuppliesTheTemplate()
    {
        var label = Create(OneWord, false);
        var (first, second, path) = Parts(label);
        var hiddenWithoutPath = ((FrameworkElement)path.Parent).Visibility;
        RibbonTwoLineText.SetPathData(label, Geometry.Parse("M 0,0 L 5,0 2.5,3 Z"));
        label.PathFill = Brushes.Black;
        Layout(label, double.PositiveInfinity);

        await Assert.That(label.HorizontalAlignment).IsEqualTo(HorizontalAlignment.Center);
        await Assert.That(label.VerticalAlignment).IsEqualTo(VerticalAlignment.Center);
        await Assert.That(label.Background).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(first.TextWrapping).IsEqualTo(TextWrapping.NoWrap);
        await Assert.That(second.TextWrapping).IsEqualTo(TextWrapping.NoWrap);
        await Assert.That(hiddenWithoutPath).IsEqualTo(Visibility.Collapsed);
        await Assert.That(((FrameworkElement)path.Parent).Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(path.Data).IsSameReferenceAs(RibbonTwoLineText.GetPathData(label));
        await Assert.That(path.Fill).IsSameReferenceAs(Brushes.Black);
    }

    /// <summary>Verifies a label of one line shows all its text on the second line, next to the shape, and follows its text.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task OneLineLabelUsesTheSecondLine()
    {
        var label = Create(TwoWords, false);
        var (first, second, _) = Parts(label);
        string?[] shown = [first.Text, second.Text];
        var firstVisibility = first.Visibility;
        label.Text = OneWord;
        Layout(label, double.PositiveInfinity);

        await Assert.That(shown[1]).IsEqualTo(TwoWords);
        await Assert.That(string.IsNullOrEmpty(shown[0])).IsTrue();
        await Assert.That(firstVisibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(second.Text).IsEqualTo(OneWord);
        await Assert.That(label.DesiredSize.Height).IsEqualTo(RibbonTestSetup.CharacterSize);
    }

    /// <summary>Verifies a label of two lines is broken between its words: by the available width, or in two even halves when it has room.</summary>
    /// <param name="text">The text of the label.</param>
    /// <param name="width">The available width.</param>
    /// <param name="firstLine">The expected first line.</param>
    /// <param name="secondLine">The expected second line; empty for a label that stays on one line.</param>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [Arguments(TwoWords, double.PositiveInfinity, "Conditional ", "Formatting")]
    [Arguments(TwoWords, NarrowWidth, "Conditional ", "Formatting")]
    [Arguments(FourWords, double.PositiveInfinity, "Send to ", "the back")]
    [Arguments(OneWord, double.PositiveInfinity, OneWord, "")]
    public async Task TwoLineLabelIsBrokenBetweenWords(string text, double width, string firstLine, string secondLine)
    {
        var label = Create(text, true);
        Layout(label, width);
        var (first, second, _) = Parts(label);

        await Assert.That(first.Text).IsEqualTo(firstLine);
        await Assert.That(first.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(second.Text ?? string.Empty).IsEqualTo(secondLine);
        await Assert.That(second.Visibility).IsEqualTo(secondLine.Length == 0 ? Visibility.Collapsed : Visibility.Visible);
        await Assert.That(first.ReadLocalValue(FrameworkElement.WidthProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>Verifies the automation peer is text, is named after the text unless the label has an automation name, and reports the type of the label.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PeerIsTextNamedAfterTheLabel()
    {
        var label = new RibbonTwoLineText { Text = TwoWords };
        var peer = UIElementAutomationPeer.CreatePeerForElement(label)!;
        var unnamed = peer.GetName();
        AutomationProperties.SetName(label, OneWord);

        await Assert.That(peer).IsTypeOf<RibbonTwoLineTextAutomationPeer>();
        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.Text);
        await Assert.That(peer.GetClassName()).IsEqualTo(nameof(RibbonTwoLineText));
        await Assert.That(peer.IsControlElement()).IsTrue();
        await Assert.That(unnamed).IsEqualTo(TwoWords);
        await Assert.That(new RibbonTwoLineTextAutomationPeer(label).GetName()).IsEqualTo(OneWord);
    }

    /// <summary>Creates a label with its default style and template applied and laid out without a limit.</summary>
    /// <param name="text">The text.</param>
    /// <param name="hasTwoLines">Whether the label may take two lines.</param>
    /// <returns>The label.</returns>
    private static RibbonTwoLineText Create(string text, bool hasTwoLines)
    {
        var label = new RibbonTwoLineText { Text = text, FontSize = RibbonTestSetup.CharacterSize };
        RibbonTwoLineText.SetHasTwoLines(label, hasTwoLines);
        label.UpdateDefaultStyle();
        _ = label.ApplyTemplate();
        Layout(label, double.PositiveInfinity);
        return label;
    }

    /// <summary>Measures and arranges a label.</summary>
    /// <param name="label">The label.</param>
    /// <param name="width">The available width.</param>
    private static void Layout(RibbonTwoLineText label, double width)
    {
        label.InvalidateMeasure();
        label.Measure(new(width, double.PositiveInfinity));
        label.Arrange(new(default, label.DesiredSize));
    }

    /// <summary>Finds the parts of the template of a label.</summary>
    /// <param name="label">The label.</param>
    /// <returns>The two lines and the shape.</returns>
    private static (TextBlock First, TextBlock Second, Path Path) Parts(RibbonTwoLineText label) =>
        ((TextBlock)label.Template!.FindName("PART_TextBlock1", label)!, (TextBlock)label.Template.FindName("PART_TextBlock2", label)!, (Path)label.Template.FindName("PART_Path", label)!);
}

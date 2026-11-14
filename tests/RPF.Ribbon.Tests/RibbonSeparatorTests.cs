// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the ribbon separator.</summary>
public sealed class RibbonSeparatorTests
{
    /// <summary>The label of the separator.</summary>
    private const string Label = "Recent";

    /// <summary>An automation name.</summary>
    private const string AutomationName = "Recent documents";

    /// <summary>Another label.</summary>
    private const string OtherLabel = "Pinned";

    /// <summary>Verifies the separator shares the label and the ribbon property of the ribbon control service and starts without either.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task LabelAndRibbonAreTheServiceProperties()
    {
        var separator = new RibbonSeparator();
        var unlabeled = separator.Label;
        separator.Label = Label;

        await Assert.That(RibbonSeparator.LabelProperty).IsSameReferenceAs(RibbonControlService.LabelProperty);
        await Assert.That(RibbonSeparator.RibbonProperty).IsSameReferenceAs(RibbonControlService.RibbonProperty);
        await Assert.That(unlabeled).IsNull();
        await Assert.That(RibbonControlService.GetLabel(separator)).IsEqualTo(Label);
        await Assert.That(separator.Ribbon).IsNull();
        await Assert.That(separator.Focusable).IsFalse();
    }

    /// <summary>Verifies the automation peer is named after the label unless the separator has an automation name, and reports the type of the separator.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PeerIsNamedAfterTheLabel()
    {
        var separator = new RibbonSeparator { Label = Label };
        var peer = UIElementAutomationPeer.CreatePeerForElement(separator)!;
        var labeled = peer.GetName();
        AutomationProperties.SetName(separator, AutomationName);
        var named = new RibbonSeparatorAutomationPeer(separator).GetName();

        await Assert.That(peer).IsTypeOf<RibbonSeparatorAutomationPeer>();
        await Assert.That(peer.GetClassName()).IsEqualTo(nameof(RibbonSeparator));
        await Assert.That(new RibbonSeparatorAutomationPeer(new LabeledSeparator()).GetClassName()).IsEqualTo(nameof(LabeledSeparator));
        await Assert.That(labeled).IsEqualTo(Label);
        await Assert.That(named).IsEqualTo(AutomationName);
    }

    /// <summary>Verifies the separator takes the shared size scope of its visual parent through a binding, and lets go of it when it leaves.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SeparatorTakesTheSharedSizeScopeOfItsVisualParent()
    {
        var scopeProperty = (DependencyProperty)typeof(DefinitionBase)
            .GetField("PrivateSharedSizeScopeProperty", BindingFlags.NonPublic | BindingFlags.Static)!
            .GetValue(null)!;
        var host = new StackPanel();
        Grid.SetIsSharedSizeScope(host, true);
        var separator = new RibbonSeparator();
        _ = host.Children.Add(separator);
        var bound = BindingOperations.GetBindingExpression(separator, scopeProperty);
        var scope = separator.GetValue(scopeProperty);
        host.Children.Remove(separator);

        await Assert.That(scope).IsNotNull();
        await Assert.That(scope).IsSameReferenceAs(host.GetValue(scopeProperty));
        await Assert.That(bound?.ParentBinding.Source).IsSameReferenceAs(host);
        await Assert.That(bound?.ParentBinding.Mode).IsEqualTo(BindingMode.OneWay);
        await Assert.That(BindingOperations.GetBindingExpression(separator, scopeProperty)).IsNull();
        await Assert.That(separator.GetValue(scopeProperty)).IsNull();
    }

    /// <summary>Verifies a separator without a label is a line in the color of its border over a white highlight, as in WPF's theme.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SeparatorWithoutLabelIsALineOverAHighlight()
    {
        var separator = Create(new() { BorderBrush = Brushes.Gray });
        var line = (Line)separator.Template!.FindName(nameof(Line), separator);
        var highlight = (Line)separator.Template!.FindName("HighlightLine", separator);
        separator.BorderBrush = Brushes.Black;

        await Assert.That(VisualTreeHelper.GetChild(separator, 0)).IsTypeOf<StackPanel>();
        await Assert.That(line.Stroke).IsSameReferenceAs(Brushes.Black);
        await Assert.That(line.Stretch).IsEqualTo(Stretch.Fill);
        await Assert.That(line.X2).IsEqualTo(1);
        await Assert.That(highlight.Stroke).IsSameReferenceAs(Brushes.White);
        await Assert.That(separator.Template!.FindName("Text", separator)).IsNull();
    }

    /// <summary>Verifies a separator with a label shows it inside a border that has the brushes and the border of the separator.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SeparatorWithLabelShowsItInItsBorder()
    {
        var separator = Create(new() { Label = Label, Background = Brushes.Red, BorderBrush = Brushes.Blue, BorderThickness = new(1) });
        var border = (Border)separator.Template!.FindName("MainBorder", separator);
        var text = (TextBlock)separator.Template!.FindName("Text", separator);
        var shown = text.Text;
        separator.Label = OtherLabel;

        await Assert.That(VisualTreeHelper.GetChild(separator, 0)).IsSameReferenceAs(border);
        await Assert.That(border.Child).IsSameReferenceAs(text);
        await Assert.That(border.Background).IsSameReferenceAs(Brushes.Red);
        await Assert.That(border.BorderBrush).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(border.BorderThickness.Top).IsEqualTo(1);
        await Assert.That(shown).IsEqualTo(Label);
        await Assert.That(text.Text).IsEqualTo(OtherLabel);
    }

    /// <summary>Verifies the template changes with the label: giving and taking the label swaps the two templates of the default style.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TemplateFollowsTheLabel()
    {
        var separator = Create(new());
        var lineTemplate = separator.Template;
        separator.Label = Label;
        var labelTemplate = separator.Template;
        _ = separator.ApplyTemplate();
        var text = labelTemplate!.FindName("Text", separator);
        separator.Label = null;

        await Assert.That(labelTemplate).IsNotSameReferenceAs(lineTemplate);
        await Assert.That(text).IsTypeOf<TextBlock>();
        await Assert.That(separator.Template).IsSameReferenceAs(lineTemplate);
    }

    /// <summary>Verifies the separator takes its background and the brush of its border from its ribbon, and keeps brushes of its own.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task BrushesComeFromTheRibbon()
    {
        var ribbon = new System.Windows.Controls.Ribbon.Ribbon { Background = Brushes.Red, BorderBrush = Brushes.Blue };
        var separator = Create(new());
        var own = Create(new() { Background = Brushes.Yellow });
        var withoutRibbon = separator.Background;
        SetRibbon(separator, ribbon);
        SetRibbon(own, ribbon);
        var background = separator.Background;
        ribbon.Background = Brushes.Green;

        await Assert.That(withoutRibbon).IsNull();
        await Assert.That(background).IsSameReferenceAs(Brushes.Red);
        await Assert.That(separator.Background).IsSameReferenceAs(Brushes.Green);
        await Assert.That(separator.BorderBrush).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(own.Background).IsSameReferenceAs(Brushes.Yellow);
    }

    /// <summary>Activates the default style of a separator and applies its template.</summary>
    /// <param name="separator">The separator to prepare.</param>
    /// <returns>The same separator, with its template applied.</returns>
    private static RibbonSeparator Create(RibbonSeparator separator)
    {
        separator.UpdateDefaultStyle();
        _ = separator.ApplyTemplate();
        return separator;
    }

    /// <summary>Makes a control belong to a ribbon, which the ribbon does for the controls inside it.</summary>
    /// <param name="element">The control.</param>
    /// <param name="ribbon">The ribbon.</param>
    private static void SetRibbon(DependencyObject element, System.Windows.Controls.Ribbon.Ribbon ribbon) =>
        _ = typeof(RibbonControlService).GetMethod(nameof(SetRibbon), BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [element, ribbon]);

    /// <summary>A separator of a derived type.</summary>
    private sealed class LabeledSeparator : RibbonSeparator;
}

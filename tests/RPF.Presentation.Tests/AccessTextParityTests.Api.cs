// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks the declared AccessText contract independently of its implementation.</summary>
public sealed partial class AccessTextParityTests
{
    /// <summary>Checks the exact declared property names and read-only access key.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeclaredPublicApiMatchesWpf()
    {
        const BindingFlags instance = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        const BindingFlags fields = BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly;
        const string accessKey = "AccessKey";
        string[] expected =
        [
            accessKey, "Background", "BaselineOffset", "FontFamily", "FontSize", "FontStretch", "FontStyle", "FontWeight", "Foreground",
            "LineHeight", "LineStackingStrategy", "Text", "TextAlignment", "TextDecorations", "TextEffects", "TextTrimming", "TextWrapping",
        ];
        var properties = typeof(AccessText).GetProperties(instance);
        Array.Sort(properties, static (left, right) => StringComparer.Ordinal.Compare(left.Name, right.Name));
        var names = Array.ConvertAll(properties, static property => property.Name);
        await Assert.That(string.Join("|", names)).IsEqualTo(string.Join("|", expected));
        await Assert.That(typeof(AccessText).BaseType).IsEqualTo(typeof(FrameworkElement));
        await Assert.That(typeof(IAddChild).IsAssignableFrom(typeof(AccessText))).IsTrue();
        await Assert.That(typeof(AccessText).GetEvents(instance).Length).IsEqualTo(0);
        await Assert.That(typeof(AccessText).GetFields(fields).Length).IsEqualTo(expected.Length - 1);
        foreach (var property in properties)
        {
            await Assert.That(property.GetMethod?.IsPublic ?? false).IsTrue();
            await Assert.That(property.SetMethod?.IsPublic ?? false).IsEqualTo(property.Name != accessKey);
            if (property.Name == accessKey)
            {
                await Assert.That(property.PropertyType).IsEqualTo(typeof(char));
                continue;
            }

            var field = typeof(AccessText).GetField($"{property.Name}Property", fields)!;
            await Assert.That(field.FieldType).IsEqualTo(typeof(DependencyProperty));
            await Assert.That(field.IsInitOnly).IsTrue();
            var dependencyProperty = (DependencyProperty)field.GetValue(null)!;
            await Assert.That(dependencyProperty.Name).IsEqualTo(property.Name);
            await Assert.That(dependencyProperty.PropertyType).IsEqualTo(property.PropertyType);
        }

        var content = typeof(AccessText).GetCustomAttribute<ContentPropertyAttribute>();
        await Assert.That(content?.Name).IsEqualTo("Text");
    }

    /// <summary>Checks dispatcher ownership from another worker thread.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DispatcherRejectsCrossThreadValueAccess()
    {
        var control = new AccessText();
        var accessible = await Task.Run(control.CheckAccess);
        await Assert.That(accessible).IsFalse();
        await Assert.That(async () => await Task.Run(() => control.Text)).Throws<InvalidOperationException>();
    }

    /// <summary>Checks inherited font formatting and explicit text collections on the renderer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FormattingChangesReachTheComposedRenderer()
    {
        const double fontSize = 24;
        const double lineHeight = 30;
        const double baseline = 12;
        var control = new AccessText
        {
            FontFamily = new("Arial"),
            FontSize = fontSize,
            FontStyle = FontStyles.Italic,
            FontWeight = FontWeights.Bold,
            FontStretch = FontStretches.Expanded,
            Foreground = Brushes.Green,
            LineHeight = lineHeight,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
            TextAlignment = TextAlignment.Right,
            TextDecorations = [new TextDecoration()],
            TextEffects = [new TextEffect()],
            BaselineOffset = baseline,
        };
        var block = (TextBlock)VisualTreeHelper.GetChild(control, 0);
        await Assert.That(block.FontFamily).IsSameReferenceAs(control.FontFamily);
        await Assert.That(block.FontSize).IsEqualTo(fontSize);
        await Assert.That(block.FontStyle).IsEqualTo(FontStyles.Italic);
        await Assert.That(block.FontWeight).IsEqualTo(FontWeights.Bold);
        await Assert.That(block.FontStretch).IsEqualTo(FontStretches.Expanded);
        await Assert.That(block.Foreground).IsSameReferenceAs(Brushes.Green);
        await Assert.That(block.LineHeight).IsEqualTo(lineHeight);
        await Assert.That(block.LineStackingStrategy).IsEqualTo(LineStackingStrategy.BlockLineHeight);
        await Assert.That(block.GetValue(Block.TextAlignmentProperty)).IsEqualTo(TextAlignment.Right);
        await Assert.That(block.TextDecorations).IsSameReferenceAs(control.TextDecorations);
        await Assert.That(block.TextEffects).IsSameReferenceAs(control.TextEffects);
        await Assert.That(control.BaselineOffset).IsEqualTo(baseline);
        await Assert.That(block.BaselineOffset).IsEqualTo(baseline);
    }

    /// <summary>Checks that replacing source content detaches the old logical inline.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacingTextDetachesPreviousLogicalChild()
    {
        var control = new AccessText { Text = "_First" };
        var block = (TextBlock)VisualTreeHelper.GetChild(control, 0);
        var old = block.Inlines.FirstInline!;
        control.Text = "_Second";
        await Assert.That(old.Parent).IsNull();
        await Assert.That(control.AccessKey).IsEqualTo('S');
        await Assert.That(VisualTreeHelper.GetChild(control, 0)).IsSameReferenceAs(block);
        await Assert.That(block.Inlines.FirstInline!.Parent).IsSameReferenceAs(control);
        await Assert.That(GetLogicalChildren(control).Length).IsEqualTo(1);
    }

    /// <summary>Checks the retained mnemonic when markup transfers an existing inline.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MovingRunPreservesOldMnemonicUntilNewOwnerReceivesAnEdit()
    {
        var first = new AccessText();
        var second = new AccessText();
        var run = new Run("_R");
        ((IAddChild)first).AddChild(run);
        ((IAddChild)second).AddChild(run);
        await Assert.That(run.Parent).IsSameReferenceAs(second);
        await Assert.That(GetLogicalChildren(first).Length).IsEqualTo(0);
        await Assert.That(GetLogicalChildren(second).Length).IsEqualTo(1);
        await Assert.That(first.AccessKey).IsEqualTo('R');
        await Assert.That(second.AccessKey).IsEqualTo('\0');
        run.Text = "_Z";
        await Assert.That(second.AccessKey).IsEqualTo('Z');
        await Assert.That(first.AccessKey).IsEqualTo('R');
    }

    /// <summary>Checks that clearing physical content retains source text and its recognized mnemonic.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClearingInlinesRetainsSourceTextAndMnemonic()
    {
        var control = new AccessText { Text = "_T" };
        var block = (TextBlock)VisualTreeHelper.GetChild(control, 0);
        block.Inlines.Clear();
        await Assert.That(control.Text).IsEqualTo("_T");
        await Assert.That(control.AccessKey).IsEqualTo('T');
        await Assert.That(GetLogicalChildren(control).Length).IsEqualTo(0);
    }

    /// <summary>Checks that layout delegates measurement and arrangement to the composed renderer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LayoutUsesTheComposedRenderer()
    {
        var control = new AccessText { Text = "_Measure", TextWrapping = TextWrapping.Wrap };
        var block = (TextBlock)VisualTreeHelper.GetChild(control, 0);
        control.Measure(new(LayoutExtent, LayoutExtent));
        await Assert.That(control.DesiredSize).IsEqualTo(block.DesiredSize);
        control.Arrange(new(control.DesiredSize));
        await Assert.That(block.RenderSize).IsEqualTo(control.RenderSize);
        await Assert.That(VisualTreeHelper.GetParent(block)).IsSameReferenceAs(control);
        await Assert.That(GetLogicalChildren(block).Length).IsEqualTo(0);
    }

    /// <summary>Checks the renderer width selected when overflowing text uses ellipsis.</summary>
    /// <param name="trimming">The overflow policy.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(TextTrimming.None)]
    [Arguments(TextTrimming.CharacterEllipsis)]
    [Arguments(TextTrimming.WordEllipsis)]
    public async Task TrimmingConstrainsTheOverflowingRenderer(TextTrimming trimming)
    {
        const double width = 70;
        const double height = 40;
        const double fontSize = 20;
        const string text = "Alpha beta gamma delta";
        var control = new AccessText { Text = text, FontSize = fontSize, TextTrimming = trimming };
        var block = (TextBlock)VisualTreeHelper.GetChild(control, 0);
        control.Measure(new(width, height));
        control.Arrange(new(0, 0, width, height));
        await Assert.That(block.TextTrimming).IsEqualTo(trimming);
        await Assert.That(new TextRange(block.ContentStart, block.ContentEnd).Text).IsEqualTo(text);
        if (trimming == TextTrimming.None)
        {
            await Assert.That(block.RenderSize.Width > width).IsTrue();
        }
        else
        {
            await Assert.That(block.RenderSize.Width).IsEqualTo(width);
        }
    }
}

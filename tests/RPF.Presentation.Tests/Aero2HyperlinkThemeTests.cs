// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the theme style of <see cref="Hyperlink"/> from the Aero2 theme dictionary: the setters and the triggers of the style, and the values it
/// gives a hyperlink. A content element does not take a theme style by itself, so the tests assign the style found in the dictionary.
/// </summary>
[NotInParallel]
public sealed class Aero2HyperlinkThemeTests
{
    /// <summary>The number of triggers of the style.</summary>
    private const int TriggerCount = 3;

    /// <summary>The number of conditions of the trigger of the link under the mouse.</summary>
    private const int ConditionCount = 2;

    /// <summary>The style is found for the type of the hyperlink when neither the tree nor the application has a style for it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StyleIsInTheThemeDictionary()
    {
        var host = new StackPanel();
        var style = (Style)host.FindResource(typeof(Hyperlink));
        await Assert.That(style.TargetType).IsEqualTo(typeof(Hyperlink));
        await Assert.That(style.Setters.Count).IsEqualTo(ConditionCount);
        await Assert.That(style.Triggers.Count).IsEqualTo(TriggerCount);
    }

    /// <summary>The style gives a hyperlink the hot track color of the system and an underline.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StyleGivesTheHotTrackColorAndAnUnderline()
    {
        var link = CreateStyledLink();
        await Assert.That(link.Foreground).IsSameReferenceAs(SystemColors.HotTrackBrush);
        await Assert.That(link.TextDecorations.Count).IsEqualTo(1);
        await Assert.That(link.TextDecorations[0].Location).IsEqualTo(TextDecorationLocation.Underline);
    }

    /// <summary>The first trigger makes a link red while the mouse is over it and high contrast is off.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FirstTriggerMakesTheLinkRedUnderTheMouse()
    {
        var style = FindStyle();
        var trigger = (MultiDataTrigger)style.Triggers[0];
        var setter = (Setter)trigger.Setters[0];
        await Assert.That(trigger.Conditions.Count).IsEqualTo(ConditionCount);
        await Assert.That((bool)trigger.Conditions[0].Value!).IsFalse();
        await Assert.That((bool)trigger.Conditions[1].Value!).IsTrue();
        await Assert.That((trigger.Conditions[1].Binding as Binding)?.RelativeSource?.Mode).IsEqualTo(RelativeSourceMode.Self);
        await Assert.That(setter.Property).IsSameReferenceAs(TextElement.ForegroundProperty);
        await Assert.That(setter.Value).IsSameReferenceAs(Brushes.Red);
    }

    /// <summary>A disabled link has the gray text color of the system, and an enabled one has the hand cursor.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DisabledLinkIsGrayAndEnabledLinkHasTheHandCursor()
    {
        var style = FindStyle();
        var disabled = (Trigger)style.Triggers[1];
        var enabled = (Trigger)style.Triggers[2];
        var gray = (Setter)disabled.Setters[0];
        var hand = (Setter)enabled.Setters[0];
        await Assert.That((disabled.Property, disabled.Value)).IsEqualTo((ContentElement.IsEnabledProperty, false));
        await Assert.That(gray.Property).IsSameReferenceAs(TextElement.ForegroundProperty);
        await Assert.That(((DynamicResourceExtension)gray.Value!).ResourceKey).IsEqualTo(SystemColors.GrayTextBrushKey);
        await Assert.That((enabled.Property, enabled.Value)).IsEqualTo((ContentElement.IsEnabledProperty, true));
        await Assert.That((hand.Property, hand.Value)).IsEqualTo((FrameworkContentElement.CursorProperty, Cursors.Hand));
    }

    /// <summary>Finds the style of the hyperlink in the theme dictionary.</summary>
    /// <returns>The style.</returns>
    private static Style FindStyle() => (Style)new StackPanel().FindResource(typeof(Hyperlink));

    /// <summary>Creates a hyperlink that has the style of the theme.</summary>
    /// <returns>The hyperlink.</returns>
    private static Hyperlink CreateStyledLink() => new() { Style = FindStyle() };
}
#endif

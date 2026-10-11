// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.ComponentModel;
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the theme style of a <see cref="FrameworkContentElement"/> found by its default style key, and the triggers of the theme style and of
/// the style of a content element.
/// </summary>
[NotInParallel]
public sealed class FrameworkContentElementStyleTests
{
    /// <summary>The value the theme dictionary of the default theme gives the tag of a probe.</summary>
    private const string ThemedTag = "themed";

    /// <summary>The value the theme dictionary of the test theme gives the tag of a probe.</summary>
    private const string TestThemeTag = "test theme";

    /// <summary>The value an application style gives the tag of a probe.</summary>
    private const string ApplicationTag = "application";

    /// <summary>The value a trigger of an application style gives the tag of a probe.</summary>
    private const string TriggeredTag = "triggered";

    /// <summary>The name of the theme the theme change test selects.</summary>
    private const string TestThemeName = "TestTheme";

    /// <summary>The color scheme of the theme the theme change test selects.</summary>
    private const string TestThemeColor = "Blue";

    /// <summary>The name of the action that begins the storyboard of the event trigger.</summary>
    private const string BeginName = "begin";

    /// <summary>The duration of the animation the event trigger begins, which is longer than the test.</summary>
    private const int AnimationSeconds = 100;

    /// <summary>The start of the animation the event trigger begins.</summary>
    private const double AnimationFrom = 10;

    /// <summary>A content element takes the theme style of its default style key when it is initialized, in the theme layer.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ThemeStyleIsTakenWhenTheElementIsInitialized()
    {
        var result = ThemeStyleLookupTests.ObserveWithThemes(static () =>
        {
            var probe = new ContentThemeProbe();
            var before = probe.Tag;
            probe.Initialize();
            return (before, probe.Tag, ThemeStyleLookupTests.SourceOf(probe, FrameworkContentElement.TagProperty));
        });
        await Assert.That(result.before).IsNull();
        await Assert.That((result.Tag, result.Item3)).IsEqualTo(((object)ThemedTag, BaseValueSource.DefaultStyle));
    }

    /// <summary>An implicit or an explicit application style comes before the theme style.</summary>
    /// <param name="local">Whether the application style is assigned to the element rather than found in its resources.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ApplicationStyleComesBeforeTheThemeStyle(bool local)
    {
        var result = ThemeStyleLookupTests.ObserveWithThemes(() =>
        {
            var probe = new ContentThemeProbe();
            var style = new Style(typeof(ContentThemeProbe));
            style.Setters.Add(new Setter(FrameworkContentElement.TagProperty, ApplicationTag));
            if (local)
            {
                probe.Style = style;
            }
            else
            {
                probe.Resources.Add(typeof(ContentThemeProbe), style);
            }

            probe.Initialize();
            return (probe.Tag, ThemeStyleLookupTests.SourceOf(probe, FrameworkContentElement.TagProperty));
        });
        await Assert.That(result).IsEqualTo((ApplicationTag, BaseValueSource.Style));
    }

    /// <summary>OverridesDefaultStyle removes the theme style, and clearing it restores it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OverridesDefaultStyleRemovesTheThemeStyle()
    {
        var result = ThemeStyleLookupTests.ObserveWithThemes(static () =>
        {
            var probe = new ContentThemeProbe();
            probe.Initialize();
            probe.OverridesDefaultStyle = true;
            var overridden = probe.Tag;
            probe.ClearValue(FrameworkContentElement.OverridesDefaultStyleProperty);
            return (overridden, probe.Tag);
        });
        await Assert.That(result.overridden).IsNull();
        await Assert.That(result.Tag).IsEqualTo(ThemedTag);
    }

    /// <summary>Changing the default style key selects the theme style of the new key; a key without a style leaves none.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DefaultStyleKeyChangeSelectsAnotherThemeStyle()
    {
        var result = ThemeStyleLookupTests.ObserveWithThemes(static () =>
        {
            var probe = new ContentThemeProbe();
            probe.Initialize();
            probe.SetKey(typeof(Decorator));
            var none = probe.Tag;
            probe.SetKey(typeof(ContentThemeProbe));
            return (none, probe.Tag);
        });
        await Assert.That(result.none).IsNull();
        await Assert.That(result.Tag).IsEqualTo(ThemedTag);
    }

    /// <summary>A theme change makes an initialized content element find its theme style again in the dictionary of the new theme.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ThemeChangeSelectsTheThemeStyleOfTheNewTheme()
    {
        var result = ThemeStyleLookupTests.ObserveWithThemes(static () =>
        {
            var probe = new ContentThemeProbe();
            probe.Initialize();
            var before = probe.Tag;
            ThemeStyleLookupTests.SelectTheme(TestThemeName, TestThemeColor);
            try
            {
                return (before, Changed: probe.Tag);
            }
            finally
            {
                ThemeStyleLookupTests.SelectTheme(null, null);
            }
        });
        await Assert.That(result.before).IsEqualTo(ThemedTag);
        await Assert.That(result.Changed).IsEqualTo(TestThemeTag);
    }

    /// <summary>A trigger of the theme style gives its value while its condition holds and takes it back when it stops holding.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ThemeTriggerEntersAndExits()
    {
        var result = ThemeStyleLookupTests.ObserveWithThemes(static () =>
        {
            var probe = new ContentThemeProbe();
            probe.Initialize();
            probe.SetMouseOver(true);
            var entered = (probe.Tag, ThemeStyleLookupTests.SourceOf(probe, FrameworkContentElement.TagProperty));
            probe.SetMouseOver(false);
            return (entered, exited: probe.Tag);
        });
        await Assert.That(result.entered).IsEqualTo((ContentThemeProbe.HotTag, BaseValueSource.DefaultStyle));
        await Assert.That(result.exited).IsEqualTo(ThemedTag);
    }

    /// <summary>A trigger of the theme style yields to the application style, and the trigger of the application style is above both.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ApplicationTriggerComesAfterTheThemeTrigger()
    {
        var result = ThemeStyleLookupTests.ObserveWithThemes(static () =>
        {
            var probe = new ContentThemeProbe();
            var style = new Style(typeof(ContentThemeProbe));
            style.Setters.Add(new Setter(FrameworkContentElement.TagProperty, ApplicationTag));
            style.Triggers.Add(new Trigger { Property = ContentElement.IsMouseOverProperty, Value = true, Setters = { new Setter(FrameworkContentElement.TagProperty, TriggeredTag) } });
            probe.Style = style;
            probe.Initialize();
            var idle = probe.Tag;
            probe.SetMouseOver(true);
            var over = (probe.Tag, ThemeStyleLookupTests.SourceOf(probe, FrameworkContentElement.TagProperty));
            probe.SetMouseOver(false);
            return (idle, over, left: probe.Tag);
        });
        await Assert.That(result.idle).IsEqualTo(ApplicationTag);
        await Assert.That(result.over).IsEqualTo((TriggeredTag, BaseValueSource.StyleTrigger));
        await Assert.That(result.left).IsEqualTo(ApplicationTag);
    }

    /// <summary>A property trigger of a style applies to a content element, and ends with the style.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PropertyTriggerAppliesAndEndsWithTheStyle()
    {
        var result = ThemeStyleLookupTests.ObserveWithThemes(static () =>
        {
            var trigger = new Trigger { Property = ContentElement.IsEnabledProperty, Value = false, Setters = { new Setter(FrameworkContentElement.TagProperty, TriggeredTag) } };
            var probe = new ContentThemeProbe { Style = CreateStyle(trigger) };
            probe.Initialize();
            var enabled = probe.Tag;
            probe.IsEnabled = false;
            var disabled = probe.Tag;
            probe.Style = new(typeof(ContentThemeProbe));
            return (enabled, disabled, replaced: probe.Tag);
        });
        await Assert.That(result.enabled).IsEqualTo(ApplicationTag);
        await Assert.That(result.disabled).IsEqualTo(TriggeredTag);
        await Assert.That(result.replaced).IsEqualTo(ThemedTag);
    }

    /// <summary>A multi trigger applies only while all its conditions hold.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MultiTriggerNeedsAllConditions()
    {
        var result = ThemeStyleLookupTests.ObserveWithThemes(static () =>
        {
            var trigger = new MultiTrigger { Setters = { new Setter(FrameworkContentElement.TagProperty, TriggeredTag) } };
            trigger.Conditions.Add(new(ContentElement.IsEnabledProperty, false));
            trigger.Conditions.Add(new(ContentElement.FocusableProperty, true));
            var probe = new ContentThemeProbe { Style = CreateStyle(trigger) };
            probe.Initialize();
            probe.IsEnabled = false;
            var one = probe.Tag;
            probe.Focusable = true;
            var both = probe.Tag;
            probe.IsEnabled = true;
            return (one, both, left: probe.Tag);
        });
        await Assert.That(result).IsEqualTo((ApplicationTag, TriggeredTag, ApplicationTag));
    }

    /// <summary>A data trigger follows its binding, which finds the data context of the content element.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DataTriggerFollowsTheDataContext()
    {
        var result = ThemeStyleLookupTests.ObserveWithThemes(static () =>
        {
            var trigger = new DataTrigger { Binding = new Binding("Flag"), Value = true, Setters = { new Setter(FrameworkContentElement.TagProperty, TriggeredTag) } };
            var probe = new ContentThemeProbe { Style = CreateStyle(trigger) };
            probe.Initialize();
            var source = new Source();
            probe.DataContext = source;
            var off = probe.Tag;
            source.Flag = true;
            var on = probe.Tag;
            probe.DataContext = new Source();
            return (off, on, other: probe.Tag);
        });
        await Assert.That(result).IsEqualTo((ApplicationTag, TriggeredTag, ApplicationTag));
    }

    /// <summary>A multi data trigger with a binding relative to the element evaluates it for the content element.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MultiDataTriggerReadsTheContentElementItself()
    {
        var result = ThemeStyleLookupTests.ObserveWithThemes(static () =>
        {
            var trigger = new MultiDataTrigger { Setters = { new Setter(FrameworkContentElement.TagProperty, TriggeredTag) } };
            trigger.Conditions.Add(new(new Binding { RelativeSource = new(RelativeSourceMode.Self), Path = new(ContentElement.IsEnabledProperty) }, false));
            trigger.Conditions.Add(new(new Binding("Flag"), true));
            var probe = new ContentThemeProbe { Style = CreateStyle(trigger), DataContext = new Source { Flag = true } };
            probe.Initialize();
            var enabled = probe.Tag;
            probe.IsEnabled = false;
            return (enabled, disabled: probe.Tag);
        });
        await Assert.That(result).IsEqualTo((ApplicationTag, TriggeredTag));
    }

    /// <summary>An event trigger of a style runs its actions when the routed event reaches the content element.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task EventTriggerRunsItsActions()
    {
        var result = ThemeStyleLookupTests.ObserveWithThemes(static () =>
        {
            var animation = new DoubleAnimation(AnimationFrom, AnimationFrom + AnimationFrom, new Duration(TimeSpan.FromSeconds(AnimationSeconds)));
            Storyboard.SetTargetProperty(animation, new(TextElement.FontSizeProperty));
            var storyboard = new Storyboard();
            storyboard.Children.Add(animation);
            var trigger = new EventTrigger { RoutedEvent = ContentElement.GotFocusEvent };
            trigger.Actions.Add(new BeginStoryboard { Storyboard = storyboard, Name = BeginName });
            var style = new Style(typeof(Run));
            style.Triggers.Add(trigger);
            var run = new Run("text") { Style = style };
            _ = new Paragraph(run);
            var find = typeof(BeginStoryboard).GetMethod("FindStoryboard", BindingFlags.Static | BindingFlags.NonPublic)!;
            var before = find.Invoke(null, [run, BeginName]);
            run.RaiseEvent(new(ContentElement.GotFocusEvent));
            return (before, after: find.Invoke(null, [run, BeginName]));
        });
        await Assert.That(result.before).IsNull();
        await Assert.That(result.after).IsNotNull();
    }

    /// <summary>Creates a style of the probe with a setter for the tag and a trigger.</summary>
    /// <param name="trigger">The trigger.</param>
    /// <returns>The style.</returns>
    private static Style CreateStyle(TriggerBase trigger)
    {
        var style = new Style(typeof(ContentThemeProbe));
        style.Setters.Add(new Setter(FrameworkContentElement.TagProperty, ApplicationTag));
        style.Triggers.Add(trigger);
        return style;
    }

    /// <summary>A data context with a flag.</summary>
    private sealed class Source : INotifyPropertyChanged
    {
        /// <summary>Occurs when the flag changes.</summary>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets a value indicating whether the flag is set.</summary>
        public bool Flag
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Flag)));
            }
        }
    }
}
#endif

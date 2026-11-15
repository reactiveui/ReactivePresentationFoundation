// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Data;
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the triggers of styles and templates run their enter actions when they become active and their exit actions when they stop being active.</summary>
public sealed class TriggerEnterExitActionTests
{
    /// <summary>The name of the storyboard an enter action begins.</summary>
    private const string Enter = "enter";

    /// <summary>The name of the storyboard an exit action begins.</summary>
    private const string Exit = "exit";

    /// <summary>The name of a part of a template.</summary>
    private const string PartName = "Part";

    /// <summary>The opacity the storyboards animate to.</summary>
    private const double Faded = 0.25;

    /// <summary>Verifies a style trigger runs its enter actions when it becomes active and its exit actions when it stops being active.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StyleTriggerRunsEnterAndExitActions()
    {
        var trigger = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        AddActions(trigger, null);
        var style = new Style(typeof(Border));
        style.Triggers.Add(trigger);
        var border = new Border { Style = style };
        _ = border.Opacity;
        var initial = (Began(border, Enter), Began(border, Exit));

        border.IsEnabled = false;
        var entered = (Began(border, Enter), Began(border, Exit));
        border.IsEnabled = true;
        var exited = Began(border, Exit);

        await Assert.That(initial).IsEqualTo((false, false));
        await Assert.That(entered).IsEqualTo((true, false));
        await Assert.That(exited).IsTrue();
    }

    /// <summary>Verifies a trigger that is already active when its style is applied runs its enter actions, and not its exit actions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ActiveTriggerRunsEnterActionsWhenApplied()
    {
        var trigger = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        AddActions(trigger, null);
        var style = new Style(typeof(Border));
        style.Triggers.Add(trigger);
        var border = new Border { IsEnabled = false, Style = style };
        _ = border.Opacity;
        var applied = (Began(border, Enter), Began(border, Exit));

        await Assert.That(applied).IsEqualTo((true, false));
    }

    /// <summary>Verifies a data trigger runs its actions as its binding changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DataTriggerRunsEnterAndExitActions()
    {
        var trigger = new DataTrigger { Binding = new Binding { RelativeSource = new(RelativeSourceMode.Self), Path = new(FrameworkElement.TagProperty) }, Value = Enter };
        AddActions(trigger, null);
        var style = new Style(typeof(Border));
        style.Triggers.Add(trigger);
        var border = new Border { Style = style };
        _ = border.Opacity;

        border.Tag = Enter;
        var entered = (Began(border, Enter), Began(border, Exit));
        border.Tag = Exit;
        var exited = Began(border, Exit);

        await Assert.That(entered).IsEqualTo((true, false));
        await Assert.That(exited).IsTrue();
    }

    /// <summary>Verifies an action of a template trigger animates the part of the template its storyboard names.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TemplateTriggerActionAnimatesANamedPart()
    {
        var trigger = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        AddActions(trigger, PartName);
        var template = new ControlTemplate(typeof(Button)) { Factory = CreatePart };
        template.Triggers.Add(trigger);
        var button = new Button { Template = template };
        _ = button.ApplyTemplate();
        var part = (Border)template.FindName(PartName, button)!;
        var initial = (Began(button, Enter), part.HasAnimatedProperties);

        button.IsEnabled = false;
        var entered = (Began(button, Enter), part.HasAnimatedProperties, button.HasAnimatedProperties);

        await Assert.That(initial).IsEqualTo((false, false));
        await Assert.That(entered).IsEqualTo((true, true, false));
    }

    /// <summary>Builds a template tree with one named part.</summary>
    /// <param name="owner">The templated control.</param>
    /// <returns>The part.</returns>
    private static Border CreatePart(Control owner)
    {
        var part = new Border { Name = PartName };
        var names = new NameScope();
        NameScope.SetNameScope(part, names);
        names.RegisterName(PartName, part);
        return part;
    }

    /// <summary>Gives a trigger an enter action and an exit action that each begin a named storyboard fading its target.</summary>
    /// <param name="trigger">The trigger.</param>
    /// <param name="targetName">The name of the element the storyboards animate, or null for the element the trigger applies to.</param>
    private static void AddActions(TriggerBase trigger, string? targetName)
    {
        trigger.EnterActions.Add(new BeginStoryboard { Name = Enter, Storyboard = CreateFade(targetName) });
        trigger.ExitActions.Add(new BeginStoryboard { Name = Exit, Storyboard = CreateFade(targetName) });
    }

    /// <summary>Creates a storyboard that fades its target.</summary>
    /// <param name="targetName">The name of the target, or null for the element the storyboard is begun for.</param>
    /// <returns>The storyboard.</returns>
    private static Storyboard CreateFade(string? targetName)
    {
        var animation = new DoubleAnimation { To = Faded, Duration = TimeSpan.FromSeconds(1) };
        Storyboard.SetTargetProperty(animation, new(UIElement.OpacityProperty));
        if (targetName is not null)
        {
            Storyboard.SetTargetName(animation, targetName);
        }

        var storyboard = new Storyboard();
        storyboard.Children.Add(animation);
        return storyboard;
    }

    /// <summary>Tells whether a named begin action has begun its storyboard for an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="name">The name of the begin action.</param>
    /// <returns>Whether the storyboard was begun.</returns>
    private static bool Began(FrameworkElement element, string name) =>
        typeof(BeginStoryboard).GetMethod("FindStoryboard", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [element, name]) is not null;
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies MultiTrigger conditions retain and observe actual template source identities.</summary>
[NotInParallel]
public sealed class NamedConditionSourceTests
{
    /// <summary>The condition activation value.</summary>
    private const double ActiveHeight = 10;

    /// <summary>The ordinary template width.</summary>
    private const double OrdinaryWidth = 20;

    /// <summary>The triggered template width.</summary>
    private const double ActiveWidth = 40;

    /// <summary>The first named template source.</summary>
    private const string FirstSourceName = "first";

    /// <summary>Self and two named children sharing a property form one reactive conjunction.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SelfAndTwoChildrenToggleAndRestoreConjunction()
    {
        var first = new Border { Name = FirstSourceName };
        var second = new Border { Name = "second" };
        var root = new StackPanel();
        _ = root.Children.Add(first);
        _ = root.Children.Add(second);
        var template = CreateTemplate(root, null);
        var trigger = (MultiTrigger)template.Triggers[0];
        trigger.Conditions.Add(CreateCondition(FirstSourceName));
        trigger.Conditions.Add(CreateCondition(nameof(second)));
        var control = new Control { Style = CreateStyle(), Template = template };
        _ = control.ApplyTemplate();
        control.Height = ActiveHeight;
        first.Height = ActiveHeight;
        var partial = control.Width;
        second.Height = ActiveHeight;
        var complete = control.Width;
        first.Height = 0;
        var restored = control.Width;
        first.Height = ActiveHeight;
        var reactivated = control.Width;
        control.Height = 0;
        await Assert.That(partial).IsEqualTo(OrdinaryWidth);
        await Assert.That(complete).IsEqualTo(ActiveWidth);
        await Assert.That(restored).IsEqualTo(OrdinaryWidth);
        await Assert.That(reactivated).IsEqualTo(ActiveWidth);
        await Assert.That(control.Width).IsEqualTo(OrdinaryWidth);
    }

    /// <summary>Missing and explicitly empty names fail rather than observing self.</summary>
    /// <param name="name">The unavailable explicit source name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("missing")]
    [Arguments("")]
    public async Task MissingAndEmptyNamesFail(string name)
    {
        var control = new Control { Style = CreateStyle(), Height = ActiveHeight, Template = CreateTemplate(new Border(), name) };
        var failure = Capture(() => control.ApplyTemplate());
        control.Template = null;
        var later = Capture(() => control.Height = 0);
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(failure!.Message).Contains("Template source");
        await Assert.That(later).IsNull();
    }

    /// <summary>Ordinary styles reject every explicit property condition source.</summary>
    /// <param name="name">The declared source name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(FirstSourceName)]
    [Arguments("")]
    public async Task OrdinaryStyleRejectsNamedCondition(string name)
    {
        var style = new Style(typeof(Control));
        var trigger = new MultiTrigger();
        trigger.Conditions.Add(CreateCondition(name));
        style.Triggers.Add(trigger);
        var failure = Capture(style.Seal);
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(failure!.Message).Contains("Named trigger sources");
    }

    /// <summary>Registration changes cannot make matching read a different object than observation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NameReplacementRetainsObservedIdentity()
    {
        var source = new Border();
        var replacement = new Border { Height = ActiveHeight };
        var root = new Border();
        var scope = new NameScope();
        NameScope.SetNameScope(root, scope);
        scope.RegisterName(FirstSourceName, source);
        var control = new Control { Style = CreateStyle(), Template = CreateTemplate(root, FirstSourceName) };
        _ = control.ApplyTemplate();
        scope.UnregisterName(FirstSourceName);
        scope.RegisterName(FirstSourceName, replacement);
        source.Height = ActiveHeight;
        var active = control.Width;
        source.Height = 0;
        await Assert.That(active).IsEqualTo(ActiveWidth);
        await Assert.That(control.Width).IsEqualTo(OrdinaryWidth);
    }

    /// <summary>Retired template conditions cannot publish after their named source changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TemplateReplacementRetiresNamedConditions()
    {
        var first = new Border { Name = FirstSourceName, Height = ActiveHeight };
        var control = new Control { Style = CreateStyle(), Template = CreateTemplate(first, FirstSourceName) };
        _ = control.ApplyTemplate();
        var initial = control.Width;
        var second = new Border { Name = FirstSourceName };
        control.Template = CreateTemplate(second, FirstSourceName);
        _ = control.ApplyTemplate();
        first.Height = 0;
        first.Height = ActiveHeight;
        var retired = control.Width;
        second.Height = ActiveHeight;
        await Assert.That(initial).IsEqualTo(ActiveWidth);
        await Assert.That(retired).IsEqualTo(OrdinaryWidth);
        await Assert.That(control.Width).IsEqualTo(ActiveWidth);
        await Assert.That(first.TemplatedParent).IsNull();
    }

    /// <summary>Creates an actual template using one named or self condition.</summary>
    /// <param name="root">The template root.</param>
    /// <param name="name">The optional condition source.</param>
    /// <returns>The template definition.</returns>
    private static ControlTemplate CreateTemplate(FrameworkElement root, string? name)
    {
        var template = new ControlTemplate(typeof(Control)) { Factory = _ => root };
        var trigger = new MultiTrigger();
        trigger.Conditions.Add(CreateCondition(name));
        trigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, ActiveWidth));
        template.Triggers.Add(trigger);
        return template;
    }

    /// <summary>Supplies the ordinary value restored after a template condition stops matching.</summary>
    /// <returns>The ordinary container style.</returns>
    private static Style CreateStyle()
    {
        var style = new Style(typeof(Control));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, OrdinaryWidth));
        return style;
    }

    /// <summary>Creates one property condition using the shared activation value.</summary>
    /// <param name="name">The optional source name.</param>
    /// <returns>The condition definition.</returns>
    private static Condition CreateCondition(string? name) => new() { SourceName = name, Property = FrameworkElement.HeightProperty, Value = ActiveHeight };

    /// <summary>Captures the original failure from a real public operation.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The original failure or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies automatic validation visual states for controls.</summary>
[NotInParallel]
public sealed class ValidationVisualStateTests
{
    /// <summary>The state selected for a valid control.</summary>
    private const string Valid = "Valid";

    /// <summary>The state selected for an invalid focused control.</summary>
    private const string InvalidFocused = "InvalidFocused";

    /// <summary>The state selected for an invalid unfocused control.</summary>
    private const string InvalidUnfocused = "InvalidUnfocused";

    /// <summary>Validation and keyboard focus changes each select the corresponding state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValidationAndFocusChangesSelectStates()
    {
        _ = Keyboard.Focus(null);
        var control = new Control();
        var group = AddStates(control);
        var expression = control.SetBinding(FrameworkElement.TagProperty, new Binding { Source = "value" });
        Validation.MarkInvalid(expression, new(new ExceptionValidationRule(), expression));
        var invalid = group.CurrentState?.Name;
        var focused = control.Focus();
        var invalidFocused = group.CurrentState?.Name;
        _ = Keyboard.Focus(null);
        var invalidUnfocused = group.CurrentState?.Name;
        Validation.ClearInvalid(expression);
        var valid = group.CurrentState?.Name;
        await Assert.That(invalid).IsEqualTo(InvalidUnfocused);
        await Assert.That(focused).IsTrue();
        await Assert.That(invalidFocused).IsEqualTo(InvalidFocused);
        await Assert.That(invalidUnfocused).IsEqualTo(InvalidUnfocused);
        await Assert.That(valid).IsEqualTo(Valid);
    }

    /// <summary>Applying a template reflects an error that existed before its state groups were created.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ApplyingTemplateSelectsExistingValidationState()
    {
        var root = new Border();
        var group = AddStates(root);
        var control = new Control();
        var expression = control.SetBinding(FrameworkElement.TagProperty, new Binding { Source = "value" });
        Validation.MarkInvalid(expression, new(new ExceptionValidationRule(), expression));
        control.Template = new(typeof(Control)) { Factory = _ => root };
        var applied = control.ApplyTemplate();
        var invalid = group.CurrentState?.Name;
        Validation.ClearInvalid(expression);
        await Assert.That(applied).IsTrue();
        await Assert.That(invalid).IsEqualTo(InvalidUnfocused);
        await Assert.That(group.CurrentState?.Name).IsEqualTo(Valid);
    }

    /// <summary>Adds a complete validation state group to the specified element.</summary>
    /// <param name="root">The state group owner.</param>
    /// <returns>The attached group.</returns>
    private static VisualStateGroup AddStates(FrameworkElement root)
    {
        VisualStateGroup group = new() { Name = "ValidationStates" };
        _ = group.States.Add(new VisualState { Name = Valid });
        _ = group.States.Add(new VisualState { Name = InvalidFocused });
        _ = group.States.Add(new VisualState { Name = InvalidUnfocused });
        _ = VisualStateManager.GetVisualStateGroups(root).Add(group);
        return group;
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Input;
using static RPF.Presentation.Tests.KeyboardNavigationFixtures;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies the keyboard cues and the focus visual as WPF switches them: Alt turns the cues on for the root of the source, pointer input
/// turns them and the focus visual off, and the system setting keeps them on.
/// </summary>
[NotInParallel]
[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed class KeyboardNavigationCuesTests
{
    /// <summary>Clears focus and the override of the focus visual before and after a test, which share the keyboard state of the thread.</summary>
    [Before(Test)]
    [After(Test)]
    public void Reset()
    {
        _ = Keyboard.Focus(null);
        SetAlwaysShowFocusVisual(false);
    }

    /// <summary>ProcessInput of WPF: the key down of Alt enables the keyboard cues on the root of the source of the key, which its descendants inherit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AltKeyDownShowsTheKeyboardCuesOnTheRootAndTheirDescendantsInheritThem()
    {
        var panel = new StackPanel();
        var button = Stack(panel);
        _ = Arrange(panel);
        _ = button.Focus();
        var before = ShowsKeyboardCues(button);

        _ = Press(button, Key.LeftAlt);

        await Assert.That(before).IsFalse();
        await Assert.That(ShowsKeyboardCues(panel)).IsTrue();
        await Assert.That(ShowsKeyboardCues(button)).IsTrue();
    }

    /// <summary>ProcessInput of WPF: the cues of Alt are for the key down only when the key was not handled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AHandledAltKeyDownDoesNotShowTheKeyboardCues()
    {
        var panel = new StackPanel();
        var button = Stack(panel);
        _ = Arrange(panel);
        _ = button.Focus();
        button.KeyDown += static (_, e) => e.Handled = true;

        _ = Press(button, Key.LeftAlt);

        await Assert.That(ShowsKeyboardCues(panel)).IsFalse();
    }

    /// <summary>The raw UI state of Windows: pointer input hides the keyboard cues that Alt showed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PointerInputHidesTheKeyboardCues()
    {
        var panel = new StackPanel();
        var button = Stack(panel);
        _ = Arrange(panel);
        _ = button.Focus();
        _ = Press(button, Key.LeftAlt);
        var shown = ShowsKeyboardCues(panel);

        button.DispatchPointerPressed(new(1, 1));

        await Assert.That(shown).IsTrue();
        await Assert.That(ShowsKeyboardCues(panel)).IsFalse();
    }

    /// <summary>SystemParameters.KeyboardCues of WPF: the setting of the platform, which the source of the metrics supplies, keeps the cues on.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheSystemSettingKeepsTheKeyboardCuesOn()
    {
        var source = new FakeMetricsSource { [SystemMetric.KeyboardCues] = 1 };
        var panel = new StackPanel();
        var button = Stack(panel);
        _ = Arrange(panel);
        bool setting;
        bool shown;
        try
        {
            PresentationRuntime.SystemMetricsSource = source;
            setting = SystemParameters.KeyboardCues;
            shown = ShowsKeyboardCuesEffectively(button);
        }
        finally
        {
            PresentationRuntime.SystemMetricsSource = null;
        }

        await Assert.That(setting).IsTrue();
        await Assert.That(shown).IsTrue();
    }

    /// <summary>SystemParameters.KeyboardCues of WPF: without a platform setting the cues follow the input device.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WithoutAPlatformSettingTheKeyboardCuesAreOff()
    {
        var source = new FakeMetricsSource();
        bool setting;
        try
        {
            PresentationRuntime.SystemMetricsSource = source;
            setting = SystemParameters.KeyboardCues;
        }
        finally
        {
            PresentationRuntime.SystemMetricsSource = null;
        }

        await Assert.That(setting).IsFalse();
    }

    /// <summary>ShowFocusVisual of WPF: the focus visual of the element that got focus is shown when the keyboard is the device used last.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FocusVisualIsShownForFocusThatTheKeyboardMoved()
    {
        var panel = new StackPanel();
        var first = Stack(panel);
        var second = Stack(panel);
        second.FocusVisualStyle = new(typeof(Control));
        _ = Arrange(panel);
        _ = first.Focus();

        _ = Press(first, Key.Tab);

        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(second);
        await Assert.That(((IFocusVisualProvider)second).CreateFocusVisual()).IsNotNull();
    }

    /// <summary>ShowFocusVisual of WPF: focus that moved while the mouse was used last shows no focus visual.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FocusVisualIsNotShownForFocusThatTheMouseMoved()
    {
        var panel = new StackPanel();
        var first = Stack(panel);
        var second = Stack(panel);
        second.FocusVisualStyle = new(typeof(Control));
        _ = Arrange(panel);
        _ = first.Focus();

        second.DispatchPointerPressed(new(1, 1));

        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(second);
        await Assert.That(((IFocusVisualProvider)second).CreateFocusVisual()).IsNull();
    }

    /// <summary>AlwaysShowFocusVisual of WPF: with the system setting the focus visual is shown for focus that the mouse moved as well.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FocusVisualIsShownForFocusThatTheMouseMovedWhenTheSystemAsksForIt()
    {
        var panel = new StackPanel();
        var first = Stack(panel);
        var second = Stack(panel);
        second.FocusVisualStyle = new(typeof(Control));
        _ = Arrange(panel);
        _ = first.Focus();
        SetAlwaysShowFocusVisual(true);

        second.DispatchPointerPressed(new(1, 1));

        await Assert.That(((IFocusVisualProvider)second).CreateFocusVisual()).IsNotNull();
    }

    /// <summary>The raw UI state of Windows: pointer input on the focused element hides its focus visual, which only keyboard input shows again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PointerInputHidesTheFocusVisualOfTheFocusedElement()
    {
        var panel = new StackPanel();
        var first = Stack(panel);
        _ = Stack(panel);
        first.FocusVisualStyle = new(typeof(Control));
        _ = Arrange(panel);
        _ = Press(first, Key.A);
        _ = first.Focus();
        var shown = ((IFocusVisualProvider)first).CreateFocusVisual();

        first.DispatchPointerPressed(new(1, 1));
        var hidden = ((IFocusVisualProvider)first).CreateFocusVisual();
        _ = Press(first, Key.Right);
        var shownAgain = ((IFocusVisualProvider)first).CreateFocusVisual();

        await Assert.That(shown).IsNotNull();
        await Assert.That(hidden).IsNull();
        await Assert.That(shownAgain).IsNotNull();
    }
}

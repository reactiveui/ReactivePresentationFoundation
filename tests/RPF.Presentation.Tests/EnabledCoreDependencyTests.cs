// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies local enabled coercion through the native derived implementation hook.</summary>
[NotInParallel]
public sealed class EnabledCoreDependencyTests
{
    /// <summary>The arranged width of each input target.</summary>
    private const double Width = 100;

    /// <summary>The arranged height of each input target.</summary>
    private const double Height = 30;

    /// <summary>A pointer position inside each arranged input target.</summary>
    private static readonly Point Inside = new(20, 10);

    /// <summary>Explicit recoercion applies the derived gate without introducing a local value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitRecoercionGatesDefaultAndPublishesEffectiveChanges()
    {
        var element = new GatedElement();
        var transitions = new List<string>();
        element.IsEnabledChanged += (sender, args) => transitions.Add($"{ReferenceEquals(sender, element)}:{args.OldValue}:{args.NewValue}:{element.IsEnabled}");
        element.Allow = false;
        element.CoerceValue(UIElement.IsEnabledProperty);
        var blocked = element.IsEnabled;
        element.CoerceValue(UIElement.IsEnabledProperty);
        var localValue = element.ReadLocalValue(UIElement.IsEnabledProperty);
        element.Allow = true;
        element.CoerceValue(UIElement.IsEnabledProperty);
        var restored = element.IsEnabled;

        await Assert.That(blocked).IsFalse();
        await Assert.That(localValue).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(restored).IsTrue();
        await Assert.That(string.Join(",", transitions)).IsEqualTo("True:True:False:False,True:False:True:True");
    }

    /// <summary>A local false request bypasses the gate while local true stays preserved when coerced.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LocalFalseShortCircuitsCoreAndBlockedTrueRetainsRequest()
    {
        var element = new GatedElement { IsEnabled = false };
        var readsBefore = element.CoreReads;
        element.Allow = false;
        element.CoerceValue(UIElement.IsEnabledProperty);
        var readsAfterFalse = element.CoreReads;
        var disabledByRequest = element.IsEnabled;
        element.IsEnabled = true;
        var blockedTrue = element.IsEnabled;
        var requestedTrue = element.ReadLocalValue(UIElement.IsEnabledProperty);
        element.Allow = true;
        var beforeRecoercion = element.IsEnabled;
        element.CoerceValue(UIElement.IsEnabledProperty);
        var restored = element.IsEnabled;

        await Assert.That(readsAfterFalse).IsEqualTo(readsBefore);
        await Assert.That(disabledByRequest).IsFalse();
        await Assert.That(blockedTrue).IsFalse();
        await Assert.That((bool)requestedTrue).IsTrue();
        await Assert.That(beforeRecoercion).IsFalse();
        await Assert.That(restored).IsTrue();
    }

    /// <summary>Coercion cancels a held gesture and later restores the unchanged local request.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DerivedGatePreservesRequestedValueAndCancelsHeldButton()
    {
        var button = new GatedButton { IsEnabled = true };
        ArrangeTarget(button);
        var clicks = 0;
        button.Click += (_, _) => clicks++;
        button.DispatchPointerPressed(Inside);
        var held = button.IsPressed;
        button.Allow = false;
        var enabledWhileBlocked = button.IsEnabled;
        var pressedWhileBlocked = button.IsPressed;
        var localRequest = (bool)button.ReadLocalValue(UIElement.IsEnabledProperty);
        button.DispatchPointerReleased(Inside);
        var canceledClicks = clicks;
        button.Allow = true;
        var restored = button.IsEnabled;
        Activate(button);
        _ = Keyboard.Focus(null);

        await Assert.That(held).IsTrue();
        await Assert.That(enabledWhileBlocked).IsFalse();
        await Assert.That(pressedWhileBlocked).IsFalse();
        await Assert.That(localRequest).IsTrue();
        await Assert.That(canceledClicks).IsEqualTo(0);
        await Assert.That(restored).IsTrue();
        await Assert.That(clicks).IsEqualTo(1);
    }

    /// <summary>Real routed command eligibility composes with the derived gate and local false request.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ButtonCoreComposesWithRealRoutedCommandEligibility()
    {
        var command = new RoutedCommand("Gate", typeof(EnabledCoreDependencyTests));
        var button = new GatedButton();
        var canExecute = false;
        var executed = 0;
        _ = button.CommandBindings.Add(new(command, (_, _) => executed++, (_, e) => e.CanExecute = canExecute));
        button.Command = command;
        var commandDisabled = button.IsEnabled;
        button.Allow = false;
        button.Allow = true;
        var commandStillDisabled = button.IsEnabled;
        canExecute = true;
        Requery(button);
        var commandEnabled = button.IsEnabled;
        button.Allow = false;
        var derivedDisabled = button.IsEnabled;
        button.Allow = true;
        button.IsEnabled = false;
        button.Allow = false;
        button.Allow = true;
        var requestedFalse = button.IsEnabled;
        var localRequest = (bool)button.ReadLocalValue(UIElement.IsEnabledProperty);
        button.ClearValue(UIElement.IsEnabledProperty);
        var restored = button.IsEnabled;
        ArrangeTarget(button);
        Activate(button);
        button.Command = null;
        _ = Keyboard.Focus(null);

        await Assert.That(commandDisabled).IsFalse();
        await Assert.That(commandStillDisabled).IsFalse();
        await Assert.That(commandEnabled).IsTrue();
        await Assert.That(derivedDisabled).IsFalse();
        await Assert.That(requestedFalse).IsFalse();
        await Assert.That(localRequest).IsFalse();
        await Assert.That(restored).IsTrue();
        await Assert.That(executed).IsEqualTo(1);
    }

    /// <summary>MenuItem inherits the same virtual coercion path and activates only when both gates permit it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MenuCoreCombinesCommandAndDerivedEligibility()
    {
        var command = new RoutedCommand("MenuGate", typeof(EnabledCoreDependencyTests));
        var menu = new GatedMenuItem();
        var canExecute = true;
        var executed = 0;
        _ = menu.CommandBindings.Add(new(command, (_, _) => executed++, (_, e) => e.CanExecute = canExecute));
        menu.Command = command;
        ArrangeTarget(menu);
        menu.Allow = false;
        var derivedDisabled = menu.IsEnabled;
        Activate(menu);
        var blockedExecutions = executed;
        menu.Allow = true;
        var enabled = menu.IsEnabled;
        Activate(menu);
        canExecute = false;
        Requery(menu);
        var commandDisabled = menu.IsEnabled;
        menu.Allow = false;
        menu.Allow = true;
        var commandStillDisabled = menu.IsEnabled;
        Activate(menu);
        menu.Command = null;
        _ = Keyboard.Focus(null);

        await Assert.That(derivedDisabled).IsFalse();
        await Assert.That(blockedExecutions).IsEqualTo(0);
        await Assert.That(enabled).IsTrue();
        await Assert.That(commandDisabled).IsFalse();
        await Assert.That(commandStillDisabled).IsFalse();
        await Assert.That(executed).IsEqualTo(1);
    }

    /// <summary>Arranges an input target before portable pointer dispatch.</summary>
    /// <param name="target">The target to arrange.</param>
    private static void ArrangeTarget(UIElement target)
    {
        target.Measure(new(Width, Height));
        target.Arrange(new(0, 0, Width, Height));
    }

    /// <summary>Dispatches one complete portable pointer gesture.</summary>
    /// <param name="target">The arranged input target.</param>
    private static void Activate(UIElement target)
    {
        target.DispatchPointerPressed(Inside);
        target.DispatchPointerReleased(Inside);
    }

    /// <summary>Delivers the routed command's deferred eligibility notification.</summary>
    /// <param name="target">The command source whose dispatcher owns the notification.</param>
    private static void Requery(UIElement target)
    {
        CommandManager.InvalidateRequerySuggested();
        target.Dispatcher.Pump();
    }

    /// <summary>Exposes a manually refreshed implementation gate without command behavior.</summary>
    private sealed class GatedElement : UIElement
    {
        /// <summary>Gets or sets the implementation's current permission.</summary>
        public bool Allow { get; set; } = true;

        /// <summary>Gets the number of core evaluations.</summary>
        public int CoreReads { get; private set; }

        /// <inheritdoc/>
        protected override bool IsEnabledCore
        {
            get
            {
                CoreReads++;
                return base.IsEnabledCore && Allow;
            }
        }
    }

    /// <summary>Contributes a derived enabled constraint to button command eligibility.</summary>
    private sealed class GatedButton : Button
    {
        /// <summary>Stores the derived enabled contribution.</summary>
        private bool _allow = true;

        /// <summary>Gets or sets the derived contribution, refreshing effective enabled state after changes.</summary>
        public bool Allow
        {
            get => _allow;
            set
            {
                _allow = value;
                CoerceValue(IsEnabledProperty);
            }
        }

        /// <inheritdoc/>
        protected override bool IsEnabledCore => base.IsEnabledCore && _allow;
    }

    /// <summary>Contributes a derived enabled constraint to menu command eligibility.</summary>
    private sealed class GatedMenuItem : MenuItem
    {
        /// <summary>Stores the derived enabled contribution.</summary>
        private bool _allow = true;

        /// <summary>Gets or sets the derived contribution, refreshing effective enabled state after changes.</summary>
        public bool Allow
        {
            get => _allow;
            set
            {
                _allow = value;
                CoerceValue(IsEnabledProperty);
            }
        }

        /// <inheritdoc/>
        protected override bool IsEnabledCore => base.IsEnabledCore && _allow;
    }
}

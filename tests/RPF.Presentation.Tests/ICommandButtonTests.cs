// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies ordinary command execution, enabled coercion, and subscription ownership.</summary>
[NotInParallel]
public sealed class ICommandButtonTests
{
    /// <summary>The arranged button extent.</summary>
    private const double Extent = 40;

    /// <summary>The command parameter that permits execution.</summary>
    private const string AllowedParameter = "allowed";

    /// <summary>The command parameter that rejects execution.</summary>
    private const string RejectedParameter = "rejected";

    /// <summary>The worker notification count used to verify coalescing.</summary>
    private const int NotificationCount = 20;

    /// <summary>The initial command query plus one settling query.</summary>
    private const int SettlingQueryCount = 2;

    /// <summary>The ordered parameters expected from the shared command sources.</summary>
    private static readonly object?[] ExpectedSharedParameters = ["menu", AllowedParameter];

    /// <summary>The command source exposes the correct interface and executes after handled click events.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [SuppressMessage("Performance", "CA1859", Justification = "This scenario deliberately reads the command source through its WPF interface contract.")]
    public async Task ClickHandlersRunBeforeCommandWithCurrentParameter()
    {
        var order = new List<string>();
        var command = new RecordingCommand { OnExecute = _ => order.Add("execute") };
        var target = new UIElement();
        var button = new Button { Command = command, CommandParameter = RejectedParameter, CommandTarget = target };
        button.Click += (_, e) =>
        {
            order.Add("click");
            button.CommandParameter = AllowedParameter;
            e.Handled = true;
        };
        Activate(button);
        var source = (ICommandSource)button;
        var sourceCommand = source.Command;
        var sourceTarget = source.CommandTarget;
        var parameter = command.ExecutedParameters[0];
        _ = Keyboard.Focus(null);
        await Assert.That(order).IsEquivalentTo(["click", "execute"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(sourceCommand).IsSameReferenceAs(command);
        await Assert.That(sourceTarget).IsSameReferenceAs(target);
        await Assert.That(parameter).IsEqualTo(AllowedParameter);
    }

    /// <summary>A click handler replacing the command selects the replacement for execution.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClickHandlerCanReplaceTheCommandBeforeExecution()
    {
        var first = new RecordingCommand();
        var second = new RecordingCommand();
        var button = new Button { Command = first };
        button.Click += (_, _) => button.Command = second;
        Activate(button);
        var firstExecutions = first.ExecutedParameters.Count;
        var secondExecutions = second.ExecutedParameters.Count;
        var firstSubscribers = first.Subscribers;
        _ = Keyboard.Focus(null);
        await Assert.That(firstExecutions).IsEqualTo(0);
        await Assert.That(secondExecutions).IsEqualTo(1);
        await Assert.That(firstSubscribers).IsEqualTo(0);
    }

    /// <summary>Every ButtonBase-derived activation source invokes ordinary commands once.</summary>
    /// <param name="control">The concrete command source.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("Button")]
    [Arguments("RepeatButton")]
    [Arguments("ToggleButton")]
    [Arguments("CheckBox")]
    [Arguments("RadioButton")]
    public async Task ButtonDerivedControlsExecuteCommands(string control)
    {
        ButtonBase button = control switch
        {
            "RepeatButton" => new RepeatButton(),
            "ToggleButton" => new ToggleButton(),
            "CheckBox" => new CheckBox(),
            "RadioButton" => new RadioButton(),
            _ => new Button(),
        };
        var command = new RecordingCommand();
        button.Command = command;
        button.CommandParameter = AllowedParameter;
        Activate(button);
        var executions = command.ExecutedParameters.Count;
        var parameter = command.ExecutedParameters[0];
        _ = Keyboard.Focus(null);
        await Assert.That(executions).IsEqualTo(1);
        await Assert.That(parameter).IsEqualTo(AllowedParameter);
    }

    /// <summary>Command eligibility preserves explicit disabled values across notifications.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CanExecuteCoercionPreservesRequestedEnabledValue()
    {
        var command = new RecordingCommand { Allowed = false };
        var button = new Button { Command = command };
        var rejected = button.IsEnabled;
        button.IsEnabled = false;
        command.Allowed = true;
        command.RaiseCanExecuteChanged();
        var locallyDisabled = button.IsEnabled;
        button.IsEnabled = true;
        var enabled = button.IsEnabled;
        command.Allowed = false;
        command.RaiseCanExecuteChanged();
        var coerced = button.IsEnabled;
        button.Command = null;
        var cleared = button.IsEnabled;
        var subscribers = command.Subscribers;
        await Assert.That(rejected).IsFalse();
        await Assert.That(locallyDisabled).IsFalse();
        await Assert.That(enabled).IsTrue();
        await Assert.That(coerced).IsFalse();
        await Assert.That(cleared).IsTrue();
        await Assert.That(subscribers).IsEqualTo(0);
    }

    /// <summary>Coercion keeps an enabled binding active for later source updates.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CommandCoercionPreservesEnabledBinding()
    {
        var source = new UIElement { IsEnabled = true };
        var command = new RecordingCommand { Allowed = false };
        var button = new Button { Command = command };
        using var binding = button.SetBinding(UIElement.IsEnabledProperty, new Binding(nameof(UIElement.IsEnabled)) { Source = source });
        var rejected = button.IsEnabled;
        command.Allowed = true;
        command.RaiseCanExecuteChanged();
        var permitted = button.IsEnabled;
        source.IsEnabled = false;
        var sourceDisabled = button.IsEnabled;
        source.IsEnabled = true;
        var refreshed = button.IsEnabled;
        await Assert.That(rejected).IsFalse();
        await Assert.That(permitted).IsTrue();
        await Assert.That(sourceDisabled).IsFalse();
        await Assert.That(refreshed).IsTrue();
    }

    /// <summary>Changing the parameter or target immediately requeries execution eligibility.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ParameterAndTargetChangesRequeryEligibility()
    {
        var command = new RecordingCommand { Evaluate = static value => Equals(value, AllowedParameter) };
        var button = new Button { Command = command, CommandParameter = RejectedParameter };
        var rejected = button.IsEnabled;
        button.CommandParameter = AllowedParameter;
        var permitted = button.IsEnabled;
        var queriesBeforeTarget = command.Queries;
        button.CommandTarget = new UIElement();
        var targetQueries = command.Queries - queriesBeforeTarget;
        Activate(button);
        var parameter = command.ExecutedParameters[0];
        _ = Keyboard.Focus(null);
        await Assert.That(rejected).IsFalse();
        await Assert.That(permitted).IsTrue();
        await Assert.That(targetQueries).IsEqualTo(1);
        await Assert.That(parameter).IsEqualTo(AllowedParameter);
    }

    /// <summary>A command becoming ineligible cancels a held gesture and prevents release execution.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EligibilityChangeCancelsPressedGesture()
    {
        var command = new RecordingCommand();
        var button = new Button { Command = command };
        button.Arrange(new(0, 0, Extent, Extent));
        button.DispatchPointerPressed(new(1, 1));
        var pressed = button.IsPressed;
        command.Allowed = false;
        command.RaiseCanExecuteChanged();
        var canceled = !button.IsPressed;
        button.DispatchPointerReleased(new(1, 1));
        var executions = command.ExecutedParameters.Count;
        _ = Keyboard.Focus(null);
        await Assert.That(pressed).IsTrue();
        await Assert.That(canceled).IsTrue();
        await Assert.That(executions).IsEqualTo(0);
    }

    /// <summary>Worker notifications coalesce and evaluate only on the button's owning thread.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WorkerNotificationsCoalesceOnTheOwnerDispatcher()
    {
        var command = new RecordingCommand();
        var button = new Button { Command = command };
        var ownerThread = Environment.CurrentManagedThreadId;
        var initialQueries = command.Queries;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                command.Allowed = false;
                for (var index = 0; index < NotificationCount; index++)
                {
                    command.RaiseCanExecuteChanged();
                }
            }
            catch (InvalidOperationException error)
            {
                failure = error;
            }
        });
        thread.Start();
        thread.Join();
        var beforePump = button.IsEnabled;
        button.Dispatcher.Pump();
        var afterPump = button.IsEnabled;
        var queuedQueries = command.Queries - initialQueries;
        var queryThread = command.LastQueryThread;
        await Assert.That(failure).IsNull();
        await Assert.That(beforePump).IsTrue();
        await Assert.That(afterPump).IsFalse();
        await Assert.That(queuedQueries).IsEqualTo(1);
        await Assert.That(queryThread).IsEqualTo(ownerThread);
    }

    /// <summary>Replacing the command detaches its handler and ignores an already queued old notification.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacementDetachesOldCommandAndIgnoresQueuedNotification()
    {
        var first = new RecordingCommand();
        var second = new RecordingCommand();
        var button = new Button { Command = first };
        var thread = new Thread(() =>
        {
            first.Allowed = false;
            first.RaiseCanExecuteChanged();
        });
        thread.Start();
        thread.Join();
        button.Command = second;
        var queries = second.Queries;
        button.Dispatcher.Pump();
        var enabled = button.IsEnabled;
        var currentQueries = second.Queries;
        var oldSubscribers = first.Subscribers;
        var currentSubscribers = second.Subscribers;
        button.Command = null;
        var clearedSubscribers = second.Subscribers;
        await Assert.That(enabled).IsTrue();
        await Assert.That(currentQueries).IsEqualTo(queries);
        await Assert.That(oldSubscribers).IsEqualTo(0);
        await Assert.That(currentSubscribers).IsEqualTo(1);
        await Assert.That(clearedSubscribers).IsEqualTo(0);
    }

    /// <summary>A long-lived command does not retain an abandoned button and removes its dead subscriber on notification.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LongLivedCommandDoesNotRetainItsButton()
    {
        var command = new RecordingCommand();
        var owner = CreateAbandonedButton(command);
        CollectOwners();
        var alive = owner.TryGetTarget(out _);
        command.RaiseCanExecuteChanged();
        var subscribers = command.Subscribers;
        GC.KeepAlive(command);
        await Assert.That(alive).IsFalse();
        await Assert.That(subscribers).IsEqualTo(0);
    }

    /// <summary>A command event accessor that appends then throws cannot retain a partially installed subscriber.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedSubscriptionRemovesHandlerAndDisablesUntilReplacement()
    {
        var first = new RecordingCommand();
        var failing = new RecordingCommand { ThrowOnAdd = true };
        var replacement = new RecordingCommand();
        var button = new Button { Command = first };
        Exception? failure = null;
        try
        {
            button.Command = failing;
        }
        catch (InvalidOperationException error)
        {
            failure = error;
        }

        var firstSubscribers = first.Subscribers;
        var failedSubscribers = failing.Subscribers;
        var failedEnabled = button.IsEnabled;
        failing.RaiseCanExecuteChanged();
        button.CommandParameter = AllowedParameter;
        var stillDisabled = !button.IsEnabled;
        button.Command = replacement;
        var recovered = button.IsEnabled;
        button.Command = null;
        await Assert.That(failure).IsNotNull();
        await Assert.That(firstSubscribers).IsEqualTo(0);
        await Assert.That(failedSubscribers).IsEqualTo(0);
        await Assert.That(failedEnabled).IsFalse();
        await Assert.That(stillDisabled).IsTrue();
        await Assert.That(recovered).IsTrue();
    }

    /// <summary>A once-only notification during CanExecute receives a deferred settling query.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantNotificationRequeriesAfterOriginalQueryCompletes()
    {
        var command = new RecordingCommand();
        var notified = false;
        command.Evaluate = _ =>
        {
            var allowed = command.Allowed;
            if (!notified)
            {
                notified = true;
                command.Allowed = false;
                command.RaiseCanExecuteChanged();
            }

            return allowed;
        };
        var button = new Button { Command = command };
        var beforePump = button.IsEnabled;
        button.Dispatcher.Pump();
        var afterPump = button.IsEnabled;
        button.Command = null;
        await Assert.That(beforePump).IsTrue();
        await Assert.That(afterPump).IsFalse();
    }

    /// <summary>A command notifying on every query cannot create an endless dispatcher query loop.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelfNotifyingCommandUsesOneSettlingQuery()
    {
        var command = new RecordingCommand();
        command.Evaluate = _ =>
        {
            command.RaiseCanExecuteChanged();
            return true;
        };
        var button = new Button { Command = command };
        var initialQueries = command.Queries;
        button.Dispatcher.Pump();
        var settlingQueries = command.Queries - initialQueries;
        var enabled = button.IsEnabled;
        button.Command = null;
        await Assert.That(settlingQueries).IsEqualTo(1);
        await Assert.That(enabled).IsTrue();
    }

    /// <summary>A command that continually mutates its parameter fails closed after one settling query.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelfMutatingCommandQueryFailsClosedAfterOneSettlingPass()
    {
        var button = new Button();
        var command = new RecordingCommand
        {
            Evaluate = _ =>
            {
                button.CommandParameter = button.CommandParameter is int value ? value + 1 : 1;
                return true;
            },
        };
        button.Command = command;
        await Assert.That(command.Queries).IsEqualTo(SettlingQueryCount);
        await Assert.That(button.IsEnabled).IsFalse();
    }

    /// <summary>A reentrant command add accessor cannot retain a retired button subscription.</summary>
    /// <param name="throwAfterAdd">Whether the retired accessor also fails after insertion.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReentrantCommandAttachmentRemovesRetiredHandler(bool throwAfterAdd)
    {
        var button = new Button();
        var replacement = new RecordingCommand();
        var failure = new InvalidOperationException("attachment failure");
        var original = new RecordingCommand
        {
            OnSubscribe = () => button.Command = replacement,
            OnSubscribed = throwAfterAdd ? () => throw failure : null,
        };
        Exception? observed = null;
        try
        {
            button.Command = original;
        }
        catch (InvalidOperationException exception)
        {
            observed = exception;
        }

        var current = ReferenceEquals(button.Command, replacement) && button.IsEnabled && replacement.Subscribers == 1;
        var retired = original.Subscribers == 0;
        button.Command = null;
        await Assert.That(current).IsTrue();
        await Assert.That(retired).IsTrue();
        await Assert.That(replacement.Subscribers).IsEqualTo(0);
        await Assert.That(ReferenceEquals(observed, throwAfterAdd ? failure : null)).IsTrue();
    }

    /// <summary>One ordinary command coordinates menu and button eligibility and preserves both parameters.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SharedCommandCoordinatesMenuAndButtonSources()
    {
        var command = new RecordingCommand
        {
            Evaluate = static parameter => parameter is AllowedParameter or "menu",
        };
        var menuItem = new MenuItem { Command = command, CommandParameter = "menu" };
        var button = new Button { Command = command, CommandParameter = AllowedParameter };
        var shared = ReferenceEquals(menuItem.Command, button.Command);

        command.Allowed = false;
        command.Evaluate = parameter => command.Allowed && parameter is AllowedParameter or "menu";
        command.RaiseCanExecuteChanged();
        var disabledTogether = !menuItem.IsEnabled && !button.IsEnabled;
        menuItem.Arrange(new(0, 0, Extent, Extent));
        menuItem.DispatchPointerPressed(new(1, 1));
        menuItem.DispatchPointerReleased(new(1, 1));
        Activate(button);
        var disabledExecutions = command.ExecutedParameters.Count;

        command.Allowed = true;
        command.RaiseCanExecuteChanged();
        var enabledTogether = menuItem.IsEnabled && button.IsEnabled;
        menuItem.DispatchPointerPressed(new(1, 1));
        menuItem.DispatchPointerReleased(new(1, 1));
        Activate(button);
        _ = Keyboard.Focus(null);

        await Assert.That(shared).IsTrue();
        await Assert.That(disabledTogether).IsTrue();
        await Assert.That(disabledExecutions).IsEqualTo(0);
        await Assert.That(enabledTogether).IsTrue();
        await Assert.That(command.ExecutedParameters).IsEquivalentTo(
            ExpectedSharedParameters,
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>A queued worker notification cannot retain a command source before its dispatcher pumps.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task QueuedNotificationDoesNotRetainAbandonedOwner()
    {
        var command = new RecordingCommand();
        var owner = CreateAbandonedButton(command);
        var dispatcher = Dispatcher.CurrentDispatcher;
        var thread = new Thread(command.RaiseCanExecuteChanged);
        thread.Start();
        thread.Join();
        CollectOwners();
        var alive = owner.TryGetTarget(out _);
        dispatcher.Pump();
        var subscribers = command.Subscribers;
        GC.KeepAlive(command);
        await Assert.That(alive).IsFalse();
        await Assert.That(subscribers).IsEqualTo(0);
    }

    /// <summary>Activates a button through its ordinary pointer lifecycle.</summary>
    /// <param name="button">The command source.</param>
    private static void Activate(ButtonBase button)
    {
        button.Arrange(new(0, 0, Extent, Extent));
        button.DispatchPointerPressed(new(1, 1));
        button.DispatchPointerReleased(new(1, 1));
    }

    /// <summary>Creates a weakly observed button without leaving a local strong reference.</summary>
    /// <param name="command">The independently retained command.</param>
    /// <returns>The weak button reference.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<Button> CreateAbandonedButton(RecordingCommand command)
    {
        var button = new Button { Command = command };
        return new(button);
    }

    /// <summary>Collects abandoned controls outside the allocation method's stack frame.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    [SuppressMessage("Performance", "PSH1021", Justification = "Deterministic collection proves that a retained command cannot retain its source control.")]
    private static void CollectOwners()
    {
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
        GC.WaitForPendingFinalizers();
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
    }

    /// <summary>Records command evaluation and execution without retaining a command source.</summary>
    private sealed class RecordingCommand : ICommand
    {
        /// <summary>Stores command-change callbacks for lifetime assertions.</summary>
        private EventHandler? _handlers;

        /// <summary>Occurs when command eligibility changes.</summary>
        public event EventHandler? CanExecuteChanged
        {
            add
            {
                OnSubscribe?.Invoke();
                _handlers += value;
                OnSubscribed?.Invoke();
                if (!ThrowOnAdd)
                {
                    return;
                }

                throw new InvalidOperationException("Test command rejected subscription after adding the handler.");
            }

            remove => _handlers -= value;
        }

        /// <summary>Gets or sets the default eligibility.</summary>
        public bool Allowed { get; set; } = true;

        /// <summary>Gets or sets whether subscription deliberately fails after adding its handler.</summary>
        public bool ThrowOnAdd { get; set; }

        /// <summary>Gets or sets a callback before a subscriber is inserted.</summary>
        public Action? OnSubscribe { get; set; }

        /// <summary>Gets or sets a callback after a subscriber is inserted.</summary>
        public Action? OnSubscribed { get; set; }

        /// <summary>Gets or sets an optional parameter-dependent eligibility query.</summary>
        public Func<object?, bool>? Evaluate { get; set; }

        /// <summary>Gets or sets an optional execution callback.</summary>
        public Action<object?>? OnExecute { get; set; }

        /// <summary>Gets the executed command parameters.</summary>
        public List<object?> ExecutedParameters { get; } = [];

        /// <summary>Gets the number of eligibility queries.</summary>
        public int Queries { get; private set; }

        /// <summary>Gets the thread on which the latest query ran.</summary>
        public int LastQueryThread { get; private set; }

        /// <summary>Gets the number of retained event subscribers.</summary>
        public int Subscribers => _handlers?.GetInvocationList().Length ?? 0;

        /// <inheritdoc/>
        public bool CanExecute(object? parameter)
        {
            Queries++;
            LastQueryThread = Environment.CurrentManagedThreadId;
            return Evaluate?.Invoke(parameter) ?? Allowed;
        }

        /// <inheritdoc/>
        public void Execute(object? parameter)
        {
            ExecutedParameters.Add(parameter);
            OnExecute?.Invoke(parameter);
        }

        /// <summary>Notifies subscribers without imposing a caller thread.</summary>
        public void RaiseCanExecuteChanged() => _handlers?.Invoke(this, EventArgs.Empty);
    }
}

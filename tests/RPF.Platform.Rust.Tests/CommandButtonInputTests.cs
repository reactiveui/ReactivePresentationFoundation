// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace RPF.Platform.Rust.Tests;

/// <summary>Verifies command sources through native pointer and physical-key routing.</summary>
[NotInParallel]
public sealed class CommandButtonInputTests
{
    /// <summary>The test window and control extent.</summary>
    private const double Extent = 40;

    /// <summary>The native Return key code.</summary>
    private const uint ReturnCode = 3;

    /// <summary>The native Space key code.</summary>
    private const uint SpaceCode = 5;

    /// <summary>The native released-key packet kind.</summary>
    private const uint ReleasedKind = 2;

    /// <summary>The expected count after independent Space and Return gestures.</summary>
    private const int KeyboardExecutions = 2;

    /// <summary>The command parameter forwarded through input activation.</summary>
    private const string Parameter = "native activation";

    /// <summary>The point inside the test source.</summary>
    private static readonly Point Inside = new(1, 1);

    /// <summary>Pointer activation through displayed content executes once after the Click route.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PointerThroughContentExecutesAfterClickRoute()
    {
        var order = new List<string>();
        var command = new InputCommand { OnExecute = () => order.Add("command") };
        var button = new Button
        {
            Command = command,
            CommandParameter = Parameter,
            Content = new Border { Width = Extent, Height = Extent, Focusable = false },
        };
        var (root, input) = CreateInput(button);
        root.AddHandler(ButtonBase.ClickEvent, new((_, _) => order.Add("click")));
        input.PointerPressed(Inside);
        input.PointerReleased(Inside);
        var executions = command.Executions;
        var parameter = command.LastParameter;
        input.Deactivate();
        await Assert.That(order).IsEquivalentTo(["click", "command"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(executions).IsEqualTo(1);
        await Assert.That(parameter).IsEqualTo(Parameter);
    }

    /// <summary>Native Space and Return execute independently without duplicating native repeat packets.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PhysicalKeyGesturesExecuteOnceEach()
    {
        var command = new InputCommand();
        var button = new Button { Command = command, CommandParameter = Parameter };
        var (_, input) = CreateInput(button);
        _ = button.Focus();
        input.Dispatch(new() { Version = 1, Kind = 1, Key = SpaceCode });
        input.Dispatch(new() { Version = 1, Kind = 1, Key = SpaceCode, Repeat = 1 });
        input.Dispatch(new() { Version = 1, Kind = ReleasedKind, Key = SpaceCode });
        input.Dispatch(new() { Version = 1, Kind = 1, Key = ReturnCode });
        input.Dispatch(new() { Version = 1, Kind = 1, Key = ReturnCode, Repeat = 1 });
        var executions = command.Executions;
        var parameter = command.LastParameter;
        input.Deactivate();
        await Assert.That(executions).IsEqualTo(KeyboardExecutions);
        await Assert.That(parameter).IsEqualTo(Parameter);
    }

    /// <summary>CanExecute changes immediately end capture activation and allow a later eligible gesture.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EligibilityChangeCancelsCaptureAndAllowsLaterGesture()
    {
        var command = new InputCommand();
        var button = new Button { Command = command };
        var (_, input) = CreateInput(button);
        input.PointerPressed(Inside);
        command.Allowed = false;
        command.RaiseCanExecuteChanged();
        var canceled = !button.IsPressed;
        input.PointerReleased(Inside);
        input.PointerPressed(Inside);
        input.PointerReleased(Inside);
        var rejectedExecutions = command.Executions;
        command.Allowed = true;
        command.RaiseCanExecuteChanged();
        input.PointerPressed(Inside);
        input.PointerReleased(Inside);
        var executions = command.Executions;
        input.Deactivate();
        await Assert.That(canceled).IsTrue();
        await Assert.That(rejectedExecutions).IsEqualTo(0);
        await Assert.That(executions).IsEqualTo(1);
    }

    /// <summary>Worker notification delivery disables native activation only after the owning dispatcher pumps.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WorkerRequeryCancelsNativeGestureOnOwnerThread()
    {
        var command = new InputCommand();
        var button = new Button { Command = command };
        var (_, input) = CreateInput(button);
        var ownerThread = Environment.CurrentManagedThreadId;
        input.PointerPressed(Inside);
        var thread = new Thread(() =>
        {
            command.Allowed = false;
            command.RaiseCanExecuteChanged();
        });
        thread.Start();
        thread.Join();
        var beforePump = button.IsPressed;
        button.Dispatcher.Pump();
        var afterPump = button.IsPressed;
        var queryThread = command.LastQueryThread;
        input.PointerReleased(Inside);
        var executions = command.Executions;
        input.Deactivate();
        await Assert.That(beforePump).IsTrue();
        await Assert.That(afterPump).IsFalse();
        await Assert.That(queryThread).IsEqualTo(ownerThread);
        await Assert.That(executions).IsEqualTo(0);
    }

    /// <summary>Arranges a command source and connects its native input dispatcher.</summary>
    /// <param name="button">The command source.</param>
    /// <returns>The window root and input dispatcher.</returns>
    private static (Grid Root, WindowInputDispatcher Input) CreateInput(ButtonBase button)
    {
        var root = new Grid();
        _ = root.Children.Add(button);
        root.Measure(new(Extent, Extent));
        root.Arrange(new(0, 0, Extent, Extent));
        return (root, new(root));
    }

    /// <summary>Records ordinary command calls and supports source eligibility notifications.</summary>
    private sealed class InputCommand : ICommand
    {
        /// <summary>Occurs when command eligibility changes.</summary>
        public event EventHandler? CanExecuteChanged;

        /// <summary>Gets or sets execution eligibility.</summary>
        public bool Allowed { get; set; } = true;

        /// <summary>Gets or sets the callback invoked during execution.</summary>
        public Action? OnExecute { get; set; }

        /// <summary>Gets the executed command count.</summary>
        public int Executions { get; private set; }

        /// <summary>Gets the most recent execution parameter.</summary>
        public object? LastParameter { get; private set; }

        /// <summary>Gets the most recent eligibility query's thread.</summary>
        public int LastQueryThread { get; private set; }

        /// <inheritdoc/>
        public bool CanExecute(object? parameter)
        {
            LastQueryThread = Environment.CurrentManagedThreadId;
            return Allowed;
        }

        /// <inheritdoc/>
        public void Execute(object? parameter)
        {
            Executions++;
            LastParameter = parameter;
            OnExecute?.Invoke();
        }

        /// <summary>Notifies the source on the caller's thread.</summary>
        public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}

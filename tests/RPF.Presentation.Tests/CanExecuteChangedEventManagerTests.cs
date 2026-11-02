// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the CanExecuteChanged event manager delivers notifications to its handlers until they are removed.</summary>
[NotInParallel]
public sealed class CanExecuteChangedEventManagerTests
{
    /// <summary>An added handler receives CanExecuteChanged notifications until it is removed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AddedHandlerReceivesNotificationsUntilRemoved()
    {
        var command = new TestCommand();
        var raised = 0;
        EventHandler<EventArgs> handler = (_, _) => raised++;
        CanExecuteChangedEventManager.AddHandler(command, handler);
        command.RaiseCanExecuteChanged();
        await Assert.That(raised).IsEqualTo(1);

        CanExecuteChangedEventManager.RemoveHandler(command, handler);
        command.RaiseCanExecuteChanged();
        await Assert.That(raised).IsEqualTo(1);
    }

    /// <summary>Adding or removing a null handler is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullHandlerIsRejected()
    {
        var command = new TestCommand();
        await Assert.That(() => CanExecuteChangedEventManager.AddHandler(command, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => CanExecuteChangedEventManager.RemoveHandler(command, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>A command that raises CanExecuteChanged on request.</summary>
    private sealed class TestCommand : ICommand
    {
        /// <inheritdoc />
        public event EventHandler? CanExecuteChanged;

        /// <inheritdoc />
        public bool CanExecute(object? parameter)
        {
            _ = parameter;
            return true;
        }

        /// <inheritdoc />
        public void Execute(object? parameter)
        {
            _ = parameter;
        }

        /// <summary>Raises the CanExecuteChanged event.</summary>
        public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}

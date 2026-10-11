// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using System.Windows.Threading;

namespace System.Windows.Controls;

/// <summary>Connects ordinary commands to activation and effective enabled state.</summary>
public partial class MenuItem : ICommandSource
{
    /// <summary>Identifies the command invoked after a click.</summary>
    public static readonly DependencyProperty CommandProperty = DependencyProperty.Register(
        nameof(Command),
        typeof(ICommand),
        typeof(MenuItem),
        new(null, static (owner, _) => ((MenuItem)owner).ReplaceCommandSubscription()));

    /// <summary>Identifies the parameter passed to command evaluation and execution.</summary>
    public static readonly DependencyProperty CommandParameterProperty = DependencyProperty.Register(
        nameof(CommandParameter),
        typeof(object),
        typeof(MenuItem),
        new(null, static (owner, _) => ((MenuItem)owner).CommandInputsChanged()));

    /// <summary>Identifies the optional input target for routed command implementations.</summary>
    public static readonly DependencyProperty CommandTargetProperty = DependencyProperty.Register(
        nameof(CommandTarget),
        typeof(IInputElement),
        typeof(MenuItem),
        new(null, static (owner, _) => ((MenuItem)owner).CommandInputsChanged()));

    /// <summary>Stores the current command's weak event subscription.</summary>
    private CommandSubscription? _commandSubscription;

    /// <summary>Stores the command's last synchronous execution eligibility.</summary>
    private bool _commandCanExecute = true;

    /// <summary>Detects command or parameter changes during synchronous callbacks.</summary>
    private long _commandVersion;

    /// <summary>Prevents a command's query from recursively querying itself.</summary>
    private bool _queryingCommand;

    /// <summary>Gets or sets the command invoked after click handlers complete.</summary>
    public ICommand? Command { get => (ICommand?)GetValue(CommandProperty); set => SetValue(CommandProperty, value); }

    /// <summary>Gets or sets the parameter passed to command evaluation and execution.</summary>
    public object? CommandParameter { get => GetValue(CommandParameterProperty); set => SetValue(CommandParameterProperty, value); }

    /// <summary>Gets or sets the optional input target; ordinary commands execute directly.</summary>
    public IInputElement? CommandTarget { get => (IInputElement?)GetValue(CommandTargetProperty); set => SetValue(CommandTargetProperty, value); }

    /// <summary>Gets whether the base implementation and current command permit interaction.</summary>
    protected override bool IsEnabledCore => base.IsEnabledCore && _commandCanExecute;

    /// <summary>Inherits enabled coercion and its virtual implementation hook.</summary>
    private static void InitializeCommandMetadata() => IsEnabledProperty.OverrideMetadata(
        typeof(MenuItem),
        new UIPropertyMetadata(true));

    /// <summary>Executes the current command after rechecking the current parameter.</summary>
    private void ExecuteCommand()
    {
        VerifyAccess();
        var command = Command;
        if (command is null || _commandSubscription is null)
        {
            return;
        }

        var parameter = CommandParameter;
        var target = CommandTarget ?? this;
        var version = _commandVersion;
        if (!(command is RoutedCommand routed ? routed.CanExecute(parameter, target) : command.CanExecute(parameter)) ||
            version != _commandVersion || !ReferenceEquals(command, Command))
        {
            return;
        }

        if (command is RoutedCommand routedCommand)
        {
            routedCommand.Execute(parameter, target);
        }
        else
        {
            command.Execute(parameter);
        }
    }

    /// <summary>Detaches the old source and installs one weak subscription for the new command.</summary>
    private void ReplaceCommandSubscription()
    {
        var version = ++_commandVersion;
        var previous = _commandSubscription;
        _commandSubscription = null;
        try
        {
            previous?.Detach();
        }
        catch
        {
            DisableFailedCommand(version);
            throw;
        }

        if (version != _commandVersion)
        {
            return;
        }

        if (Command is { } command)
        {
            var subscription = new CommandSubscription(this, command);
            _commandSubscription = subscription;
            AttachCommandSubscription(subscription, version);
        }

        CoerceValue(InputGestureTextProperty);
        RefreshCommandState();
    }

    /// <summary>Removes a partially installed handler and preserves attachment failures.</summary>
    /// <param name="subscription">The subscription being installed.</param>
    /// <param name="version">The command replacement version.</param>
    private void AttachCommandSubscription(CommandSubscription subscription, long version)
    {
        try
        {
            subscription.Attach();
            if (!ReferenceEquals(_commandSubscription, subscription))
            {
                subscription.Detach();
            }
        }
        catch (Exception attachmentFailure)
        {
            if (ReferenceEquals(_commandSubscription, subscription))
            {
                _commandSubscription = null;
            }

            try
            {
                subscription.Detach();
            }
            catch (Exception cleanupFailure)
            {
                DisableFailedCommand(version);
                throw new AggregateException("Command subscription and cleanup failed.", attachmentFailure, cleanupFailure);
            }

            DisableFailedCommand(version);
            throw;
        }
    }

    /// <summary>Keeps a failed replacement ineligible until it has an active subscription.</summary>
    /// <param name="version">The failed command replacement version.</param>
    private void DisableFailedCommand(long version)
    {
        if (version != _commandVersion)
        {
            return;
        }

        _commandCanExecute = false;
        CoerceValue(IsEnabledProperty);
    }

    /// <summary>Rechecks eligibility when the parameter or optional target changes.</summary>
    private void CommandInputsChanged()
    {
        _commandVersion++;
        RefreshCommandState();
    }

    /// <summary>Updates coercion without overwriting an enabled binding or local value.</summary>
    private void RefreshCommandState() => RefreshCommandState(remainingPasses: 1);

    /// <summary>Bounds parameter changes made by a command query to one settling pass.</summary>
    /// <param name="remainingPasses">The remaining synchronous settling allowance.</param>
    private void RefreshCommandState(int remainingPasses)
    {
        VerifyAccess();
        if (_queryingCommand)
        {
            return;
        }

        var version = _commandVersion;
        var command = Command;
        bool canExecute;
        _queryingCommand = true;
        try
        {
            canExecute = command is null || (_commandSubscription is not null &&
                (command is RoutedCommand routed ? routed.CanExecute(CommandParameter, CommandTarget ?? this) : command.CanExecute(CommandParameter)));
        }
        finally
        {
            _queryingCommand = false;
        }

        if (version != _commandVersion)
        {
            if (remainingPasses > 0)
            {
                RefreshCommandState(remainingPasses - 1);
            }
            else
            {
                _commandCanExecute = false;
                CoerceValue(IsEnabledProperty);
            }

            return;
        }

        // An unchanged answer leaves IsEnabledCore unchanged, so the coercion is skipped as in WPF.
        if (_commandCanExecute == canExecute)
        {
            return;
        }

        _commandCanExecute = canExecute;
        CoerceValue(IsEnabledProperty);
    }

    /// <summary>Allows long-lived commands and queued notifications to retain only a weak menu item reference.</summary>
    private sealed class CommandSubscription
    {
        /// <summary>Stores the command providing execution notifications.</summary>
        private readonly ICommand _command;

        /// <summary>Stores the menu item weakly to avoid command-to-control retention.</summary>
        private readonly WeakReference<MenuItem> _owner;

        /// <summary>Stores the menu item's UI dispatcher without retaining the menu item.</summary>
        private readonly Dispatcher _dispatcher;

        /// <summary>Retains the delegate while routed commands hold weak requery subscriptions.</summary>
        private readonly EventHandler _handler;

        /// <summary>Coalesces worker notifications into one queued operation.</summary>
        private int _pending;

        /// <summary>Prevents removed subscriptions from delivering stale notifications.</summary>
        private int _disposed;

        /// <summary>Records completion of the external add accessor, including a failing accessor.</summary>
        private bool _attachmentCompleted;

        /// <summary>Prevents reentrant remove accessors from removing the same handler twice.</summary>
        private int _detached;

        /// <summary>Bounds a self-notifying eligibility query to one queued settling pass.</summary>
        private bool _deliveringNotification;

        /// <summary>Initializes a new instance of the <see cref="CommandSubscription"/> class.</summary>
        /// <param name="owner">The command source.</param>
        /// <param name="command">The command to observe.</param>
        internal CommandSubscription(MenuItem owner, ICommand command)
        {
            _owner = new(owner);
            _command = command;
            _dispatcher = owner.Dispatcher;
            _handler = OnCanExecuteChanged;
        }

        /// <summary>Detaches the command notification handler exactly once.</summary>
        internal void Detach()
        {
            Volatile.Write(ref _disposed, 1);
            if (!_attachmentCompleted || Interlocked.Exchange(ref _detached, 1) != 0)
            {
                return;
            }

            _command.CanExecuteChanged -= _handler;
        }

        /// <summary>Subscribes after the owner has published the subscription identity.</summary>
        internal void Attach()
        {
            try
            {
                _command.CanExecuteChanged += _handler;
            }
            finally
            {
                _attachmentCompleted = true;
            }
        }

        /// <summary>Requeries synchronously on the owner thread or queues one worker notification.</summary>
        /// <param name="sender">The notifying command.</param>
        /// <param name="args">The command notification.</param>
        private void OnCanExecuteChanged(object? sender, EventArgs args)
        {
            if (Volatile.Read(ref _disposed) != 0 || _dispatcher.HasShutdownStarted)
            {
                return;
            }

            if (!_dispatcher.CheckAccess())
            {
                QueueNotification();
                return;
            }

            if (_owner.TryGetTarget(out var owner) && owner._queryingCommand)
            {
                if (!_deliveringNotification)
                {
                    QueueNotification();
                }

                return;
            }

            NotifyOwner();
        }

        /// <summary>Queues at most one callback without capturing the command source strongly.</summary>
        private void QueueNotification()
        {
            if (Interlocked.Exchange(ref _pending, 1) != 0)
            {
                return;
            }

            try
            {
                _ = _dispatcher.BeginInvoke(DeliverNotification, DispatcherPriority.DataBind);
            }
            catch (InvalidOperationException) when (_dispatcher.HasShutdownStarted)
            {
                Volatile.Write(ref _pending, 0);
            }
        }

        /// <summary>Clears the pending flag before querying current owner state.</summary>
        private void DeliverNotification()
        {
            Volatile.Write(ref _pending, 0);
            _deliveringNotification = true;
            try
            {
                NotifyOwner();
            }
            finally
            {
                _deliveringNotification = false;
            }
        }

        /// <summary>Ignores replaced subscriptions and removes dead weak subscribers.</summary>
        private void NotifyOwner()
        {
            if (Volatile.Read(ref _disposed) != 0)
            {
                return;
            }

            if (!_owner.TryGetTarget(out var owner))
            {
                Detach();
                return;
            }

            if (!ReferenceEquals(owner._commandSubscription, this))
            {
                return;
            }

            owner.RefreshCommandState();
        }
    }
}

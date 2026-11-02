// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Manages weak listeners for the <see cref="ICommand.CanExecuteChanged"/> event.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1225", Justification = "Preserves the WPF nonsealed CanExecuteChangedEventManager with a private constructor.")]
public class CanExecuteChangedEventManager : WeakEventManager
{
    /// <summary>Initializes a new instance of the <see cref="CanExecuteChangedEventManager"/> class.</summary>
    private CanExecuteChangedEventManager()
    {
    }

    /// <summary>Gets the event manager registered on the current thread.</summary>
    private static CanExecuteChangedEventManager CurrentManager
    {
        get
        {
            var managerType = typeof(CanExecuteChangedEventManager);
            var manager = (CanExecuteChangedEventManager)GetCurrentManager(managerType);
            if (manager is null)
            {
                manager = new();
                SetCurrentManager(managerType, manager);
            }

            return manager;
        }
    }

    /// <summary>Adds a handler to a command's CanExecuteChanged event.</summary>
    /// <param name="source">The command to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddHandler(ICommand source, EventHandler<EventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        CurrentManager.ProtectedAddHandler(source, handler);
    }

    /// <summary>Removes a handler from a command's CanExecuteChanged event.</summary>
    /// <param name="source">The observed command.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveHandler(ICommand source, EventHandler<EventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        CurrentManager.ProtectedRemoveHandler(source, handler);
    }

    /// <summary>Creates typed storage for the command's listeners and handlers.</summary>
    /// <returns>A new listener list.</returns>
    protected override ListenerList NewListenerList() => new ListenerList<EventArgs>();

    /// <summary>Attaches to the command's CanExecuteChanged event.</summary>
    /// <param name="source">The command to observe.</param>
    protected override void StartListening(object source)
    {
        var typedSource = (ICommand)source;
        typedSource.CanExecuteChanged += OnCanExecuteChanged;
    }

    /// <summary>Detaches from the command's CanExecuteChanged event.</summary>
    /// <param name="source">The observed command.</param>
    protected override void StopListening(object source)
    {
        var typedSource = (ICommand)source;
        typedSource.CanExecuteChanged -= OnCanExecuteChanged;
    }

    /// <summary>Purges dead command listeners using the base listener-list handling.</summary>
    /// <param name="source">The live command, or null when it has been collected.</param>
    /// <param name="data">The command's listener list.</param>
    /// <param name="purgeAll">Whether all command data is being discarded.</param>
    /// <returns>Whether dead registrations or the entire command entry were removed.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1181", Justification = "Preserves the WPF protected Purge override on CanExecuteChangedEventManager.")]
    protected override bool Purge(object source, object data, bool purgeAll) => base.Purge(source, data, purgeAll);

    /// <summary>Delivers a CanExecuteChanged notification to its weak listeners.</summary>
    /// <param name="sender">The command that raised the event.</param>
    /// <param name="args">The original notification arguments.</param>
    private void OnCanExecuteChanged(object sender, EventArgs args) => DeliverEvent(sender, args);
}

#nullable restore annotations

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using RPF.DesktopMenuValidation;
using RPF.Presentation;

namespace RPF.DesktopMenuMeasurements;

/// <summary>Exercises actual owned popup, worker-notification and retirement paths.</summary>
internal static partial class Program
{
    /// <summary>Defines the bounded worker-notification burst size.</summary>
    private const int NotificationCount = 256;

    /// <summary>Defines the bounded worker completion timeout.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>Measures real nested owned-window creation and complete branch dismissal.</summary>
    /// <returns>The complete owner-thread open/close workload measurement.</returns>
    private static Sample MeasurePopups()
    {
        var previous = PresentationRuntime.HostFactory;
        var host = new MenuRasterHost();
        PresentationRuntime.HostFactory = host;
        var menu = new Menu();
        var header = new MenuItem { Header = "File" };
        var branch = new MenuItem { Header = "Recent" };
        _ = branch.Items.Add(new MenuItem { Header = "Document" });
        _ = header.Items.Add(branch);
        _ = menu.Items.Add(header);
        var owner = new Window { Width = LayoutWidth, Height = LayoutHeight, Content = menu };
        try
        {
            owner.Show();
            Layout(menu);
            return Measure("nested-owned-popup-open-close", PopupCount, () =>
            {
                header.IsSubmenuOpen = true;
                branch.IsSubmenuOpen = true;
                if (owner.OwnedWindows.Count != 1 || owner.OwnedWindows[0].OwnedWindows.Count != 1)
                {
                    throw new InvalidOperationException("The measured nested popups were not independently owned.");
                }

                header.IsSubmenuOpen = false;
                if (owner.OwnedWindows.Count != 0 || branch.IsSubmenuOpen)
                {
                    throw new InvalidOperationException("The measured branch did not close completely.");
                }

                host.Windows.RemoveRange(1, host.Windows.Count - 1);
                host.Hosts.RemoveRange(1, host.Hosts.Count - 1);
            });
        }
        finally
        {
            owner.Close();
            _ = Keyboard.Focus(null);
            PresentationRuntime.HostFactory = previous;
        }
    }

    /// <summary>Checks worker event bursts schedule one actual command query on the owning dispatcher.</summary>
    /// <returns>Actual thread, query and allocation observations with phase attribution.</returns>
    private static object CheckOwnerThreadBurst()
    {
        var command = new ObservedCommand();
        var item = new MenuItem { Command = command };
        Dispatcher.CurrentDispatcher.Pump();
        var owner = Environment.CurrentManagedThreadId;
        var beforeQueries = command.Queries;
        long workerBytes = 0;
        var workerIdentity = 0;
        var beforeOwnerBytes = GC.GetAllocatedBytesForCurrentThread();
        var worker = new Thread(() =>
        {
            workerIdentity = Environment.CurrentManagedThreadId;
            command.Allowed = false;
            var start = GC.GetAllocatedBytesForCurrentThread();
            for (var index = 0; index < NotificationCount; index++)
            {
                command.Notify();
            }

            workerBytes = GC.GetAllocatedBytesForCurrentThread() - start;
        });
        worker.Start();
        if (!worker.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            throw new TimeoutException("The finite menu notification burst did not finish.");
        }

        var enabledBeforePump = item.IsEnabled;
        Dispatcher.CurrentDispatcher.Pump();
        var enabledAfterPump = item.IsEnabled;
        var ownerBytes = GC.GetAllocatedBytesForCurrentThread() - beforeOwnerBytes;
        var queries = command.Queries - beforeQueries;
        if (!enabledBeforePump || enabledAfterPump || queries != 1 || command.LastQueryThread != owner || workerIdentity == owner)
        {
            throw new InvalidOperationException("Command notifications did not settle once on their actual owner.");
        }

        command.Allowed = true;
        command.Notify();
        var activation = new ActivationObservation();
        item.Click += (_, _) =>
        {
            activation.Clicks++;
            item.RaiseEvent(new KeyEventArgs(Key.Enter) { RoutedEvent = UIElement.KeyDownEvent, Source = item });
        };
        item.RaiseEvent(new KeyEventArgs(Key.Enter) { RoutedEvent = UIElement.KeyDownEvent, Source = item });
        if (activation.Clicks != 1 || command.Executions != 1 || command.LastExecuteThread != owner)
        {
            throw new InvalidOperationException("Reentrant activation did not execute once on its actual owner.");
        }

        item.Command = null;
        return new
        {
            notifications = NotificationCount, owner, workerIdentity, queries, command.LastQueryThread, ownerBytes, workerBytes,
            clicks = activation.Clicks, command.Executions, command.LastExecuteThread,
            allocationScope = "Owner includes Thread construction/start, dispatch and state observations; worker covers only the notification loop. "
                + "Activation/reentry runs afterward outside those intervals. One burst per fresh process, no ranking claim.",
        };
    }

    /// <summary>Checks closed owner/item/popup lifetimes while an external command publisher remains alive.</summary>
    /// <returns>The actual weak-reference and subscriber observations.</returns>
    [SuppressMessage("Performance", "PSH1021", Justification = "Forced collection is limited to the explicit weak-lifetime probe, outside allocation measurements.")]
    private static object CheckClosedBranchLifetime()
    {
        var command = new ObservedCommand();
        var targets = CreateClosedBranch(command);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        var ownerCollected = !targets.Owner.TryGetTarget(out _);
        var itemCollected = !targets.Item.TryGetTarget(out _);
        var popupCollected = !targets.Popup.TryGetTarget(out _);
        command.Notify();
        var subscribers = command.Subscribers;
        GC.KeepAlive(command);
        if (!ownerCollected || !itemCollected || !popupCollected || subscribers != 0)
        {
            throw new InvalidOperationException("A closed menu owner/item/popup survived the bounded lifetime probe.");
        }

        return new { ownerCollected, itemCollected, popupCollected, subscribers, forcedCollectionOutsideMeasurements = true };
    }

    /// <summary>Leaves the construction frame before checking collection of a real closed branch.</summary>
    /// <param name="command">The external long-lived command publisher.</param>
    /// <returns>Only weak references to the retired objects.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static LifetimeTargets CreateClosedBranch(ObservedCommand command)
    {
        var previous = PresentationRuntime.HostFactory;
        var host = new MenuRasterHost();
        PresentationRuntime.HostFactory = host;
        var menu = new Menu();
        var item = new MenuItem { Header = "File", Command = command };
        _ = item.Items.Add(new MenuItem { Header = "Close" });
        _ = menu.Items.Add(item);
        var owner = new Window { Width = LayoutWidth, Height = LayoutHeight, Content = menu };
        try
        {
            owner.Show();
            Layout(menu);
            item.IsSubmenuOpen = true;
            var popup = host.Windows[^1];
            var targets = new LifetimeTargets(new(owner), new(item), new(popup));
            owner.Close();
            menu.Items.Clear();
            _ = Keyboard.Focus(null);
            owner.Dispatcher.Pump();
            host.Windows.Clear();
            if (host.Hosts.Exists(static candidate => candidate.IsOpen))
            {
                throw new InvalidOperationException("A menu host survived owner shutdown.");
            }

            return targets;
        }
        finally
        {
            owner.Close();
            PresentationRuntime.HostFactory = previous;
        }
    }

    /// <summary>Records callback entry without treating an external routed-event operation as a statically known local increment.</summary>
    private sealed class ActivationObservation
    {
        /// <summary>Gets or sets actual callback entries.</summary>
        internal int Clicks { get; set; }
    }

    /// <summary>Records actual subscriber ownership and command query threads.</summary>
    private sealed class ObservedCommand : ICommand
    {
        /// <summary>Stores the notification handlers.</summary>
        private EventHandler? _handlers;

        /// <inheritdoc/>
        public event EventHandler? CanExecuteChanged { add => _handlers += value; remove => _handlers -= value; }

        /// <summary>Gets or sets the worker-visible eligibility value.</summary>
        internal bool Allowed { get => Volatile.Read(ref field); set => Volatile.Write(ref field, value); } = true;

        /// <summary>Gets actual execution eligibility query count.</summary>
        internal int Queries { get; private set; }

        /// <summary>Gets the actual most recent query thread identity.</summary>
        internal int LastQueryThread { get; private set; }

        /// <summary>Gets actual command execution count.</summary>
        internal int Executions { get; private set; }

        /// <summary>Gets the actual most recent execution thread identity.</summary>
        internal int LastExecuteThread { get; private set; }

        /// <summary>Gets actual retained notification subscribers.</summary>
        internal int Subscribers => _handlers?.GetInvocationList().Length ?? 0;

        /// <inheritdoc/>
        public bool CanExecute(object? parameter)
        {
            Queries++;
            LastQueryThread = Environment.CurrentManagedThreadId;
            return Allowed;
        }

        /// <inheritdoc/>
        public void Execute(object? parameter)
        {
            Executions++;
            LastExecuteThread = Environment.CurrentManagedThreadId;
        }

        /// <summary>Raises an ordinary command eligibility notification on the calling thread.</summary>
        internal void Notify() => _handlers?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Holds weak lifetime targets without preserving the tested objects.</summary>
    /// <param name="Owner">The closed owner.</param>
    /// <param name="Item">The retired menu item.</param>
    /// <param name="Popup">The closed owned popup.</param>
    private sealed record LifetimeTargets(WeakReference<Window> Owner, WeakReference<MenuItem> Item, WeakReference<Window> Popup);
}

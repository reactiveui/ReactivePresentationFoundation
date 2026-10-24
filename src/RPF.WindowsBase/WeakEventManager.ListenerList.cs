// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;
using Microsoft.Win32;

namespace System.Windows;

#nullable disable annotations

/// <summary>Contains copy-on-write storage for weak listeners and event handlers.</summary>
public abstract partial class WeakEventManager
{
    /// <summary>Stores weak listener records and target-dependent delegate lifetimes.</summary>
    protected class ListenerList
    {
        /// <summary>The invariant failure used when mutating an active delivery list.</summary>
        private const string InUseMessage = "Cannot modify a ListenerList that is in use";

        /// <summary>The registry flag that enables managed debugger launch.</summary>
        private const int DebuggerLaunchMask = 2;

        /// <summary>The ordered weak registrations, including duplicate entries.</summary>
        private readonly List<ListenerEntry> _entries;

        /// <summary>Retains delegates for precisely the lifetime of their target.</summary>
        private readonly ConditionalWeakTable<object, object> _handlers = new();

        /// <summary>The number of active deliveries using this list.</summary>
        private int _users;

        /// <summary>Initializes a new instance of the <see cref="ListenerList"/> class.</summary>
        public ListenerList() => _entries = [];

        /// <summary>Initializes a new instance of the <see cref="ListenerList"/> class with an initial capacity.</summary>
        /// <param name="capacity">The initial registration capacity.</param>
        public ListenerList(int capacity) => _entries = [with(capacity: capacity)];

        /// <summary>Gets the shared initially empty list.</summary>
        public static ListenerList Empty { get; } = new();

        /// <summary>Gets the number of entries, including entries whose targets have died.</summary>
        public int Count => _entries.Count;

        /// <summary>Gets a value indicating whether this list contains no entries.</summary>
        public bool IsEmpty => _entries.Count == 0;

        /// <summary>Gets the listener target at an index.</summary>
        /// <param name="index">The zero-based entry index.</param>
        /// <returns>The listener target, or null when the target has died.</returns>
        public IWeakEventListener this[int index] => (IWeakEventListener)_entries[index].Target;

        /// <summary>Clones the list when another delivery already holds it in use.</summary>
        /// <param name="list">The list, replaced by its clone when necessary.</param>
        /// <returns>Whether the list was replaced.</returns>
        public static bool PrepareForWriting(ref ListenerList list)
        {
            var inUse = list.BeginUse();
            list.EndUse();
            if (inUse)
            {
                list = list.Clone();
            }

            return inUse;
        }

        /// <summary>Adds a weak listener entry.</summary>
        /// <param name="listener">The listener to add.</param>
        public void Add(IWeakEventListener listener)
        {
            VerifyWritable();
            _entries.Add(new(listener ?? StaticSource));
        }

        /// <summary>Removes the last entry whose target matches the listener.</summary>
        /// <param name="listener">The listener to remove.</param>
        public void Remove(IWeakEventListener listener)
        {
            VerifyWritable();
            for (var index = _entries.Count - 1; index >= 0; index--)
            {
                if (ReferenceEquals(_entries[index].Target, listener))
                {
                    _entries.RemoveAt(index);
                    break;
                }
            }
        }

        /// <summary>Adds a delegate without extending the lifetime of its target.</summary>
        /// <param name="handler">The delegate to add.</param>
        public void AddHandler(Delegate handler)
        {
            VerifyWritable();
            var target = handler.Target ?? StaticSource;
            _entries.Add(new(target, handler));
            RetainHandler(target, handler);
        }

        /// <summary>Removes the last matching delegate registration.</summary>
        /// <param name="handler">The delegate to remove.</param>
        public void RemoveHandler(Delegate handler)
        {
            VerifyWritable();
            var target = handler.Target ?? StaticSource;
            for (var index = _entries.Count - 1; index >= 0; index--)
            {
                if (_entries[index].Matches(target, handler))
                {
                    _entries.RemoveAt(index);
                    break;
                }
            }

            ReleaseHandler(target, handler);
        }

        /// <summary>Marks a delivery's use of the list.</summary>
        /// <returns>Whether another delivery already used the list.</returns>
        public bool BeginUse() => Interlocked.Increment(ref _users) != 1;

        /// <summary>Releases a delivery's use of the list.</summary>
        public void EndUse() => Interlocked.Decrement(ref _users);

        /// <summary>Delivers an event to every live entry in registration order.</summary>
        /// <param name="sender">The original event sender.</param>
        /// <param name="args">The original event arguments.</param>
        /// <param name="managerType">The delivering manager's actual type.</param>
        /// <returns>Whether any entry had a collected target.</returns>
        public virtual bool DeliverEvent(object sender, EventArgs args, Type managerType)
        {
            var stale = false;
            var count = Count;
            for (var index = 0; index < count; index++)
            {
                stale |= DeliverEntry(_entries[index], sender, args, managerType);
            }

            return stale;
        }

        /// <summary>Removes entries whose targets have been collected.</summary>
        /// <returns>Whether any entry was removed.</returns>
        public bool Purge()
        {
            VerifyWritable();
            var stale = false;
            for (var index = _entries.Count - 1; index >= 0; index--)
            {
                if (_entries[index].Target is null)
                {
                    _entries.RemoveAt(index);
                    stale = true;
                }
            }

            return stale;
        }

        /// <summary>Copies live registrations to a new list.</summary>
        /// <returns>A new list with the same live entries.</returns>
        [SuppressMessage("Design", "SST2324", Justification = "Pinned WPF WeakEventManager.ListenerList API declares public virtual Clone on its protected nested type.")]
        public virtual ListenerList Clone()
        {
            var result = new ListenerList();
            CopyTo(result);
            return result;
        }

        /// <summary>Delivers a single entry using the nongeneric handler contract.</summary>
        /// <param name="entry">The registration to deliver.</param>
        /// <param name="sender">The original sender.</param>
        /// <param name="args">The original arguments.</param>
        /// <param name="managerType">The delivering manager type.</param>
        /// <returns>Whether the target has been collected.</returns>
        internal static bool DeliverEntry(ListenerEntry entry, object sender, EventArgs args, Type managerType)
        {
            var target = entry.Target;
            if (target is null)
            {
                return true;
            }

            if (entry.HasHandler)
            {
                var handler = (EventHandler)entry.Handler;
                handler?.Invoke(sender, args);
            }
            else if (target is IWeakEventListener listener && !listener.ReceiveWeakEvent(managerType, sender, args))
            {
                var detail = string.Create(
                    CultureInfo.CurrentCulture,
                    $"Listener of type '{listener.GetType()}' registered with event manager of type '{managerType}', but then did not handle the event. The listener is coded incorrectly.");
                FailInvariant("Listener did not handle requested event.", detail);
            }

            return false;
        }

        /// <summary>Gets a weak registration without exposing it through the public list contract.</summary>
        /// <param name="index">The registration index.</param>
        /// <returns>The requested registration.</returns>
        internal ListenerEntry GetEntry(int index) => _entries[index];

        /// <summary>Adds an existing weak registration to a combined delivery snapshot.</summary>
        /// <param name="entry">The original registration, including its weak-reference identities.</param>
        internal void AddEntry(ListenerEntry entry)
        {
            VerifyWritable();
            var target = entry.Target;
            if (target is null)
            {
                return;
            }

            _entries.Add(entry);
            if (!entry.HasHandler)
            {
                return;
            }

            RetainHandler(target, entry.Handler);
        }

        /// <summary>Copies live listener and delegate entries to another list.</summary>
        /// <param name="newList">The destination list.</param>
        protected void CopyTo(ListenerList newList)
        {
            var count = Count;
            for (var index = 0; index < count; index++)
            {
                var entry = _entries[index];
                var target = entry.Target;
                if (target is null)
                {
                    continue;
                }

                if (entry.HasHandler)
                {
                    var handler = entry.Handler;
                    if (handler is not null)
                    {
                        newList.AddHandler(handler);
                    }
                }
                else if (target is IWeakEventListener listener)
                {
                    newList.Add(listener);
                }
            }
        }

        /// <summary>Reports an invariant failure and terminates the process without running cleanup callbacks.</summary>
        /// <param name="message">The invariant description.</param>
        /// <param name="detail">Additional diagnostic information.</param>
        [DoesNotReturn]
        [SuppressMessage(
            "Reliability",
            "SST2321",
            Justification = "Pinned WPF invariant behavior terminates with Environment.FailFast after Debug.Fail; throwing would change event delivery and mutation semantics.")]
        private static void FailInvariant(string message, string detail)
        {
            if (IsDialogOverrideEnabled())
            {
                // Automated systems cannot handle the assert dialog, so break into the configured debugger.
                Debugger.Break();
            }

            Debug.Fail($"Invariant failure: {message}", detail);
            Environment.FailFast("Unrecoverable system error.");
        }

        /// <summary>Reads the canonical JIT debugger override on Windows.</summary>
        /// <returns>Whether the configured debugger replaces the failure dialog.</returns>
        private static bool IsDialogOverrideEnabled()
        {
            if (!OperatingSystem.IsWindows())
            {
                return false;
            }

            using var key = Registry.LocalMachine.OpenSubKey("Software\\Microsoft\\.NETFramework");
            if (key is null)
            {
                return false;
            }

            var setting = key.GetValue("DbgJITDebugLaunchSetting");
            if (setting is not int launchSetting || (launchSetting & DebuggerLaunchMask) == 0)
            {
                return false;
            }

            return MatchesDialogOverride(setting, key.GetValue("DbgManagedDebugger"));
        }

        /// <summary>Checks registry values using the canonical WPF JIT debugger override rules.</summary>
        /// <param name="setting">The JIT debug launch setting value.</param>
        /// <param name="debugger">The configured managed debugger command.</param>
        /// <returns>Whether the dialog override is enabled.</returns>
        private static bool MatchesDialogOverride(object setting, object debugger) =>
            setting is int launchSetting &&
            (launchSetting & DebuggerLaunchMask) != 0 &&
            debugger is string debuggerCommand &&
            debuggerCommand.Length > 0;

        /// <summary>Fails the invariant when directly mutating a list used by delivery.</summary>
        private void VerifyWritable()
        {
            if (Volatile.Read(ref _users) == 0)
            {
                return;
            }

            FailInvariant(InUseMessage, null);
        }

        /// <summary>Retains a registration through its target-dependent association.</summary>
        /// <param name="target">The handler target or static sentinel.</param>
        /// <param name="handler">The delegate to retain.</param>
        private void RetainHandler(object target, Delegate handler)
        {
            if (!_handlers.TryGetValue(target, out var value))
            {
                _handlers.Add(target, handler);
                return;
            }

            if (value is not List<Delegate> handlers)
            {
                handlers = [(Delegate)value];
                _ = _handlers.Remove(target);
                _handlers.Add(target, handlers);
            }

            handlers.Add(handler);
        }

        /// <summary>Releases the target-dependent association using canonical duplicate-removal rules.</summary>
        /// <param name="target">The delegate target or static sentinel.</param>
        /// <param name="handler">The delegate to remove.</param>
        private void ReleaseHandler(object target, Delegate handler)
        {
            if (!_handlers.TryGetValue(target, out var value))
            {
                return;
            }

            if (value is List<Delegate> handlers)
            {
                _ = handlers.Remove(handler);
                if (handlers.Count != 0)
                {
                    return;
                }
            }

            _ = _handlers.Remove(target);
        }
    }
}

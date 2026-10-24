// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows;

#nullable disable annotations

/// <summary>Contains typed delivery and weak registration records.</summary>
public abstract partial class WeakEventManager
{
    /// <summary>Holds weak references to a target and, when present, its retained delegate.</summary>
    internal readonly struct ListenerEntry : IEquatable<ListenerEntry>
    {
        /// <summary>The weak registration target.</summary>
        private readonly WeakReference _target;

        /// <summary>The weak delegate, absent for legacy listener registrations.</summary>
        private readonly WeakReference _handler;

        /// <summary>Initializes a new instance of the <see cref="ListenerEntry"/> struct.</summary>
        /// <param name="target">The listener target.</param>
        internal ListenerEntry(object target)
        {
            _target = new(target);
            _handler = null;
        }

        /// <summary>Initializes a new instance of the <see cref="ListenerEntry"/> struct with a delegate.</summary>
        /// <param name="target">The delegate target or static sentinel.</param>
        /// <param name="handler">The delegate held alive by the list's dependent association.</param>
        internal ListenerEntry(object target, Delegate handler)
        {
            _target = new(target);
            _handler = new(handler);
        }

        /// <summary>Gets the live target, or null.</summary>
        internal object Target => _target.Target;

        /// <summary>Gets the live delegate, or null.</summary>
        internal Delegate Handler => (Delegate)_handler?.Target;

        /// <summary>Gets a value indicating whether this is a delegate registration.</summary>
        internal bool HasHandler => _handler is not null;

        /// <summary>Compares the captured weak-reference identities.</summary>
        /// <param name="left">The first registration.</param>
        /// <param name="right">The second registration.</param>
        /// <returns>Whether both weak references are identical.</returns>
        public static bool operator ==(ListenerEntry left, ListenerEntry right) =>
            ReferenceEquals(left._target, right._target) && ReferenceEquals(left._handler, right._handler);

        /// <summary>Compares the captured weak-reference identities for inequality.</summary>
        /// <param name="left">The first registration.</param>
        /// <param name="right">The second registration.</param>
        /// <returns>Whether either weak reference differs.</returns>
        public static bool operator !=(ListenerEntry left, ListenerEntry right) =>
            !ReferenceEquals(left._target, right._target) || !ReferenceEquals(left._handler, right._handler);

        /// <inheritdoc/>
        public override bool Equals(object obj) => obj is ListenerEntry other && this == other;

        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(_target, _handler);

        /// <summary>Compares target identity and full delegate invocation-list equality.</summary>
        /// <param name="target">The target to compare.</param>
        /// <param name="handler">The delegate to compare.</param>
        /// <returns>Whether both target and delegate match.</returns>
        internal bool Matches(object target, Delegate handler) => ReferenceEquals(target, Target) && Equals(handler, Handler);

        /// <inheritdoc/>
        bool IEquatable<ListenerEntry>.Equals(ListenerEntry other) => this == other;
    }

    /// <summary>Stores listeners and delivers handlers with a specific argument type.</summary>
    /// <typeparam name="TEventArgs">The event argument type.</typeparam>
    protected class ListenerList<TEventArgs> : ListenerList
        where TEventArgs : EventArgs
    {
        /// <summary>Initializes a new instance of the <see cref="ListenerList{TEventArgs}"/> class.</summary>
        public ListenerList()
        {
        }

        /// <summary>Initializes a new instance of the <see cref="ListenerList{TEventArgs}"/> class with a capacity.</summary>
        /// <param name="capacity">The initial registration capacity.</param>
        public ListenerList(int capacity)
            : base(capacity)
        {
        }

        /// <summary>Delivers typed handlers and legacy weak listeners in registration order.</summary>
        /// <param name="sender">The original event sender.</param>
        /// <param name="e">The event arguments to cast to the specified argument type.</param>
        /// <param name="managerType">The actual delivering manager type.</param>
        /// <returns>Whether any target has been collected.</returns>
        [SuppressMessage("Naming", "CA1725", Justification = "Pinned WPF ListenerList<TEventArgs>.DeliverEvent names this parameter e while its base ListenerList.DeliverEvent names it args.")]
        [SuppressMessage("Style", "SST1318", Justification = "Pinned WPF ListenerList<TEventArgs>.DeliverEvent names this parameter e while its base ListenerList.DeliverEvent names it args.")]
        public override bool DeliverEvent(object sender, EventArgs e, Type managerType)
        {
            var args = (TEventArgs)e;
            var stale = false;
            var count = Count;
            for (var index = 0; index < count; index++)
            {
                var entry = GetEntry(index);
                if (entry.Target is null)
                {
                    stale = true;
                    continue;
                }

                var handler = (EventHandler<TEventArgs>)entry.Handler;
                if (handler is not null)
                {
                    handler(sender, args);
                }
                else
                {
                    stale |= DeliverEntry(entry, sender, e, managerType);
                }
            }

            return stale;
        }

        /// <summary>Copies live registrations while preserving typed delivery.</summary>
        /// <returns>A new typed listener list.</returns>
        public override ListenerList Clone()
        {
            var result = new ListenerList<TEventArgs>();
            CopyTo(result);
            return result;
        }
    }
}

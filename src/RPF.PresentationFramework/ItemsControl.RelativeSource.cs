// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Tracks relative bindings independently of public collection dispatch.</summary>
public partial class ItemsControl
{
    /// <summary>Retains registration state only after a previous-data binding attaches.</summary>
    private RelativeSourceRegistry? _relativeSourceRegistry;

    /// <summary>Registers one weak relative-source receiver at its public event position.</summary>
    /// <param name="handler">The weak receiver callback.</param>
    /// <returns>The identity of this subscription.</returns>
    internal RelativeSourceRegistration RegisterRelativeSource(EventHandler handler)
    {
        VerifyAccess();
        return (_relativeSourceRegistry ??= new(this)).Register(handler);
    }

    /// <summary>Captures eligible registrations before collection observers run.</summary>
    /// <returns>The preceding notification scope, when a registry exists.</returns>
    internal RelativeSourceNotificationScope BeginRelativeSourceNotification() => _relativeSourceRegistry?.Enter() ?? default;

    /// <summary>Refreshes observers after occurrence membership is committed.</summary>
    internal void NotifyRelativeSourceContextChanged() => _relativeSourceRegistry?.PublishCommitted();

    /// <summary>Restores a nested notification frame without rewinding revision authority.</summary>
    internal readonly record struct RelativeSourceNotificationScope
    {
        /// <summary>Stores the original registry even if its owner changes registrations.</summary>
        private readonly RelativeSourceRegistry? _registry;

        /// <summary>Stores the frame active before entry.</summary>
        private readonly RelativeSourceNotificationFrame _previous;

        /// <summary>Initializes a new instance of the <see cref="RelativeSourceNotificationScope"/> struct.</summary>
        /// <param name="registry">The notification registry.</param>
        /// <param name="previous">The preceding frame.</param>
        internal RelativeSourceNotificationScope(RelativeSourceRegistry registry, in RelativeSourceNotificationFrame previous)
        {
            _registry = registry;
            _previous = previous;
        }

        /// <summary>Restores only the active frame, leaving the newest revision authoritative.</summary>
        internal void Restore() => _registry?.Restore(_previous);
    }

    /// <summary>Captures entry membership and authority without allocating per delivery.</summary>
    internal readonly record struct RelativeSourceNotificationFrame
    {
        /// <summary>Initializes a new instance of the <see cref="RelativeSourceNotificationFrame"/> struct.</summary>
        /// <param name="eligible">The immutable registration array.</param>
        /// <param name="revision">The entry revision.</param>
        /// <param name="cutoff">The entry identity cutoff.</param>
        internal RelativeSourceNotificationFrame(RelativeSourceRegistration[] eligible, ulong revision, ulong cutoff)
        {
            Eligible = eligible;
            Revision = revision;
            Cutoff = cutoff;
        }

        /// <summary>Gets the entry snapshot.</summary>
        internal RelativeSourceRegistration[]? Eligible { get; }

        /// <summary>Gets the reserved revision.</summary>
        internal ulong Revision { get; }

        /// <summary>Gets the entry identity cutoff.</summary>
        internal ulong Cutoff { get; }
    }

    /// <summary>Coordinates exception-only reconciliation while retaining normal public callback order.</summary>
    /// <param name="owner">The occurrence owner.</param>
    internal sealed class RelativeSourceRegistry(ItemsControl owner)
    {
        /// <summary>Stores the occurrence owner.</summary>
        private readonly ItemsControl _owner = owner;

        /// <summary>Stores an immutable registration array.</summary>
        private RelativeSourceRegistration[] _registrations = [];

        /// <summary>Stores the last assigned subscription identity.</summary>
        private ulong _identity;

        /// <summary>Stores the newest accepted notification revision.</summary>
        private ulong _revision;

        /// <summary>Stores the active notification frame.</summary>
        private RelativeSourceNotificationFrame _current;

        /// <summary>Appends one registration and binds its immutable identity to public dispatch.</summary>
        /// <param name="handler">The weak receiver callback.</param>
        /// <returns>The new registration.</returns>
        internal RelativeSourceRegistration Register(EventHandler handler)
        {
            _identity = unchecked(_identity + 1);
            var registration = new RelativeSourceRegistration(this, handler, _identity);
            var next = new RelativeSourceRegistration[_registrations.Length + 1];
            Array.Copy(_registrations, next, _registrations.Length);
            next[^1] = registration;
            _registrations = next;
            ((INotifyCollectionChanged)_owner.Items).CollectionChanged += registration.ItemsChanged;
            return registration;
        }

        /// <summary>Reserves notification authority before any owner or application observer.</summary>
        /// <returns>The scope needed to restore the preceding frame.</returns>
        internal RelativeSourceNotificationScope Enter()
        {
            var previous = _current;
            _revision = unchecked(_revision + 1);
            _current = new(_registrations, _revision, _identity);
            return new(this, previous);
        }

        /// <summary>Restores a prior frame without allowing it to become newer than a nested commit.</summary>
        /// <param name="previous">The frame active before entry.</param>
        internal void Restore(in RelativeSourceNotificationFrame previous) => _current = previous;

        /// <summary>Retires an identity before removing it from future snapshots.</summary>
        /// <param name="registration">The subscription being retired.</param>
        internal void Remove(RelativeSourceRegistration registration)
        {
            _owner.VerifyAccess();
            if (!registration.Active)
            {
                return;
            }

            registration.Active = false;
            ((INotifyCollectionChanged)_owner.Items).CollectionChanged -= registration.ItemsChanged;
            var found = Array.IndexOf(_registrations, registration);
            if (found < 0)
            {
                return;
            }

            var next = new RelativeSourceRegistration[_registrations.Length - 1];
            Array.Copy(_registrations, 0, next, 0, found);
            Array.Copy(_registrations, found + 1, next, found, next.Length - found);
            _registrations = next;
        }

        /// <summary>Delivers one public callback, reconciling independent consumers only if it fails.</summary>
        /// <param name="registration">The identity captured by the public multicast delegate.</param>
        /// <param name="sender">The public event producer.</param>
        internal void DeliverPublic(RelativeSourceRegistration registration, object? sender)
        {
            if (!ReferenceEquals(sender, _owner.Items))
            {
                return;
            }

            var frame = _current;
            if (!Eligible(registration, frame))
            {
                return;
            }

            try
            {
                Invoke(registration, frame);
            }
            catch (Exception error)
            {
                var original = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error);
                Runtime.ExceptionServices.ExceptionDispatchInfo? failure = original;
                DrainAfterFailure(frame, ref failure);
                original.Throw();
            }
        }

        /// <summary>Notifies the private consumers of an already committed realization.</summary>
        internal void PublishCommitted()
        {
            var scope = Enter();
            Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
            try
            {
                var frame = _current;
                foreach (var registration in frame.Eligible!)
                {
                    if (!Eligible(registration, frame))
                    {
                        continue;
                    }

                    try
                    {
                        Invoke(registration, frame);
                    }
                    catch (Exception error)
                    {
                        failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error);
                    }
                }
            }
            finally
            {
                scope.Restore();
            }

            failure?.Throw();
        }

        /// <summary>Checks entry membership, retirement, visitation, and revision authority.</summary>
        /// <param name="registration">The candidate subscription.</param>
        /// <param name="frame">The entry frame.</param>
        /// <returns>Whether this frame may deliver the registration.</returns>
        private bool Eligible(RelativeSourceRegistration registration, in RelativeSourceNotificationFrame frame) =>
            frame.Eligible is not null && _revision == frame.Revision && registration.Active &&
            registration.Identity <= frame.Cutoff && registration.LastVisited != frame.Revision;

        /// <summary>Marks delivery before calling application code to prevent duplicate reconciliation.</summary>
        /// <param name="registration">The eligible subscription.</param>
        /// <param name="frame">The current entry frame.</param>
        private void Invoke(RelativeSourceRegistration registration, in RelativeSourceNotificationFrame frame)
        {
            registration.LastVisited = frame.Revision;
            registration.Handler(_owner, EventArgs.Empty);
        }

        /// <summary>Reconciles remaining private consumers without masking the original public failure.</summary>
        /// <param name="frame">The failing callback's entry snapshot.</param>
        /// <param name="failure">The original public subscriber failure.</param>
        private void DrainAfterFailure(in RelativeSourceNotificationFrame frame, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
        {
            foreach (var registration in frame.Eligible!)
            {
                if (!Eligible(registration, frame))
                {
                    continue;
                }

                try
                {
                    Invoke(registration, frame);
                }
                catch (Exception error)
                {
                    failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error);
                }
            }
        }
    }

    /// <summary>Binds one immutable identity to its public scheduling delegate.</summary>
    /// <param name="registry">The subscription owner.</param>
    /// <param name="handler">The weak receiver callback.</param>
    /// <param name="identity">The immutable registration identity.</param>
    internal sealed class RelativeSourceRegistration(RelativeSourceRegistry registry, EventHandler handler, ulong identity) : IDisposable
    {
        /// <summary>Stores the subscription owner.</summary>
        private readonly RelativeSourceRegistry _registry = registry;

        /// <summary>Gets the weak receiver callback.</summary>
        internal EventHandler Handler { get; } = handler;

        /// <summary>Gets the immutable subscription identity.</summary>
        internal ulong Identity { get; } = identity;

        /// <summary>Gets or sets the last delivered revision.</summary>
        internal ulong LastVisited { get; set; }

        /// <summary>Gets or sets whether the subscription remains registered.</summary>
        internal bool Active { get; set; } = true;

        /// <inheritdoc/>
        public void Dispose() => _registry.Remove(this);

        /// <summary>Delivers only the identity captured when this delegate was subscribed.</summary>
        /// <param name="sender">The notifying collection.</param>
        /// <param name="args">The collection delta.</param>
        internal void ItemsChanged(object? sender, NotifyCollectionChangedEventArgs args) => _registry.DeliverPublic(this, sender);
    }
}

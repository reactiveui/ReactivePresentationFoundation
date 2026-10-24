// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks exact deferred acceptance, callback authority and failure cleanup.</summary>
public sealed class DeferredCurrentPublicationAuthorityTests
{
    /// <summary>The original typed value.</summary>
    private const string Original = "original";

    /// <summary>The deferred accepted value.</summary>
    private const string Accepted = "accepted";

    /// <summary>The nested winner.</summary>
    private const string Winner = "winner";

    /// <summary>The physical text before replacement.</summary>
    private const string Edited = "a!bcd";

    /// <summary>The observed original and accepted transition.</summary>
    private static readonly object?[] ExpectedTransition = [Original, Accepted];

    /// <summary>Ordinary coercion reads the actual old deferred entry and snapshots only actual getter reads.</summary>
    /// <param name="current">Whether the replacement is a current value.</param>
    /// <param name="readOld">Whether the coercer reads the previous effective value.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task CoercionSeesActualPreviousDeferredEntry(bool current, bool readOld)
    {
        var owner = new Owner();
        owner.SetValue(Owner.TextProperty, Original);
        var physical = Edited;
        owner.InstallDeferredCurrentValueRequest(Owner.TextProperty, () => physical);
        object? reported = null;
        var coerces = 0;
        owner.Coercing = value =>
        {
            coerces++;
            if (readOld)
            {
                reported = owner.GetValue(Owner.TextProperty);
            }

            return value;
        };
        if (current)
        {
            owner.SetCurrentValue(Owner.TextProperty, Accepted);
        }
        else
        {
            owner.SetValue(Owner.TextProperty, Accepted);
        }

        physical = Winner;
        await Assert.That(coerces).IsEqualTo(1);
        await Assert.That(reported).IsEqualTo(readOld ? Edited : null);
        await Assert.That(owner.LastChange.OldValue).IsEqualTo(readOld ? Edited : Winner);
        await Assert.That(owner.GetValue(Owner.TextProperty)).IsEqualTo(Accepted);
    }

    /// <summary>A throwing replacement coercer preserves unread live state or an actual old getter cache.</summary>
    /// <param name="current">Whether to assign a current value.</param>
    /// <param name="readOld">Whether coercion reads the old effective entry.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task ThrowingCoercionPreservesPriorAcceptedEntry(bool current, bool readOld)
    {
        var owner = new Owner();
        owner.SetValue(Owner.TextProperty, Original);
        var physical = Edited;
        owner.InstallDeferredCurrentValueRequest(Owner.TextProperty, () => physical);
        var first = new InvalidOperationException("first");
        owner.Coercing = _ =>
        {
            if (readOld)
            {
                _ = owner.GetValue(Owner.TextProperty);
            }

            throw first;
        };
        Exception? caught = null;
        try
        {
            if (current)
            {
                owner.SetCurrentValue(Owner.TextProperty, Accepted);
            }
            else
            {
                owner.SetValue(Owner.TextProperty, Accepted);
            }
        }
        catch (InvalidOperationException exception)
        {
            caught = exception;
        }

        physical = Winner;
        await Assert.That(caught).IsSameReferenceAs(first);
        await Assert.That(owner.GetValue(Owner.TextProperty)).IsEqualTo(readOld ? Edited : Winner);
        await Assert.That(owner.ReadLocalValue(Owner.TextProperty)).IsEqualTo(readOld ? Edited : Winner);
    }

    /// <summary>An installer losing origin lookup cannot publish the nested winner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OriginReentryCannotBorrowNestedRequest()
    {
        var owner = new Owner();
        var previous = owner.CaptureDeferredCurrentValue(Owner.TextProperty);
        owner.ReadingStyle = () => owner.InstallDeferredCurrentValueRequest(Owner.TextProperty, static () => Winner);
        var calls = 0;
        owner.PublishAcceptedDeferredMutation(Owner.TextProperty, previous, () =>
        {
            calls++;
            return Accepted;
        });
        await Assert.That(owner.Changes).IsEqualTo(0);
        await Assert.That(calls).IsEqualTo(0);
        await Assert.That(owner.GetValue(Owner.TextProperty)).IsEqualTo(Winner);
    }

    /// <summary>Every callback boundary rejects stale observer resolution.</summary>
    /// <param name="boundary">The boundary that reenters.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("prepare")]
    [Arguments("begin")]
    [Arguments("enter")]
    public async Task ReentrantScopeCannotResolveRetiredRequest(string boundary)
    {
        var owner = new Owner();
        owner.SetValue(Owner.TextProperty, Original);
        using var subscription = owner.ObserveValue(Owner.TextProperty).Subscribe(new Observer(static _ => { }));
        owner.Boundary = boundary;
        owner.Reenter = () => owner.SetValue(Owner.TextProperty, Winner);
        var calls = 0;
        owner.PublishAcceptedDeferredMutation(Owner.TextProperty, owner.CaptureDeferredCurrentValue(Owner.TextProperty), () =>
        {
            calls++;
            return Accepted;
        });
        await Assert.That(calls).IsEqualTo(0);
        await Assert.That(owner.GetValue(Owner.TextProperty)).IsEqualTo(Winner);
    }

    /// <summary>A getter in the begin scope can cache without defeating typed delivery.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BeginGetterDoesNotLoseObserverTransition()
    {
        var owner = new Owner();
        owner.SetValue(Owner.TextProperty, Original);
        var observed = new List<object?>();
        using var subscription = owner.ObserveValue(Owner.TextProperty).Subscribe(new Observer(observed.Add));
        owner.Boundary = "begin";
        owner.Reenter = () => _ = owner.GetValue(Owner.TextProperty);
        owner.PublishAcceptedDeferredMutation(Owner.TextProperty, owner.CaptureDeferredCurrentValue(Owner.TextProperty), static () => Accepted);
        await Assert.That(observed.ToArray()).IsEquivalentTo(ExpectedTransition);
    }

    /// <summary>Metadata failure still balances accepted cleanup and preserves the original exception.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MetadataFailureCompletesAcceptedPublication()
    {
        var owner = new Owner();
        owner.SetValue(Owner.TextProperty, Original);
        var completed = owner.Completed;
        var ended = owner.Ended;
        var first = new InvalidOperationException("metadata");
        owner.MetadataFailure = first;
        owner.CompletionFailure = new InvalidOperationException("cleanup");
        Exception? caught = null;
        try
        {
            owner.PublishAcceptedDeferredMutation(Owner.TextProperty, owner.CaptureDeferredCurrentValue(Owner.TextProperty), static () => Accepted);
        }
        catch (InvalidOperationException exception)
        {
            caught = exception;
        }

        await Assert.That(caught).IsSameReferenceAs(first);
        await Assert.That(owner.Completed).IsEqualTo(completed + 1);
        await Assert.That(owner.Ended).IsEqualTo(ended + 1);
        await Assert.That(owner.GetValue(Owner.TextProperty)).IsEqualTo(Accepted);
    }

    /// <summary>Capturing an uninitialized default invokes no virtual fallback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CaptureDefaultIsCallbackFree()
    {
        var owner = new Owner { RejectFallback = true };
        var previous = owner.CaptureDeferredCurrentValue(Owner.TextProperty);
        owner.PublishAcceptedDeferredMutation(Owner.TextProperty, previous, static () => Accepted);
        await Assert.That(owner.LastChange.OldValue).IsEqualTo(string.Empty);
    }

    /// <summary>Exposes actual publication scope callbacks.</summary>
    private sealed class Owner : DependencyObject
    {
        /// <summary>The target property.</summary>
        internal static readonly DependencyProperty TextProperty = DependencyProperty.Register(
            "AuthorityText",
            typeof(string),
            typeof(Owner),
            new(
            string.Empty,
            static (owner, change) =>
        {
            var target = (Owner)owner;
            target.LastChange = change;
            target.Changes++;
            if (target.MetadataFailure is not { } failure)
            {
                return;
            }

            throw failure;
        },
            static (owner, value) => ((Owner)owner).Coercing?.Invoke(value) ?? value));

        /// <summary>Gets or sets the ordinary metadata coercer.</summary>
        internal Func<object?, object?>? Coercing { get; set; }

        /// <summary>Gets or sets the next style-lookup action.</summary>
        internal Action? ReadingStyle { get; set; }

        /// <summary>Gets or sets the next publication action.</summary>
        internal Action? Reenter { get; set; }

        /// <summary>Gets or sets the selected scope boundary.</summary>
        internal string? Boundary { get; set; }

        /// <summary>Gets or sets the metadata failure.</summary>
        internal Exception? MetadataFailure { get; set; }

        /// <summary>Gets or sets the completion failure.</summary>
        internal Exception? CompletionFailure { get; set; }

        /// <summary>Gets or sets whether virtual fallback must remain untouched.</summary>
        internal bool RejectFallback { get; set; }

        /// <summary>Gets or sets the last event.</summary>
        internal DependencyPropertyChangedEventArgs LastChange { get; set; }

        /// <summary>Gets or sets the metadata invocation count.</summary>
        internal int Changes { get; set; }

        /// <summary>Gets the completion count.</summary>
        internal int Completed { get; private set; }

        /// <summary>Gets the end count.</summary>
        internal int Ended { get; private set; }

        /// <inheritdoc/>
        internal override object? PreparePropertyPublication(DependencyPropertyChangedEventArgs args)
        {
            InvokeBoundary("prepare");
            return new();
        }

        /// <inheritdoc/>
        internal override void EnterPropertyCommit(DependencyPropertyChangedEventArgs args, object token) => InvokeBoundary("enter");

        /// <inheritdoc/>
        protected override object? BeginPropertyChange(DependencyPropertyChangedEventArgs args)
        {
            InvokeBoundary("begin");
            return null;
        }

        /// <inheritdoc/>
        protected override void EndPropertyChange(DependencyPropertyChangedEventArgs args, object? state) => Ended++;

        /// <inheritdoc/>
        protected override void OnEffectiveValueCommitted(DependencyPropertyChangedEventArgs args)
        {
            Completed++;
            if (CompletionFailure is not { } failure)
            {
                return;
            }

            throw failure;
        }

        /// <inheritdoc/>
        protected override object? ResolveFallbackValue(DependencyProperty dependencyProperty) =>
            RejectFallback ? throw new InvalidOperationException("unexpected fallback") : base.ResolveFallbackValue(dependencyProperty);

        /// <inheritdoc/>
        protected override bool TryGetDefaultStyleValue(DependencyProperty dependencyProperty, out object? value)
        {
            var action = ReadingStyle;
            ReadingStyle = null;
            action?.Invoke();
            return base.TryGetDefaultStyleValue(dependencyProperty, out value);
        }

        /// <summary>Runs a one-shot scope callback.</summary>
        /// <param name="boundary">The scope identity.</param>
        private void InvokeBoundary(string boundary)
        {
            if (Boundary != boundary)
            {
                return;
            }

            var action = Reenter;
            Reenter = null;
            action?.Invoke();
        }
    }

    /// <summary>Records ordinary observer values.</summary>
    /// <param name="next">The recording callback.</param>
    private sealed class Observer(Action<object?> next) : IObserver<object?>
    {
        /// <inheritdoc/>
        public void OnNext(object? value) => next(value);

        /// <inheritdoc/>
        public void OnError(Exception error) => throw error;

        /// <inheritdoc/>
        public void OnCompleted() { }
    }
}

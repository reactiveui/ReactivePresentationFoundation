// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks RPF's internal physical publication authority during callback reentry.</summary>
public sealed partial class DependencyPropertyRecoveryPublicationParity
{
    /// <summary>The original source value.</summary>
    private const string ReentryOriginal = "original";

    /// <summary>The accepted physical value.</summary>
    private const string ReentryPhysical = "physical";

    /// <summary>The newer current value.</summary>
    private const string ReentryWinner = "winner";

    /// <summary>The pending source value.</summary>
    private const string ReentryLater = "later";

    /// <summary>The trusted physical coercer.</summary>
    private static readonly CoerceValueCallback ReentryTrustedCoercion = static (_, value) => value;

    /// <summary>The expected nested notification.</summary>
    private static readonly object?[] ReentryExpected = [ReentryWinner];

    /// <summary>A newer current request survives physical publication scope reentry, including a throwing callback.</summary>
    /// <param name="boundary">The physical publication callback that reenters.</param>
    /// <param name="throws">Whether the callback throws after accepting the newer current request.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments("prepare", false)]
    [Arguments("prepare", true)]
    [Arguments("begin", false)]
    [Arguments("begin", true)]
    public async Task NewCurrentRequestSurvivesPhysicalPublicationCallback(string boundary, bool throws)
    {
        var owner = new ReentryOwner();
        owner.SetValue(ReentryOwner.TextProperty, ReentryOriginal);
        var changes = new List<object?>();
        using var subscription = owner.ObserveValue(ReentryOwner.TextProperty).Subscribe(new ReentryObserver(changes.Add));
        changes.Clear();
        owner.Changes.Clear();
        var expected = new InvalidOperationException("callback failure");
        owner.Boundary = boundary;
        owner.Reenter = () =>
        {
            owner.SetCurrentValue(ReentryOwner.TextProperty, ReentryWinner);
            if (!throws)
            {
                return;
            }

            throw expected;
        };
        var projectionCalls = 0;
        Exception? caught = null;
        try
        {
            owner.PublishPhysicalCurrentValue(
                ReentryOwner.TextProperty,
                owner.CaptureDeferredCurrentValue(ReentryOwner.TextProperty),
                ReentryPhysical,
                () =>
                {
                    projectionCalls++;
                    return ReentryPhysical;
                },
                ReentryTrustedCoercion);
        }
        catch (InvalidOperationException exception)
        {
            caught = exception;
        }

        await Assert.That(ReferenceEquals(caught, throws ? expected : null)).IsTrue();
        await Assert.That(projectionCalls).IsEqualTo(0);
        await Assert.That(owner.GetValue(ReentryOwner.TextProperty)).IsEqualTo(ReentryWinner);
        await Assert.That(owner.HasCurrentValueModifier(ReentryOwner.TextProperty)).IsTrue();
        await Assert.That(owner.HasPhysicalValueModifier(ReentryOwner.TextProperty)).IsFalse();
        await Assert.That(changes.ToArray()).IsEquivalentTo(ReentryExpected);
        await Assert.That(owner.Changes.ToArray()).IsEquivalentTo(ReentryExpected);
    }

    /// <summary>A source write begun before a nested physical acceptance cannot retire that newer physical request.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task OlderPendingSourceWriteCannotRetirePhysicalPublication()
    {
        var owner = new ReentryOwner();
        owner.SetValue(ReentryOwner.TextProperty, ReentryOriginal);
        var projectionCalls = 0;
        owner.Coercing = () => owner.PublishPhysicalCurrentValue(
            ReentryOwner.TextProperty,
            owner.CaptureDeferredCurrentValue(ReentryOwner.TextProperty),
            ReentryPhysical,
            () =>
            {
                projectionCalls++;
                return ReentryPhysical;
            },
            ReentryTrustedCoercion);

        owner.SetValue(ReentryOwner.TextProperty, ReentryLater);

        await Assert.That(owner.HasPhysicalValueModifier(ReentryOwner.TextProperty)).IsTrue();
        await Assert.That(projectionCalls).IsEqualTo(1);
        await Assert.That(owner.GetValue(ReentryOwner.TextProperty)).IsEqualTo(ReentryPhysical);
        await Assert.That(projectionCalls).IsEqualTo(TwoFactoryCalls);
        owner.SetValue(ReentryOwner.TextProperty, ReentryWinner);
        await Assert.That(owner.GetValue(ReentryOwner.TextProperty)).IsEqualTo(ReentryWinner);
        await Assert.That(owner.HasPhysicalValueModifier(ReentryOwner.TextProperty)).IsFalse();
    }

    /// <summary>Exposes one-shot RPF publication and coercion callbacks.</summary>
    private sealed class ReentryOwner : DependencyObject
    {
        /// <summary>The tested property.</summary>
        internal static readonly DependencyProperty TextProperty = DependencyProperty.Register(
            "PhysicalReentryText",
            typeof(string),
            typeof(ReentryOwner),
            new(string.Empty, static (owner, change) => ((ReentryOwner)owner).Changes.Add(change.NewValue), static (owner, value) =>
            {
                var target = (ReentryOwner)owner;
                var action = target.Coercing;
                target.Coercing = null;
                action?.Invoke();
                return value;
            }));

        /// <summary>Gets metadata notifications.</summary>
        internal List<object?> Changes { get; } = [];

        /// <summary>Gets or sets the callback boundary.</summary>
        internal string? Boundary { get; set; }

        /// <summary>Gets or sets the one-shot reentrant action.</summary>
        internal Action? Reenter { get; set; }

        /// <summary>Gets or sets the one-shot coercion action.</summary>
        internal Action? Coercing { get; set; }

        /// <inheritdoc/>
        internal override object? PreparePropertyPublication(DependencyPropertyChangedEventArgs args)
        {
            InvokeBoundary("prepare");
            return null;
        }

        /// <inheritdoc/>
        protected override object? BeginPropertyChange(DependencyPropertyChangedEventArgs args)
        {
            InvokeBoundary("begin");
            return null;
        }

        /// <summary>Invokes the selected one-shot callback.</summary>
        /// <param name="boundary">The current boundary.</param>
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

    /// <summary>Records typed observer values.</summary>
    /// <param name="next">The recording callback.</param>
    private sealed class ReentryObserver(Action<object?> next) : IObserver<object?>
    {
        /// <inheritdoc/>
        public void OnNext(object? value) => next(value);

        /// <inheritdoc/>
        public void OnError(Exception error) => throw error;

        /// <inheritdoc/>
        public void OnCompleted() { }
    }
}

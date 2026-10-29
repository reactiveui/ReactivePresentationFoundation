// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the internal boundary used to validate local-value projections.</summary>
public sealed class DependencyPropertyRecoveryPublicationParityTests
{
    /// <summary>The assigned value retained across rejected reads.</summary>
    private const string Assigned = "assigned";

    /// <summary>The independently accepted current value.</summary>
    private const string Current = "current";

    /// <summary>The custom-coerced physical value.</summary>
    private const string CustomCoerced = "coerced:assigned";

    /// <summary>The canonical dependency-property argument name.</summary>
    private const string DependencyPropertyParameter = "dp";

    /// <summary>The expected number of validation requests in a paired read.</summary>
    private const int PairedRequests = 2;

    /// <summary>The number of projections before effective materialization completes.</summary>
    private const int ProjectionReads = 2;

    /// <summary>The maximum time to wait for a foreign-thread read.</summary>
    private const int JoinSeconds = 5;

    /// <summary>The physical publisher's trusted identity coercion callback.</summary>
    private static readonly CoerceValueCallback TrustedCoercion = static (_, value) => value;

    /// <summary>Preserves ordinary local reads when no type overrides the internal hook.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task OrdinaryDependencyObjectRetainsLocalReadBehavior()
    {
        var owner = new DependencyObject();
        owner.SetValue(ReadOwner.ValueProperty, Assigned);

        var local = owner.ReadLocalValue(ReadOwner.ValueProperty);
        var snapshot = owner.GetLocalValueEnumerator();

        await Assert.That(local).IsEqualTo(Assigned);
        await Assert.That(snapshot.Count).IsEqualTo(1);
        await Assert.That(snapshot.MoveNext()).IsTrue();
        await Assert.That(ReferenceEquals(snapshot.Current.Property, ReadOwner.ValueProperty)).IsTrue();
        await Assert.That(snapshot.Current.Value).IsEqualTo(Assigned);
    }

    /// <summary>Passes the property identity or an enumeration marker exactly once per public read.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task LocalAndEnumerationReadsUseDistinctRequests()
    {
        var owner = new ReadOwner();
        owner.SetValue(ReadOwner.ValueProperty, Assigned);
        owner.Requests.Clear();

        var local = owner.ReadLocalValue(ReadOwner.ValueProperty);
        var snapshot = owner.GetLocalValueEnumerator();

        await Assert.That(local).IsEqualTo(Assigned);
        await Assert.That(snapshot.Count).IsEqualTo(1);
        await Assert.That(owner.Requests.Count).IsEqualTo(PairedRequests);
        await Assert.That(ReferenceEquals(owner.Requests[0], ReadOwner.ValueProperty)).IsTrue();
        await Assert.That(owner.Requests[1] is null).IsTrue();
    }

    /// <summary>Preserves the accepted local value and the original exception when validation rejects reads.</summary>
    /// <param name="enumeration">Whether the attempted read is an enumeration.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RejectedReadLeavesAcceptedValueUnchanged(bool enumeration)
    {
        var owner = new ReadOwner();
        owner.SetValue(ReadOwner.ValueProperty, Assigned);
        owner.Requests.Clear();
        var expected = new InvalidOperationException("local-read failure");
        owner.Failure = expected;

        Exception? actual = null;
        try
        {
            if (enumeration)
            {
                _ = owner.GetLocalValueEnumerator();
            }
            else
            {
                _ = owner.ReadLocalValue(ReadOwner.ValueProperty);
            }
        }
        catch (Exception exception)
        {
            actual = exception;
        }

        owner.Failure = null;
        var retained = owner.ReadLocalValue(ReadOwner.ValueProperty);
        await Assert.That(ReferenceEquals(actual, expected)).IsTrue();
        await Assert.That(retained).IsEqualTo(Assigned);
        await Assert.That(owner.HasLocalValue(ReadOwner.ValueProperty)).IsTrue();
        await Assert.That(owner.Requests.Count).IsEqualTo(PairedRequests);
        await Assert.That(enumeration ? owner.Requests[0] is null : ReferenceEquals(owner.Requests[0], ReadOwner.ValueProperty)).IsTrue();
    }

    /// <summary>Runs null and owner-thread validation before invoking the internal read hook.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task ArgumentAndThreadFailuresPrecedeHook()
    {
        var owner = new ReadOwner();
        Exception? nullFailure = null;
        Exception? threadFailure = null;
        try
        {
            _ = owner.ReadLocalValue(null!);
        }
        catch (Exception exception)
        {
            nullFailure = exception;
        }

        var thread = new Thread(() =>
        {
            try
            {
                _ = owner.ReadLocalValue(ReadOwner.ValueProperty);
            }
            catch (Exception exception)
            {
                threadFailure = exception;
            }
        });
        thread.Start();
        var joined = thread.Join(TimeSpan.FromSeconds(JoinSeconds));

        await Assert.That(joined).IsTrue();
        await Assert.That(nullFailure is ArgumentNullException { ParamName: DependencyPropertyParameter }).IsTrue();
        await Assert.That(threadFailure is InvalidOperationException).IsTrue();
        await Assert.That(owner.Requests.Count).IsEqualTo(0);
    }

    /// <summary>Preserves frozen local snapshots while still invoking the hook after cross-thread access is allowed.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task FrozenReadsRemainAvailableOnAnotherThread()
    {
        var owner = new ReadFreezable();
        owner.SetValue(ReadOwner.ValueProperty, Assigned);
        owner.Freeze();
        owner.Requests.Clear();
        object? local = null;
        int count = -1;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                local = owner.ReadLocalValue(ReadOwner.ValueProperty);
                count = owner.GetLocalValueEnumerator().Count;
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.Start();
        var joined = thread.Join(TimeSpan.FromSeconds(JoinSeconds));

        await Assert.That(joined).IsTrue();
        await Assert.That(failure is null).IsTrue();
        await Assert.That(local).IsEqualTo(Assigned);
        await Assert.That(count).IsEqualTo(1);
        await Assert.That(owner.Requests.Count).IsEqualTo(PairedRequests);
        await Assert.That(ReferenceEquals(owner.Requests[0], ReadOwner.ValueProperty)).IsTrue();
        await Assert.That(owner.Requests[1] is null).IsTrue();
    }

    /// <summary>Checks that projection classification never invokes the physical factory.</summary>
    /// <param name="current">Whether a genuine accepted current value precedes the projection.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ProjectionClassificationDoesNotResolveFactory(bool current)
    {
        var owner = new ReadOwner();
        if (current)
        {
            owner.SetCurrentValue(ReadOwner.ValueProperty, Current);
        }

        var calls = 0;
        owner.InstallDeferredCurrentValueRequest(ReadOwner.ValueProperty, () =>
        {
            calls++;
            return Assigned;
        });

        var unmasked = owner.HasUnmaskedPhysicalValueProjection(ReadOwner.ValueProperty);
        await Assert.That(unmasked).IsEqualTo(!current);
        await Assert.That(calls).IsEqualTo(0);
    }

    /// <summary>Distinguishes noncaching local projection from an accepted effective cache.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task ProjectionClassificationTracksEffectiveMaterialization()
    {
        var owner = new ReadOwner();
        var calls = 0;
        owner.InstallDeferredCurrentValueRequest(ReadOwner.ValueProperty, () =>
        {
            calls++;
            return Assigned;
        });

        var local = owner.ReadLocalValue(ReadOwner.ValueProperty);
        var afterLocal = owner.HasUnmaskedPhysicalValueProjection(ReadOwner.ValueProperty);
        var effective = owner.GetValue(ReadOwner.ValueProperty);
        var afterEffective = owner.HasUnmaskedPhysicalValueProjection(ReadOwner.ValueProperty);

        await Assert.That(local).IsEqualTo(Assigned);
        await Assert.That(afterLocal).IsTrue();
        await Assert.That(effective).IsEqualTo(Assigned);
        await Assert.That(afterEffective).IsFalse();
        await Assert.That(calls).IsEqualTo(ProjectionReads);
    }

    /// <summary>Distinguishes a custom-coerced physical base from an unmasked deferred factory.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task CustomCoercedPhysicalBaseIsNotUnmasked()
    {
        var owner = new CustomCoercionOwner();
        owner.SetValue(CustomCoercionOwner.ValueProperty, Current);
        var calls = 0;
        owner.PublishPhysicalCurrentValue(
            CustomCoercionOwner.ValueProperty,
            owner.CaptureDeferredCurrentValue(CustomCoercionOwner.ValueProperty),
            Assigned,
            () =>
            {
                calls++;
                return Assigned;
            },
            TrustedCoercion);

        var physical = owner.HasPhysicalValueModifier(CustomCoercionOwner.ValueProperty);
        var current = owner.HasCurrentValueModifier(CustomCoercionOwner.ValueProperty);
        var unmasked = owner.HasUnmaskedPhysicalValueProjection(CustomCoercionOwner.ValueProperty);
        await Assert.That(physical).IsTrue();
        await Assert.That(current).IsFalse();
        await Assert.That(unmasked).IsFalse();
        await Assert.That(calls).IsEqualTo(0);
        await Assert.That(owner.GetValue(CustomCoercionOwner.ValueProperty)).IsEqualTo(CustomCoerced);
    }

    /// <summary>Exposes genuine custom coercion distinct from the trusted physical callback.</summary>
    private sealed class CustomCoercionOwner : DependencyObject
    {
        /// <summary>Identifies the custom-coerced local value.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "RecoveryCustomCoercionValue",
            typeof(string),
            typeof(CustomCoercionOwner),
            new(string.Empty, null, static (_, value) => $"coerced:{value}"));
    }

    /// <summary>A read validator that records requests without replacing property semantics.</summary>
    private sealed class ReadOwner : DependencyObject
    {
        /// <summary>Identifies the test local value.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "RecoveryReadValue",
            typeof(string),
            typeof(DependencyObject),
            new(string.Empty));

        /// <summary>Gets the requests received by the hook.</summary>
        public List<DependencyProperty?> Requests { get; } = [];

        /// <summary>Gets or sets the optional exception to propagate.</summary>
        public Exception? Failure { get; set; }

        /// <inheritdoc/>
        internal override void ValidateLocalValueRead(DependencyProperty? property)
        {
            Requests.Add(property);
            if (Failure is not { } failure)
            {
                return;
            }

            throw failure;
        }
    }

    /// <summary>A freezable read validator used to exercise frozen snapshots.</summary>
    private sealed class ReadFreezable : Freezable
    {
        /// <summary>Gets the requests received by the hook.</summary>
        public List<DependencyProperty?> Requests { get; } = [];

        /// <inheritdoc/>
        internal override void ValidateLocalValueRead(DependencyProperty? property) => Requests.Add(property);

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new ReadFreezable();
    }
}

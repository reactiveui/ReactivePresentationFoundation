// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises canonical explicit refresh without changing accepted property sources.</summary>
[NotInParallel]
public sealed partial class InvalidatePropertyTests
{
    /// <summary>An explicit refresh preserves a local source while recalculating its effective constraint.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task LocalSourceSurvivesEffectiveRefresh()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, Raw);
        owner.Ceiling = Constraint;
        owner.InvalidateProperty(dp: Owner.ValueProperty);
        var observation1 = Equals(owner.GetValue(Owner.ValueProperty), Constraint);
        var observation2 = Equals(owner.ReadLocalValue(Owner.ValueProperty), Raw);
        owner.Ceiling = Raw;
        owner.InvalidateProperty(Owner.ValueProperty);
        var observation3 = Equals(owner.GetValue(Owner.ValueProperty), Raw);

        await Assert.That(observation1).IsTrue().Because("Invalidation must recalculate the effective constraint.");
        await Assert.That(observation2).IsTrue().Because("Invalidation must preserve the real raw local value.");
        await Assert.That(observation3).IsTrue().Because("A later refresh must still see the preserved source.");
    }

    /// <summary>A read-only identifier permits refresh without granting raw-write authorization.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task ReadOnlyPropertyRefreshPreservesAuthorizedRawSource()
    {
        var owner = new Owner();
        owner.AssignReadOnly(Raw);
        owner.Ceiling = Constraint;
        owner.InvalidateProperty(Owner.ReadOnlyProperty);
        var observation1 = Equals(owner.GetValue(Owner.ReadOnlyProperty), Constraint);
        var observation2 = Equals(owner.ReadLocalValue(Owner.ReadOnlyProperty), Raw);
        var observation3 = Capture(() => owner.SetValue(Owner.ReadOnlyProperty, Nested)) is InvalidOperationException;

        await Assert.That(observation1).IsTrue().Because("A read-only DP must support effective reevaluation.");
        await Assert.That(observation2).IsTrue().Because("The authorized raw source must survive.");
        await Assert.That(observation3).IsTrue().Because("Invalidation must not grant raw assignment authorization.");
    }

    /// <summary>Explicit refresh of an unstored default creates no local assignment.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task UnstoredDefaultIsResolvedWithoutFabricatingLocalValue()
    {
        var owner = new Owner { Ceiling = DefaultCeiling };
        owner.InvalidateProperty(Owner.ValueProperty);
        var observation1 = Equals(owner.GetValue(Owner.ValueProperty), DefaultCeiling);
        var observation2 = ReferenceEquals(owner.ReadLocalValue(Owner.ValueProperty), DependencyProperty.UnsetValue);
        owner.InvalidateProperty(Owner.PayloadProperty);
        var observation3 = owner.GetValue(Owner.PayloadProperty) is null && ReferenceEquals(owner.ReadLocalValue(Owner.PayloadProperty), DependencyProperty.UnsetValue);

        await Assert.That(observation1).IsTrue().Because("The current metadata default must pass through coercion.");
        await Assert.That(observation2).IsTrue().Because("An explicit refresh is not a raw local assignment.");
        await Assert.That(observation3).IsTrue().Because("A null default must retain its absent local origin.");
    }

    /// <summary>Invalidation retires a current modifier and resolves the preserved raw assignment.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task InvalidationRetiresCurrentBeforeResolvingRawSource()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, Raw);
        owner.SetCurrentValue(Owner.ValueProperty, Current);
        owner.Ceiling = Constraint;
        owner.InvalidateProperty(Owner.ValueProperty);
        var observation1 = Equals(owner.GetValue(Owner.ValueProperty), Constraint);
        owner.Ceiling = Raw;
        owner.InvalidateProperty(Owner.ValueProperty);
        var observation2 = Equals(owner.GetValue(Owner.ValueProperty), Raw) && Equals(owner.ReadLocalValue(Owner.ValueProperty), Raw) && owner.CaptureRawSourceValues().Contains(Raw);

        await Assert.That(observation1).IsTrue().Because("Invalidation must coerce the original raw source.");
        await Assert.That(observation2).IsTrue().Because("Later identity invalidation reveals the original raw source.");
        await Assert.That(owner.HasCurrentValueModifier(Owner.ValueProperty)).IsFalse();
    }

    /// <summary>An admitted invalidation completes after successful metadata coercion reentry.</summary>
    /// <param name="path">The nested request path.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments("set")]
    [Arguments("current")]
    [Arguments("invalidate")]
    [Arguments("coerce")]
    [Arguments("rejected")]
    [Arguments("other-owner")]
    [Arguments("other-property")]
    public async Task NestedAcceptanceUsesExistingAuthority(string path)
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, Raw);
        var nestedRejected = true;
        owner.Coercing = _ =>
        {
            nestedRejected = ApplyNested(owner, path);
            return Outer;
        };
        owner.InvalidateProperty(Owner.ValueProperty);
        var observation1 = Equals(owner.GetValue(Owner.ValueProperty), Outer);

        if (path == "rejected")
        {
            await Assert.That(nestedRejected).IsTrue().Because("The nested invalid source must actually reject.");
        }

        await Assert.That(observation1).IsTrue().Because("The admitted outer coercer result replaces nested preparation writes.");
        await Assert.That(owner.ReadLocalValue(Owner.ValueProperty)).IsEqualTo(Raw);
    }

    /// <summary>A callback exception escapes unchanged without an implicit refresh retry.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task OriginalCoercionFailureIsNotRetried()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, Raw);
        var failure = new InvalidOperationException("Original invalidation coercer.");
        var calls = 0;
        owner.Coercing = _ =>
        {
            calls++;
            throw failure;
        };
        var observation1 = ReferenceEquals(Capture(() => owner.InvalidateProperty(Owner.ValueProperty)), failure);
        var observation2 = calls == 1 && Equals(owner.GetValue(Owner.ValueProperty), Raw);

        await Assert.That(observation1).IsTrue().Because("The original callback exception must escape.");
        await Assert.That(observation2).IsTrue().Because("A failed explicit refresh must not retry or overwrite accepted storage.");
    }

    /// <summary>Null input is rejected with the canonical public parameter identity.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task NullIdentifierUsesCanonicalParameter()
    {
        var owner = new Owner();
        var observation1 = Capture(() => owner.InvalidateProperty(null!)) is ArgumentNullException { ParamName: "dp" };

        await Assert.That(observation1).IsTrue().Because("Null must fail as the public dp argument.");
    }

    /// <summary>Frozen values cannot be recomputed through the new mutable operation.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task FrozenOwnerRejectsRefresh()
    {
        var child = new Child();
        child.SetValue(Child.ValueProperty, Raw);
        child.Freeze();
        var observation1 = Capture(() => child.InvalidateProperty(Child.ValueProperty)) is InvalidOperationException;
        var observation2 = Equals(child.GetValue(Child.ValueProperty), Raw);

        await Assert.That(observation1).IsTrue().Because("A frozen Freezable must reject mutation through invalidation.");
        await Assert.That(observation2).IsTrue().Because("The immutable value must remain unchanged.");
    }

    /// <summary>Mutable refresh remains confined to the creating thread.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task ForeignThreadRejectsBeforeCallingCoercer()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, Raw);
        var called = false;
        owner.Coercing = value =>
        {
            called = true;
            return value;
        };
        Exception? failure = null;
        var worker = new Thread(() => failure = Capture(() => owner.InvalidateProperty(Owner.ValueProperty))) { IsBackground = true };
        worker.Start();
        var observation1 = worker.Join(TimeSpan.FromSeconds(TimeoutSeconds));
        var observation2 = failure is InvalidOperationException && !called && Equals(owner.GetValue(Owner.ValueProperty), Raw);

        await Assert.That(observation1).IsTrue().Because("The foreign-thread probe must finish within its bounded lifetime.");
        await Assert.That(observation2).IsTrue().Because("Foreign refresh must fail before callback/storage side effects.");
    }
}

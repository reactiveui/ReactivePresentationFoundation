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
    public Task LocalSourceSurvivesEffectiveRefresh()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, Raw);
        owner.Ceiling = Constraint;
        owner.InvalidateProperty(dp: Owner.ValueProperty);
        Check(Equals(owner.GetValue(Owner.ValueProperty), Constraint), "Invalidation must recalculate the effective constraint.");
        Check(Equals(owner.ReadLocalValue(Owner.ValueProperty), Raw), "Invalidation must preserve the real raw local value.");
        owner.Ceiling = Raw;
        owner.InvalidateProperty(Owner.ValueProperty);
        Check(Equals(owner.GetValue(Owner.ValueProperty), Raw), "A later refresh must still see the preserved source.");
        return Task.CompletedTask;
    }

    /// <summary>A read-only identifier permits refresh without granting raw-write authorization.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ReadOnlyPropertyRefreshPreservesAuthorizedRawSource()
    {
        var owner = new Owner();
        owner.AssignReadOnly(Raw);
        owner.Ceiling = Constraint;
        owner.InvalidateProperty(Owner.ReadOnlyProperty);
        Check(Equals(owner.GetValue(Owner.ReadOnlyProperty), Constraint), "A read-only DP must support effective reevaluation.");
        Check(Equals(owner.ReadLocalValue(Owner.ReadOnlyProperty), Raw), "The authorized raw source must survive.");
        Check(Capture(() => owner.SetValue(Owner.ReadOnlyProperty, Nested)) is InvalidOperationException, "Invalidation must not grant raw assignment authorization.");
        return Task.CompletedTask;
    }

    /// <summary>Explicit refresh of an unstored default creates no local assignment.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task UnstoredDefaultIsResolvedWithoutFabricatingLocalValue()
    {
        var owner = new Owner { Ceiling = DefaultCeiling };
        owner.InvalidateProperty(Owner.ValueProperty);
        Check(Equals(owner.GetValue(Owner.ValueProperty), DefaultCeiling), "The current metadata default must pass through coercion.");
        Check(ReferenceEquals(owner.ReadLocalValue(Owner.ValueProperty), DependencyProperty.UnsetValue), "An explicit refresh is not a raw local assignment.");
        owner.InvalidateProperty(Owner.PayloadProperty);
        Check(
            owner.GetValue(Owner.PayloadProperty) is null && ReferenceEquals(owner.ReadLocalValue(Owner.PayloadProperty), DependencyProperty.UnsetValue),
            "A null default must retain its absent local origin.");
        return Task.CompletedTask;
    }

    /// <summary>Current modifiers remain accepted below coercion because refresh replaces no raw source.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task CurrentModifierSurvivesRepeatedRefresh()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, Raw);
        owner.SetCurrentValue(Owner.ValueProperty, Current);
        owner.Ceiling = Constraint;
        owner.InvalidateProperty(Owner.ValueProperty);
        Check(Equals(owner.GetValue(Owner.ValueProperty), Constraint), "Coercion must constrain the accepted current modifier.");
        owner.Ceiling = Raw;
        owner.InvalidateProperty(Owner.ValueProperty);
        Check(Equals(owner.GetValue(Owner.ValueProperty), Current) && Equals(owner.ReadLocalValue(Owner.ValueProperty), Raw), "A refresh must neither retire current nor replace its raw source.");
        return Task.CompletedTask;
    }

    /// <summary>Only actual same-property accepted work obsoletes an enclosing ordinary refresh.</summary>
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
    public Task NestedAcceptanceUsesExistingAuthority(string path)
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, Raw);
        owner.Coercing = _ =>
        {
            ApplyNested(owner, path);
            return Outer;
        };
        owner.InvalidateProperty(Owner.ValueProperty);
        var expected = path switch { "set" => Nested, "current" => Current, "invalidate" or "coerce" => Raw, _ => Outer };
        Check(Equals(owner.GetValue(Owner.ValueProperty), expected), "The ordinary refresh must retain the existing accepted-source authority policy.");
        return Task.CompletedTask;
    }

    /// <summary>A callback exception escapes unchanged without an implicit refresh retry.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task OriginalCoercionFailureIsNotRetried()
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
        Check(ReferenceEquals(Capture(() => owner.InvalidateProperty(Owner.ValueProperty)), failure), "The original callback exception must escape.");
        Check(calls == 1 && Equals(owner.GetValue(Owner.ValueProperty), Raw), "A failed explicit refresh must not retry or overwrite accepted storage.");
        return Task.CompletedTask;
    }

    /// <summary>Null input is rejected with the canonical public parameter identity.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task NullIdentifierUsesCanonicalParameter()
    {
        var owner = new Owner();
        Check(Capture(() => owner.InvalidateProperty(null!)) is ArgumentNullException { ParamName: "dp" }, "Null must fail as the public dp argument.");
        return Task.CompletedTask;
    }

    /// <summary>Frozen values cannot be recomputed through the new mutable operation.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task FrozenOwnerRejectsRefresh()
    {
        var child = new Child();
        child.SetValue(Child.ValueProperty, Raw);
        child.Freeze();
        Check(Capture(() => child.InvalidateProperty(Child.ValueProperty)) is InvalidOperationException, "A frozen Freezable must reject mutation through invalidation.");
        Check(Equals(child.GetValue(Child.ValueProperty), Raw), "The immutable value must remain unchanged.");
        return Task.CompletedTask;
    }

    /// <summary>Mutable refresh remains confined to the creating thread.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ForeignThreadRejectsBeforeCallingCoercer()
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
        Check(worker.Join(TimeSpan.FromSeconds(TimeoutSeconds)), "The foreign-thread probe must finish within its bounded lifetime.");
        Check(failure is InvalidOperationException && !called && Equals(owner.GetValue(Owner.ValueProperty), Raw), "Foreign refresh must fail before callback/storage side effects.");
        return Task.CompletedTask;
    }
}

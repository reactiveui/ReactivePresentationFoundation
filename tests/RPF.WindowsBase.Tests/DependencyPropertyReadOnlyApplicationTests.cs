// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks registration authority, validation before application and failure recovery.</summary>
public sealed partial class DependencyPropertyReadOnlyApplicationTests
{
    /// <summary>The value written through the returned authorization key.</summary>
    private const int AssignedValue = 2;

    /// <summary>The global validation followed by a successful application.</summary>
    private const string SuccessfulTrace = "validate,validate,apply";

    /// <summary>The attached registration validates once before applying supplied metadata.</summary>
    private const string SuccessfulAttachedTrace = "validate,apply";

    /// <summary>Both entry points expose read-only authority during application and preserve the returned key.</summary>
    /// <param name="attached">Whether registration uses the attached entry point.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReadOnlyAuthorityPrecedesApplicationAndSurvivesOverride(bool attached)
    {
        var ordinary = new ApplicationMetadata();
        var normal = DependencyProperty.Register($"OrdinaryApplication_{attached}", typeof(int), typeof(Owner), ordinary);
        var metadata = new ApplicationMetadata();
        var key = Register($"SuccessfulApplication_{attached}", attached, metadata, metadata.Validate);
        var property = key.DependencyProperty;
        var registrationTrace = string.Join(',', metadata.Trace);
        var owner = new Owner();
        var publicWrite = Capture(() => owner.SetValue(property, AssignedValue));
        owner.Assign(key, AssignedValue);
        var value = owner.GetValue(property);
        var derived = new ApplicationMetadata();
        key.OverrideMetadata(typeof(DerivedOwner), derived);
        var derivedOwner = new DerivedOwner();
        derivedOwner.Assign(key, AssignedValue);
        var derivedValue = derivedOwner.GetValue(property);
        await Assert.That(ordinary.ObservedReadOnly || normal.ReadOnly).IsFalse();
        await Assert.That(metadata.ObservedReadOnly && property.ReadOnly).IsTrue();
        await Assert.That(metadata.AppliedProperty).IsSameReferenceAs(property);
        await Assert.That(metadata.TargetType).IsEqualTo(attached ? null : typeof(Owner));
        await Assert.That(metadata.SealedDuringApplication).IsFalse();
        await Assert.That(metadata.Sealed).IsTrue();
        await Assert.That(registrationTrace).IsEqualTo(attached ? SuccessfulAttachedTrace : SuccessfulTrace);
        await Assert.That(publicWrite).IsTypeOf<InvalidOperationException>();
        await Assert.That(value).IsEqualTo(AssignedValue);
        await Assert.That(derived.ObservedReadOnly && derived.Sealed).IsTrue();
        await Assert.That(derived.AppliedProperty).IsSameReferenceAs(property);
        await Assert.That(derived.TargetType).IsEqualTo(typeof(DerivedOwner));
        await Assert.That(string.Join(',', derived.Trace)).IsEqualTo("apply");
        await Assert.That(property.GetMetadata(typeof(DerivedOwner))).IsSameReferenceAs(derived);
        await Assert.That(derivedValue).IsEqualTo(AssignedValue);
    }

    /// <summary>Failed application retains the private property's authority and leaves metadata retryable.</summary>
    /// <param name="attached">Whether registration uses the attached entry point.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FailedRegistrationKeepsAuthorityPrivateAndAllowsMetadataRetry(bool attached)
    {
        var name = $"FailedApplication_{attached}";
        var expected = new InvalidOperationException("The original registration callback failed.");
        var metadata = new ApplicationMetadata { ApplicationAction = () => throw expected };
        var error = Capture(() => _ = Register(name, attached, metadata, metadata.Validate));
        var failedProperty = metadata.AppliedProperty;
        var sealedAfterFailure = metadata.Sealed;
        var failureTrace = string.Join(',', metadata.Trace);
        var failedPublished = failedProperty is not null && DependencyProperty.CaptureApplicableDefaults(typeof(Owner)).ContainsKey(failedProperty);
        metadata.ApplicationAction = null;
        metadata.Trace.Clear();
        var key = Register(name, attached, metadata, metadata.Validate);
        var defaults = DependencyProperty.CaptureApplicableDefaults(typeof(Owner));
        var owner = new Owner();
        owner.Assign(key, AssignedValue);
        var value = owner.GetValue(key.DependencyProperty);
        await Assert.That(error).IsSameReferenceAs(expected);
        await Assert.That(failedProperty).IsNotNull();
        await Assert.That(failedProperty!.ReadOnly).IsTrue();
        await Assert.That(sealedAfterFailure || failedPublished).IsFalse();
        await Assert.That(failureTrace).IsEqualTo(attached ? SuccessfulAttachedTrace : SuccessfulTrace);
        await Assert.That(ReferenceEquals(key.DependencyProperty, failedProperty)).IsFalse();
        await Assert.That(key.DependencyProperty.ReadOnly && metadata.Sealed).IsTrue();
        await Assert.That(defaults.ContainsKey(key.DependencyProperty) && !defaults.ContainsKey(failedProperty)).IsTrue();
        await Assert.That(value).IsEqualTo(AssignedValue);
    }

    /// <summary>Installing a rejecting validator action during OnApply does not cause another validation.</summary>
    /// <param name="attached">Whether registration uses the attached entry point.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task OnApplyDoesNotTriggerLaterDefaultValidation(bool attached)
    {
        var expected = new InvalidOperationException("Validation after application must not occur.");
        var metadata = new ApplicationMetadata();
        metadata.ApplicationAction = () => metadata.ValidationAction = () => throw expected;
        var key = Register($"{nameof(OnApplyDoesNotTriggerLaterDefaultValidation)}_{attached}", attached, metadata, metadata.Validate);
        await Assert.That(metadata.AppliedProperty).IsSameReferenceAs(key.DependencyProperty);
        await Assert.That(metadata.Sealed).IsTrue();
        await Assert.That(string.Join(',', metadata.Trace)).IsEqualTo(attached ? SuccessfulAttachedTrace : SuccessfulTrace);
    }
}

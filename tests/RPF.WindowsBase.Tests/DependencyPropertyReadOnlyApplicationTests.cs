// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks registration authority exists during application without publishing failed registrations.</summary>
public sealed partial class DependencyPropertyReadOnlyApplicationTests
{
    /// <summary>The value written through the returned authorization key.</summary>
    private const int AssignedValue = 2;

    /// <summary>Both entry points expose read-only authority before application and preserve the same returned key.</summary>
    /// <param name="attached">Whether registration uses the attached entry point.</param>
    /// <returns>The completed owner-thread assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task ReadOnlyAuthorityPrecedesApplicationAndSurvivesOverride(bool attached)
    {
        var ordinary = new ApplicationMetadata();
        var normal = DependencyProperty.Register($"OrdinaryApplication_{attached}", typeof(int), typeof(Owner), ordinary);
        Check(!ordinary.ObservedReadOnly && !normal.ReadOnly, "Ordinary registration must remain writable during and after application.");
        var metadata = new ApplicationMetadata();
        var key = Register($"SuccessfulApplication_{attached}", attached, metadata, metadata.Validate);
        var property = key.DependencyProperty;
        Check(metadata.ObservedReadOnly && property.ReadOnly, "The existing key must establish read-only authority before OnApply.");
        Check(
            ReferenceEquals(metadata.AppliedProperty, property) &&
                metadata.TargetType == (attached ? null : typeof(Owner)),
            "Initial application must receive the returned identity and the registration-mode target.");
        Check(!metadata.SealedDuringApplication && metadata.Sealed, "Metadata must seal only after application and validation complete.");
        Check(
            string.Join(',', metadata.Trace) == (attached ? "apply,validate" : "validate,apply,validate"),
            "Ordinary registration validates the fresh default before owner application " +
                "and validates the final owner default afterward.");
        var owner = new Owner();
        Check(Capture(() => owner.SetValue(property, AssignedValue)) is InvalidOperationException, "Public property writes must still require authorization.");
        owner.Assign(key, AssignedValue);
        Check(Equals(owner.GetValue(property), AssignedValue), "The exact returned key must authorize storage writes.");
        var derived = new ApplicationMetadata();
        key.OverrideMetadata(typeof(DerivedOwner), derived);
        Check(derived.ObservedReadOnly && ReferenceEquals(derived.AppliedProperty, property), "Derived application must retain the same read-only identity.");
        Check(derived.TargetType == typeof(DerivedOwner) && derived.Sealed, "Key-authorized override must apply and seal for its actual target.");
        Check(ReferenceEquals(property.GetMetadata(typeof(DerivedOwner)), derived), "The successful override must publish exactly the supplied metadata.");
        var derivedOwner = new DerivedOwner();
        derivedOwner.Assign(key, AssignedValue);
        Check(Equals(derivedOwner.GetValue(property), AssignedValue), "Derived instances must retain the same key-authorized storage path.");
        return Task.CompletedTask;
    }

    /// <summary>Failed application or validation preserves its original exception and never publishes a weak registration.</summary>
    /// <param name="attached">Whether registration uses the attached entry point.</param>
    /// <param name="failValidation">Whether the failure occurs in the later default validator.</param>
    /// <returns>The completed owner-thread assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public Task FailedRegistrationKeepsAuthorityPrivateAndAllowsMetadataRetry(bool attached, bool failValidation)
    {
        var name = $"FailedApplication_{attached}_{failValidation}";
        var expected = new InvalidOperationException("The original registration callback failed.");
        var metadata = new ApplicationMetadata();
        if (failValidation)
        {
            metadata.ApplicationAction = () => metadata.ValidationAction = () => throw expected;
        }
        else
        {
            metadata.ApplicationAction = () => throw expected;
        }

        var error = Capture(() => _ = Register(name, attached, metadata, metadata.Validate));
        Check(ReferenceEquals(error, expected), "Registration must preserve the exact callback exception.");
        var failedProperty = metadata.AppliedProperty ?? throw new InvalidOperationException("Application did not receive a property.");
        var expectedTrace = $"{(attached ? string.Empty : "validate,")}{ExpectedFailureTrace(failValidation)}";
        Check(failedProperty.ReadOnly && !metadata.Sealed, "A failed private identity remains read-only while its metadata stays retryable.");
        Check(!DependencyProperty.CaptureApplicableDefaults(typeof(Owner)).ContainsKey(failedProperty), "Failure before completed validation must not publish a weak registration.");
        Check(
            string.Join(',', metadata.Trace) == expectedTrace,
            "The failure must retain the original callback ordering without later validation after application fails.");
        metadata.ApplicationAction = null;
        metadata.ValidationAction = null;
        metadata.Trace.Clear();
        var key = Register(name, attached, metadata, metadata.Validate);
        Check(!ReferenceEquals(key.DependencyProperty, failedProperty) && key.DependencyProperty.ReadOnly, "A retry must return a fresh authorized identity, rather than expose the failed key.");
        var defaults = DependencyProperty.CaptureApplicableDefaults(typeof(Owner));
        Check(defaults.ContainsKey(key.DependencyProperty) && !defaults.ContainsKey(failedProperty), "Only the successfully validated retry may enter the registration inventory.");
        var owner = new Owner();
        owner.Assign(key, AssignedValue);
        Check(Equals(owner.GetValue(key.DependencyProperty), AssignedValue) && metadata.Sealed, "Retry must seal metadata and retain real key-authorized writes.");
        return Task.CompletedTask;
    }
}

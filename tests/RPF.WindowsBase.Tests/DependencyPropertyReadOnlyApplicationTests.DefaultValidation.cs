// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Distinguishes global-default rejection from owner application failure.</summary>
public sealed partial class DependencyPropertyReadOnlyApplicationTests
{
    /// <summary>Default validation rejects before application and preserves a retryable metadata instance.</summary>
    /// <param name="attached">Whether registration uses the attached entry point.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DefaultValidationFailurePrecedesOwnerApplication(bool attached)
    {
        var name = $"{nameof(DefaultValidationFailurePrecedesOwnerApplication)}_{attached}";
        var expected = new InvalidOperationException("Global default validation failed.");
        var metadata = new ApplicationMetadata { ValidationAction = () => throw expected };
        var error = Capture(() => _ = Register(name, attached, metadata, metadata.Validate));
        var untouched = metadata.AppliedProperty is null && !metadata.Sealed;
        var initialTrace = string.Join(',', metadata.Trace);
        metadata.ValidationAction = null;
        metadata.Trace.Clear();
        var key = Register(name, attached, metadata, metadata.Validate);
        var retryTrace = string.Join(',', metadata.Trace);
        var owner = new Owner();
        owner.Assign(key, AssignedValue);
        var value = owner.GetValue(key.DependencyProperty);
        await Assert.That(error).IsSameReferenceAs(expected);
        await Assert.That(untouched).IsTrue();
        await Assert.That(initialTrace).IsEqualTo("validate");
        await Assert.That(key.DependencyProperty.ReadOnly && metadata.ObservedReadOnly && metadata.Sealed).IsTrue();
        await Assert.That(metadata.TargetType).IsEqualTo(attached ? null : typeof(Owner));
        await Assert.That(retryTrace).IsEqualTo(attached ? "validate,apply" : "validate,validate,apply");
        await Assert.That(value).IsEqualTo(AssignedValue);
    }
}

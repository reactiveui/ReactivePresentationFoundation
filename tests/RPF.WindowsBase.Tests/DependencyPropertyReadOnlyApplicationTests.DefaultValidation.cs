// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Distinguishes global-default rejection from owner application failure.</summary>
public sealed partial class DependencyPropertyReadOnlyApplicationTests
{
    /// <summary>Ordinary registration rejects an invalid global default before owner hooks and permits retry.</summary>
    [Test]
    public void OrdinaryDefaultValidationFailurePrecedesOwnerApplication()
    {
        const string Name = nameof(OrdinaryDefaultValidationFailurePrecedesOwnerApplication);
        var expected = new InvalidOperationException("Global default validation failed.");
        var metadata = new ApplicationMetadata { ValidationAction = () => throw expected };
        var error = Capture(() => _ = Register(Name, false, metadata, metadata.Validate));
        Check(ReferenceEquals(error, expected), "Initial global validation must preserve the exact exception.");
        Check(metadata.AppliedProperty is null && !metadata.Sealed, "Owner metadata must remain untouched when global validation fails.");
        Check(string.Join(',', metadata.Trace) == "validate", "Global validation must precede original-owner OnApply.");
        metadata.ValidationAction = null;
        metadata.Trace.Clear();
        var key = Register(Name, false, metadata, metadata.Validate);
        Check(key.DependencyProperty.ReadOnly && metadata.ObservedReadOnly, "Retry must establish authority before owner application.");
        Check(metadata.TargetType == typeof(Owner) && metadata.Sealed, "Retry must publish the supplied owner metadata.");
        Check(string.Join(',', metadata.Trace) == "validate,apply,validate", "Retry must validate both global and final owner defaults.");
        var owner = new Owner();
        owner.Assign(key, AssignedValue);
        Check(Equals(owner.GetValue(key.DependencyProperty), AssignedValue), "The returned key must authorize a real write after retry.");
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace RPF.WindowsBase.Tests;

/// <summary>Preserves native reset/serialization method selection and demand timing.</summary>
public sealed partial class DescriptorSpecialMethodTests
{
    /// <summary>The local assignment.</summary>
    private const int Input = 7;

    /// <summary>The custom reset result.</summary>
    private const int ResetResult = 4;

    /// <summary>The selected derived-parameter overload.</summary>
    private const string Derived = "derived";

    /// <summary>The exact dependency-object overload marker.</summary>
    private const string Exact = "exact";

    /// <summary>Serialization is gated by local state before invoking the custom method, while reset remains custom.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocalStateGatesSerializationAndCustomResetRuns()
    {
        var owner = new SpecialOwner();
        var descriptor = DependencyPropertyDescriptor.FromProperty(SpecialOwner.ValueProperty, typeof(SpecialOwner));
        await Assert.That(descriptor.ShouldSerializeValue(owner)).IsFalse();
        await Assert.That(owner.Queries).IsEqualTo(0);
        owner.Value = Input;
        await Assert.That(descriptor.ShouldSerializeValue(owner)).IsFalse();
        await Assert.That(descriptor.CanResetValue(owner)).IsFalse();
        owner.Allow = true;
        await Assert.That(descriptor.ShouldSerializeValue(owner)).IsTrue();
        descriptor.ResetValue(owner);
        await Assert.That(owner.Value).IsEqualTo(ResetResult);
        await Assert.That(owner.Resets).IsEqualTo(1);
    }

    /// <summary>The real native overload order chooses the derived declaration in this owner shape.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachedOverloadsRetainNativeSelection()
    {
        var owner = new DerivedTarget();
        owner.SetValue(Overloaded.FooProperty, Input);
        var descriptor = DependencyPropertyDescriptor.FromProperty(Overloaded.FooProperty, typeof(DerivedTarget));
        await Assert.That(descriptor.ShouldSerializeValue(owner)).IsFalse();
        await Assert.That(owner.Queried).IsEqualTo(Derived);
        descriptor.ResetValue(owner);
        await Assert.That(owner.ResetSelection).IsEqualTo(Derived);
    }

    /// <summary>Nonpublic serialization methods fail only after local state demands their lookup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PrivateSpecialMethodsRejectOnlyWhenDemanded()
    {
        var owner = new HiddenOwner();
        var descriptor = DependencyPropertyDescriptor.FromProperty(HiddenOwner.ValueProperty, typeof(HiddenOwner));
        await Assert.That(descriptor.ShouldSerializeValue(owner)).IsFalse();
        await Assert.That(Capture(() => descriptor.ResetValue(owner))).IsTypeOf<InvalidOperationException>();
        owner.Value = Input;
        await Assert.That(Capture(() => descriptor.ShouldSerializeValue(owner))).IsTypeOf<InvalidOperationException>();
        await Assert.That(owner.ResetName).IsEqualTo("ResetValue");
        await Assert.That(owner.SerializeName).IsEqualTo("ShouldSerializeValue");
    }

    /// <summary>Captures the observable lookup failure.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The failure, or null after success.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }
}

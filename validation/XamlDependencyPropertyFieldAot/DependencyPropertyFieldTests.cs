// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF;

namespace RPF.XamlDependencyPropertyFieldAot.Tests;

/// <summary>Checks registered-only dependency-property field lookup.</summary>
public sealed class DependencyPropertyFieldTests
{
    /// <summary>Lookup retains inherited, hidden and missing field behavior.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredOwnerUsesFlattenedPublicFields()
    {
        XamlDependencyPropertyFieldRegistry.Register(typeof(Derived));
        var inherited = XamlDependencyPropertyFieldRegistry.GetField(typeof(Derived), nameof(Base.InheritedProperty));
        var hidden = XamlDependencyPropertyFieldRegistry.GetField(typeof(Derived), nameof(Derived.HiddenProperty));
        await Assert.That(inherited?.GetValue(null)).IsSameReferenceAs(Base.InheritedProperty);
        await Assert.That(hidden?.GetValue(null)).IsSameReferenceAs(Derived.HiddenProperty);
        await Assert.That(XamlDependencyPropertyFieldRegistry.GetField(typeof(Derived), "MissingProperty")).IsNull();
    }

    /// <summary>An exact missing registration fails explicitly.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingOwnerRegistrationFails() =>
        await Assert.That(static () => XamlDependencyPropertyFieldRegistry.GetField(typeof(Unregistered), "ValueProperty")).Throws<InvalidOperationException>();

    /// <summary>A base owner with public static fields.</summary>
    public class Base
    {
        /// <summary>Identifies an inherited field.</summary>
        public static readonly object InheritedProperty = new();

        /// <summary>Identifies a field hidden by the derived type.</summary>
        public static readonly object HiddenProperty = new();

        /// <summary>Gets whether this is an owner instance.</summary>
        public bool IsOwner => true;
    }

    /// <summary>A derived owner with a hidden field.</summary>
    public sealed class Derived : Base
    {
        /// <summary>Identifies the derived field.</summary>
        public static new readonly object HiddenProperty = new();
    }

    /// <summary>An owner intentionally omitted from registration.</summary>
    public sealed class Unregistered
    {
        /// <summary>Gets a placeholder.</summary>
        public bool Value => true;
    }
}

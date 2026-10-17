// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;
using PropertyMetadata = System.Windows.PropertyMetadata;

namespace RPF.WindowsBase.Tests;

/// <summary>Verifies the actual internal name lookup through public registrations.</summary>
[NotInParallel]
public sealed class DependencyPropertyNameRegistryTests
{
    /// <summary>Invokes the internal lookup without mutating internal state.</summary>
    private static readonly Func<string, Type, DependencyProperty?> Lookup = typeof(DependencyProperty)
        .GetMethod("FromName", BindingFlags.NonPublic | BindingFlags.Static)!
        .CreateDelegate<Func<string, Type, DependencyProperty?>>();

    /// <summary>Records lazy type initialization without referencing initialized type fields.</summary>
    private static readonly List<string> Initializations = [];

    /// <summary>Fieldless registrations inherit and same-named derived registrations shadow them.</summary>
    /// <returns>The asynchronous assertion result.</returns>
    [Test]
    public async Task FieldlessRegistrationsResolveByExactOwnerAndName()
    {
        var original = DependencyProperty.Register("Fieldless", typeof(int), typeof(OriginalOwner));
        await Assert.That(ReferenceEquals(Lookup("Fieldless", typeof(DerivedOwner)), original)).IsTrue();
        var shadow = DependencyProperty.Register("Fieldless", typeof(int), typeof(DerivedOwner));
        await Assert.That(ReferenceEquals(Lookup("Fieldless", typeof(DerivedOwner)), shadow)).IsTrue();
        await Assert.That(ReferenceEquals(Lookup("Fieldless", typeof(OriginalOwner)), original)).IsTrue();
        await Assert.That(Lookup("fieldless", typeof(DerivedOwner))).IsNull();
        await Assert.That(Lookup(string.Empty, typeof(DerivedOwner))).IsNull();
        await Assert.That(Lookup("Missing", typeof(IDisposable))).IsNull();
        var objectProperty = DependencyProperty.RegisterAttached("ObjectRegistryTests1262", typeof(int), typeof(object));
        await Assert.That(ReferenceEquals(Lookup(objectProperty.Name, typeof(DerivedOwner)), objectProperty)).IsTrue();
        await Assert.That(() => Lookup(null!, typeof(OriginalOwner))).Throws<ArgumentNullException>();
        await Assert.That(() => Lookup("Fieldless", null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Only registration and AddOwner publish names; metadata alone never establishes ownership.</summary>
    /// <returns>The asynchronous assertion result.</returns>
    [Test]
    public async Task OwnerRegistrationIsSeparateFromMetadata()
    {
        const int DefaultValue = 3;
        const int OverriddenValue = 7;
        var property = DependencyProperty.Register("Owners", typeof(int), typeof(OriginalOwner), new(DefaultValue));
        property.OverrideMetadata(typeof(AdditionalOwner), new(OverriddenValue));
        await Assert.That(Lookup("Owners", typeof(AdditionalOwner))).IsNull();
        _ = property.AddOwner(typeof(AdditionalOwner), null);
        await Assert.That(ReferenceEquals(Lookup("Owners", typeof(AdditionalOwner)), property)).IsTrue();
        await Assert.That(property.GetMetadata(typeof(AdditionalOwner)).DefaultValue).IsEqualTo(OverriddenValue);
        _ = property.AddOwner(typeof(MetadataOwner), new(OverriddenValue));
        await Assert.That(ReferenceEquals(Lookup("Owners", typeof(MetadataOwner)), property)).IsTrue();
        await Assert.That(() => property.AddOwner(typeof(OriginalOwner))).Throws<ArgumentException>();
        await Assert.That(() => property.AddOwner(typeof(AdditionalOwner))).Throws<ArgumentException>();
        var unused = new PropertyMetadata(DefaultValue);
        await Assert.That(() => property.AddOwner(typeof(AdditionalOwner), unused)).Throws<ArgumentException>();
        unused.DefaultValue = OverriddenValue;
        await Assert.That(() => property.AddOwner(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Invalid metadata cannot publish an owner, and read-only identities accept owners without metadata.</summary>
    /// <returns>The asynchronous assertion result.</returns>
    [Test]
    public async Task FailedMetadataLeavesNameUnpublished()
    {
        var property = DependencyProperty.Register("Failures", typeof(int), typeof(OriginalOwner));
        await Assert.That(() => property.AddOwner(typeof(AdditionalOwner), new("invalid"))).Throws<ArgumentException>();
        await Assert.That(Lookup("Failures", typeof(AdditionalOwner))).IsNull();
        _ = property.AddOwner(typeof(AdditionalOwner), new(0));
        await Assert.That(ReferenceEquals(Lookup("Failures", typeof(AdditionalOwner)), property)).IsTrue();
        var readOnly = DependencyProperty.RegisterReadOnly("ReadOnlyRegistry", typeof(int), typeof(OriginalOwner), new(0)).DependencyProperty;
        _ = readOnly.AddOwner(typeof(AdditionalOwner));
        await Assert.That(ReferenceEquals(Lookup(readOnly.Name, typeof(AdditionalOwner)), readOnly)).IsTrue();
        await Assert.That(() => readOnly.AddOwner(typeof(MetadataOwner), new(0))).Throws<InvalidOperationException>();
        await Assert.That(Lookup(readOnly.Name, typeof(MetadataOwner))).IsNull();
        await Assert.That(() => DependencyProperty.RegisterAttached("InvalidRegistry", typeof(int), typeof(OriginalOwner), new("invalid"))).Throws<ArgumentException>();
        await Assert.That(Lookup("InvalidRegistry", typeof(OriginalOwner))).IsNull();
        var valid = DependencyProperty.RegisterAttached("InvalidRegistry", typeof(int), typeof(OriginalOwner));
        await Assert.That(ReferenceEquals(Lookup(valid.Name, typeof(OriginalOwner)), valid)).IsTrue();
    }

    /// <summary>Lookup initializes the current type before checking its index and stops at the first match.</summary>
    /// <returns>The asynchronous assertion result.</returns>
    [Test]
    public async Task LazyInitializationStopsBeforeUnneededAncestors()
    {
        var derived = Lookup("Lazy", typeof(LazyDerived));
        await Assert.That(derived?.OwnerType).IsEqualTo(typeof(LazyDerived));
        await Assert.That(Initializations.ToArray()).IsEquivalentTo(["derived"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        var parent = Lookup("BaseOnly", typeof(LazyDerived));
        await Assert.That(parent?.OwnerType).IsEqualTo(typeof(LazyBase));
        await Assert.That(Initializations.ToArray()).IsEquivalentTo(["derived", "base"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        var existing = DependencyProperty.Register("Existing", typeof(int), typeof(PreexistingOwner));
        await Assert.That(ReferenceEquals(Lookup("Existing", typeof(PreexistingOwner)), existing)).IsTrue();
        await Assert.That(Initializations[^1]).IsEqualTo("preexisting");
        await Assert.That(() => Lookup("Missing", typeof(BrokenOwner))).Throws<TypeInitializationException>();
    }

    /// <summary>Successful fieldless registrations remain reachable for the lifetime of the registry.</summary>
    /// <returns>The asynchronous assertion result.</returns>
    [Test]
    public async Task RegistryStronglyRetainsIdentity()
    {
        var weak = CreateWeakRegistration();
        FreezableRetentionTests.CollectOwners();
        await Assert.That(weak.IsAlive).IsTrue();
        await Assert.That(ReferenceEquals(weak.Target, Lookup("RetainedRegistry", typeof(OriginalOwner)))).IsTrue();
    }

    /// <summary>Creates a registration without a local or static strong property field.</summary>
    /// <returns>The weak reference to the registered property.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference CreateWeakRegistration() => new(DependencyProperty.Register("RetainedRegistry", typeof(int), typeof(OriginalOwner)));

    /// <summary>Provides the original owner.</summary>
    private class OriginalOwner : DependencyObject;

    /// <summary>Provides an inheriting owner.</summary>
    private sealed class DerivedOwner : OriginalOwner;

    /// <summary>Provides an unrelated owner.</summary>
    private sealed class AdditionalOwner : DependencyObject;

    /// <summary>Provides an owner with explicit metadata.</summary>
    private sealed class MetadataOwner : DependencyObject;

    /// <summary>Registers a base property only when lookup reaches the base type.</summary>
    private class LazyBase : DependencyObject
    {
        /// <summary>Initializes static members of the <see cref="LazyBase"/> class.</summary>
        static LazyBase()
        {
            Initializations.Add("base");
            _ = DependencyProperty.Register("BaseOnly", typeof(int), typeof(LazyBase));
        }
    }

    /// <summary>Registers the first match without initializing its base type.</summary>
    private sealed class LazyDerived : LazyBase
    {
        /// <summary>Initializes static members of the <see cref="LazyDerived"/> class.</summary>
        static LazyDerived()
        {
            Initializations.Add("derived");
            _ = DependencyProperty.Register("Lazy", typeof(int), typeof(LazyDerived));
        }
    }

    /// <summary>Records initialization even when a property was already registered externally.</summary>
    private sealed class PreexistingOwner : DependencyObject
    {
        /// <summary>Initializes static members of the <see cref="PreexistingOwner"/> class.</summary>
        static PreexistingOwner() => Initializations.Add("preexisting");
    }

    /// <summary>Propagates initializer failure through lookup.</summary>
    private sealed class BrokenOwner : DependencyObject
    {
        /// <summary>Initializes static members of the <see cref="BrokenOwner"/> class.</summary>
        static BrokenOwner() => throw new InvalidOperationException("initializer");
    }
}

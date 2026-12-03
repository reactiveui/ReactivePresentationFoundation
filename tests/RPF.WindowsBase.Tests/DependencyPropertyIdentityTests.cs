// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Verifies stable property identity and the separation of type and value validation.</summary>
[NotInParallel]
public sealed class DependencyPropertyIdentityTests
{
    /// <summary>Concurrent registrations never share a numeric identity.</summary>
    /// <returns>The asynchronous assertion result.</returns>
    [Test]
    public async Task ConcurrentRegistrationsHaveDistinctIndices()
    {
        const int Count = 128;
        var properties = new DependencyProperty[Count];
        _ = Parallel.For(0, Count, index => properties[index] = DependencyProperty.Register($"Concurrent{index}", typeof(int), typeof(DependencyObject)));
        var indices = new HashSet<int>();
        foreach (var property in properties)
        {
            _ = indices.Add(property.GlobalIndex);
        }

        await Assert.That(indices.Count).IsEqualTo(Count);
        await Assert.That(Array.TrueForAll(properties, static property => property.GlobalIndex >= 0)).IsTrue();
    }

    /// <summary>Adding owners and metadata preserves dictionary membership and identity.</summary>
    /// <returns>The asynchronous assertion result.</returns>
    [Test]
    public async Task OwnersAndMetadataPreserveIdentityAndLookup()
    {
        var property = DependencyProperty.Register("Shared", typeof(int), typeof(DependencyObject));
        const int DerivedDefault = 2;
        const int AdditionalValue = 3;
        var index = property.GlobalIndex;
        var hash = property.GetHashCode();
        var values = new Dictionary<DependencyProperty, string> { [property] = "retained" };
        var alias = property.AddOwner(typeof(AdditionalOwner));
        property.OverrideMetadata(typeof(DerivedOwner), new(DerivedDefault));
        var additional = new AdditionalOwner();
        additional.SetValue(alias, AdditionalValue);
        await Assert.That(ReferenceEquals(property, alias)).IsTrue();
        await Assert.That(alias.GlobalIndex).IsEqualTo(index);
        await Assert.That(property.GetHashCode()).IsEqualTo(hash);
        await Assert.That(values[alias]).IsEqualTo("retained");
        await Assert.That(new DerivedOwner().GetValue(property)).IsEqualTo(DerivedDefault);
        await Assert.That(additional.GetValue(property)).IsEqualTo(AdditionalValue);
        await Assert.That(((object)property).ToString()).IsEqualTo("Shared");
    }

    /// <summary>Type queries never invoke validation, and wrong types short-circuit value validation.</summary>
    /// <returns>The asynchronous assertion result.</returns>
    [Test]
    public async Task TypeChecksAreIndependentOfUserValidation()
    {
        var calls = 0;
        var property = DependencyProperty.Register("Validated", typeof(int), typeof(DependencyObject), new(0), value =>
        {
            _ = Interlocked.Increment(ref calls);
            return (int)value! >= 0;
        });
        _ = Interlocked.Exchange(ref calls, 0);
        var negativeType = property.IsValidType(-1);
        var wrongType = property.IsValidType("1");
        var afterTypeChecks = Volatile.Read(ref calls);
        var wrongValue = property.IsValidValue("1");
        var afterWrongValue = Volatile.Read(ref calls);
        var negativeValue = property.IsValidValue(-1);
        await Assert.That(negativeType).IsTrue();
        await Assert.That(wrongType).IsFalse();
        await Assert.That(afterTypeChecks).IsEqualTo(0);
        await Assert.That(wrongValue).IsFalse();
        await Assert.That(afterWrongValue).IsEqualTo(0);
        await Assert.That(negativeValue).IsFalse();
        await Assert.That(Volatile.Read(ref calls)).IsEqualTo(1);
    }

    /// <summary>Nullable, reference, interface and enum properties use CLR assignment compatibility.</summary>
    /// <returns>The asynchronous assertion result.</returns>
    [Test]
    public async Task TypeChecksPreserveClrCompatibility()
    {
        var number = DependencyProperty.Register("Number", typeof(int), typeof(DependencyObject));
        var nullable = DependencyProperty.Register("OptionalNumber", typeof(int?), typeof(DependencyObject));
        var reference = DependencyProperty.Register("Reference", typeof(Stream), typeof(DependencyObject));
        var contract = DependencyProperty.Register("Contract", typeof(IDisposable), typeof(DependencyObject));
        var enumeration = DependencyProperty.Register("Weekday", typeof(DayOfWeek), typeof(DependencyObject));
        var any = DependencyProperty.Register("Any", typeof(object), typeof(DependencyObject));
        await using var stream = new MemoryStream();
        const DayOfWeek UndefinedWeekday = (DayOfWeek)100;
        await Assert.That(number.IsValidType(null)).IsFalse();
        await Assert.That(number.IsValidType(1L)).IsFalse();
        await Assert.That(nullable.IsValidType(null)).IsTrue();
        await Assert.That(nullable.IsValidType(1)).IsTrue();
        await Assert.That(reference.IsValidType(null)).IsTrue();
        await Assert.That(reference.IsValidType(stream)).IsTrue();
        await Assert.That(contract.IsValidType(stream)).IsTrue();
        await Assert.That(enumeration.IsValidType(DayOfWeek.Friday)).IsTrue();
        await Assert.That(enumeration.IsValidType(UndefinedWeekday)).IsTrue();
        await Assert.That(enumeration.IsValidType(1)).IsFalse();
        await Assert.That(any.IsValidType(DependencyProperty.UnsetValue)).IsTrue();
        await Assert.That(any.IsValidValue(DependencyProperty.UnsetValue)).IsTrue();
    }

    /// <summary>Exceptions from validators remain visible only through value validation.</summary>
    /// <returns>The asynchronous assertion result.</returns>
    [Test]
    public async Task TypeQueriesDoNotTriggerThrowingValidators()
    {
        var property = DependencyProperty.Register(
            "Throwing",
            typeof(int),
            typeof(DependencyObject),
            new(0),
            static value => (int)value! == 1 ? throw new InvalidOperationException("requested") : true);
        await Assert.That(property.IsValidType(1)).IsTrue();
        await Assert.That(() => property.IsValidValue(1)).Throws<InvalidOperationException>();
    }

    /// <summary>Successful registrations retain their identity after caller references are released.</summary>
    /// <returns>The asynchronous assertion result.</returns>
    [Test]
    public async Task SuccessfulRegistrationRetainsCanonicalIdentity()
    {
        // Canonical strong roots are PropertyFromName and RegisteredPropertyList
        // See dotnet/wpf DependencyProperty.cs lines 297, 1063 and 1166–1169 (cohort DependencyPropertyNameRegistryParityV1262 in validation/COHORTS.md)
        var (weak, index) = RegisterWithoutCallerRoot();
        FreezableRetentionTests.CollectOwners();
        await Assert.That(weak.TryGetTarget(out var property)).IsTrue();
        var retained = property!;
        await Assert.That(retained.GlobalIndex).IsEqualTo(index);
        await Assert.That(retained.Name).IsEqualTo("Temporary");
        await Assert.That(retained.OwnerType).IsEqualTo(typeof(DependencyObject));
    }

    /// <summary>Metadata callbacks observe the final identity and may register another property.</summary>
    /// <returns>The asynchronous assertion result.</returns>
    [Test]
    public async Task MetadataApplicationObservesStableIdentityDuringReentry()
    {
        var metadata = new IdentityObservingMetadata();
        var property = DependencyProperty.Register("Outer", typeof(int), typeof(DependencyObject), metadata);
        await Assert.That(metadata.ObservedIndex).IsEqualTo(property.GlobalIndex);
        await Assert.That(metadata.CapturedProperties.ContainsKey(property)).IsTrue();
        await Assert.That(metadata.NestedProperty.GlobalIndex == property.GlobalIndex).IsFalse();
    }

    /// <summary>Registers a property without preserving a strong caller reference across collection.</summary>
    /// <returns>A weak property reference and its original numeric identity.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference<DependencyProperty> Reference, int Index) RegisterWithoutCallerRoot()
    {
        var property = DependencyProperty.Register("Temporary", typeof(int), typeof(DependencyObject));
        return (new(property), property.GlobalIndex);
    }

    /// <summary>Observes property identity before initial metadata publication.</summary>
    private sealed class IdentityObservingMetadata : System.Windows.PropertyMetadata
    {
        /// <summary>Gets the identity observed during application.</summary>
        internal int ObservedIndex { get; private set; }

        /// <summary>Gets the dictionary populated while application is in progress.</summary>
        internal Dictionary<DependencyProperty, object?> CapturedProperties { get; } = [];

        /// <summary>Gets the property registered reentrantly.</summary>
        internal DependencyProperty NestedProperty { get; private set; } = null!;

        /// <inheritdoc/>
        protected override void OnApply(DependencyProperty dp, Type? targetType)
        {
            base.OnApply(dp, targetType);
            ObservedIndex = dp.GlobalIndex;
            CapturedProperties.Add(dp, null);
            NestedProperty = DependencyProperty.Register("Nested", typeof(int), typeof(DependencyObject));
        }
    }

    /// <summary>Represents an owner supplying metadata.</summary>
    private sealed class DerivedOwner : DependencyObject;

    /// <summary>Represents an additional property owner.</summary>
    private sealed class AdditionalOwner : DependencyObject;
}

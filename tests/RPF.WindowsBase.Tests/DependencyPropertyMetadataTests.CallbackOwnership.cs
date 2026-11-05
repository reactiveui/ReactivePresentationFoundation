// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using PropertyMetadata = System.Windows.PropertyMetadata;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks callback ownership through the real registration and metadata extension points.</summary>
public sealed partial class DependencyPropertyMetadataTests
{
    /// <summary>The original owner's callback marker.</summary>
    private const string BaseCallback = "base";

    /// <summary>The additional owner's callback marker.</summary>
    private const string AdditionalCallback = "additional";

    /// <summary>The registration callback marker.</summary>
    private const string OriginalCallback = "original";

    /// <summary>The non-owner base callback marker.</summary>
    private const string NonOwnerCallback = "nonowner";

    /// <summary>The non-owner descendant callback marker.</summary>
    private const string DescendantCallback = "descendant";

    /// <summary>Ordinary defaults omit owner callbacks while attached defaults retain and merge them.</summary>
    /// <param name="attached">Whether callbacks are property-wide defaults.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RegistrationSeparatesDefaultAndOwnerMetadata(bool attached)
    {
        var calls = new List<string>();
        CoerceValueCallback coerce = static (_, value) => value;
        var metadata = new ObservingMetadata { DefaultValue = SecondValue, PropertyChangedCallback = (_, _) => calls.Add(BaseCallback), CoerceValueCallback = coerce };
        var name = $"{nameof(RegistrationSeparatesDefaultAndOwnerMetadata)}_{attached}";
        var property = attached
            ? DependencyProperty.RegisterAttached(name, typeof(int), typeof(OriginalOwner), metadata)
            : DependencyProperty.Register(name, typeof(int), typeof(OriginalOwner), metadata);
        RequireParity(ReferenceEquals(property.DefaultMetadata, metadata) == attached);
        RequireParity(ReferenceEquals(property.GetMetadata(typeof(OriginalOwner)), metadata));
        RequireParity(Equals(property.DefaultMetadata.DefaultValue, SecondValue));
        RequireParity((property.DefaultMetadata.PropertyChangedCallback is not null) == attached);
        RequireParity(ReferenceEquals(property.DefaultMetadata.CoerceValueCallback, coerce) == attached);
        RequireParity(metadata.Target == (attached ? null : typeof(OriginalOwner)) && metadata.ApplyCount == 1);
        RequireParity(metadata.MergeCount == (attached ? 0 : 1));
        if (!attached)
        {
            RequireParity(ReferenceEquals(metadata.MergeBase, property.DefaultMetadata));
            await Assert.That(metadata.LookupDuringApply).IsSameReferenceAs(metadata);
            RequireParity(metadata.DefaultWasSealedDuringApply);
        }

        _ = property.GetMetadata(typeof(AdditionalOwner));
        _ = property.AddOwner(typeof(AdditionalOwner));
        new AdditionalOwner().SetValue(property, 1);
        RequireParity(string.Join(',', calls) == (attached ? BaseCallback : string.Empty));
        calls.Clear();
        var additional = new ObservingMetadata { PropertyChangedCallback = (_, _) => calls.Add(AdditionalCallback) };
        _ = property.GetMetadata(typeof(SecondAdditionalOwner));
        _ = property.AddOwner(typeof(SecondAdditionalOwner), additional);
        RequireParity(additional.MergeCount == 1 && ReferenceEquals(additional.MergeBase, property.DefaultMetadata));
        RequireParity(ReferenceEquals(additional.CoerceValueCallback, coerce) == attached);
        RequireParity(Equals(additional.DefaultValue, SecondValue));
        new SecondAdditionalOwner().SetValue(property, 1);
        RequireParity(string.Join(',', calls) == (attached ? $"{BaseCallback},{AdditionalCallback}" : AdditionalCallback));
        calls.Clear();
        new OriginalOwner().SetValue(property, 1);
        RequireParity(string.Join(',', calls) == BaseCallback);
    }

    /// <summary>Metadata inherited through a non-owner base must participate in virtual merge.</summary>
    [Test]
    public void AdditionalOwnerMergesNonOwnerBaseOverride()
    {
        var calls = new List<string>();
        var property = DependencyProperty.Register(nameof(AdditionalOwnerMergesNonOwnerBaseOverride), typeof(int), typeof(OriginalOwner), new(0, (_, _) => calls.Add(OriginalCallback)));
        var baseMetadata = new PropertyMetadata(SecondValue, (_, _) => calls.Add(NonOwnerCallback));
        property.OverrideMetadata(typeof(NonOwnerBase), baseMetadata);
        _ = property.GetMetadata(typeof(NonOwnerDescendant));
        var metadata = new ObservingMetadata { PropertyChangedCallback = (_, _) => calls.Add(DescendantCallback) };
        _ = property.AddOwner(typeof(NonOwnerDescendant), metadata);
        RequireParity(metadata.MergeCount == 1 && ReferenceEquals(metadata.MergeBase, baseMetadata));
        RequireParity(Equals(metadata.DefaultValue, SecondValue));
        new NonOwnerDescendant().SetValue(property, 1);
        RequireParity(string.Join(',', calls) == $"{NonOwnerCallback},{DescendantCallback}");
    }

    /// <summary>Inherited metadata remains available for null owners and merges for explicit descendants.</summary>
    [Test]
    public void DerivedNullOwnerAndAdditionalDescendantPreserveNearestMetadata()
    {
        var calls = new List<string>();
        var property = DependencyProperty.Register(
            nameof(DerivedNullOwnerAndAdditionalDescendantPreserveNearestMetadata),
            typeof(int),
            typeof(OriginalOwner),
            new(0, (_, _) => calls.Add(OriginalCallback)));
        _ = property.AddOwner(typeof(DerivedOwner));
        new DerivedOwner().SetValue(property, 1);
        RequireParity(string.Join(',', calls) == OriginalCallback);
        calls.Clear();
        var metadata = new PropertyMetadata(0, (_, _) => calls.Add(AdditionalCallback));
        _ = property.AddOwner(typeof(NonOwnerBase), metadata);
        _ = property.AddOwner(typeof(NonOwnerDescendant), new(0, (_, _) => calls.Add(DescendantCallback)));
        new NonOwnerDescendant().SetValue(property, 1);
        RequireParity(string.Join(',', calls) == $"{AdditionalCallback},{DescendantCallback}");
    }

    /// <summary>Every registration family handles supplied and omitted defaults with exact owner targets.</summary>
    /// <param name="attached">Whether the supplied metadata is global.</param>
    /// <param name="readOnly">Whether a key establishes authority.</param>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public void RegistrationFamiliesPreserveUnspecifiedAndNullDefaults(bool attached, bool readOnly)
    {
        var prefix = $"{nameof(RegistrationFamiliesPreserveUnspecifiedAndNullDefaults)}_{attached}_{readOnly}";
        var omitted = RegisterFamily($"{prefix}Omitted", typeof(int), attached, readOnly, null);
        RequireParity(Equals(omitted.DefaultMetadata.DefaultValue, 0));
        RequireParity(omitted.ReadOnly == readOnly);
        var metadata = new ObservingMetadata();
        var supplied = RegisterFamily($"{prefix}Supplied", typeof(int), attached, readOnly, metadata);
        RequireParity(Equals(metadata.DefaultValue, 0) && metadata.ReadOnlyDuringApply == readOnly);
        RequireParity(metadata.Target == (attached ? null : typeof(OriginalOwner)));
        RequireParity(metadata.MergeCount == (attached ? 0 : 1));
        var explicitNull = RegisterFamily($"{prefix}Null", typeof(string), attached, readOnly, new((object?)null));
        RequireParity(explicitNull.DefaultMetadata.DefaultValue is null);
        _ = omitted.AddOwner(typeof(AdditionalOwner));
        RequireParity(ReferenceEquals(omitted.GetMetadata(typeof(AdditionalOwner)), omitted.DefaultMetadata));
        RequireParity(ReferenceEquals(supplied.GetMetadata(typeof(OriginalOwner)), metadata));
    }

    /// <summary>The DependencyObject root merges global metadata; unrelated CLR roots are rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RootMetadataTargetUsesGlobalDefault()
    {
        var property = DependencyProperty.Register(nameof(RootMetadataTargetUsesGlobalDefault), typeof(int), typeof(OriginalOwner), new(0, static (_, _) => { }));
        var metadata = new ObservingMetadata();
        property.OverrideMetadata(typeof(DependencyObject), metadata);
        await Assert.That(metadata.MergeBase).IsSameReferenceAs(property.DefaultMetadata);
        await Assert.That(metadata.PropertyChangedCallback).IsNull();
        await Assert.That(() => property.OverrideMetadata(typeof(object), new())).Throws<ArgumentException>();
    }

    /// <summary>The original owner's registration metadata cannot be overridden a second time.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OriginalOwnerCannotReplaceRegisteredMetadata()
    {
        var metadata = new PropertyMetadata(SecondValue);
        var property = DependencyProperty.Register(
            nameof(OriginalOwnerCannotReplaceRegisteredMetadata),
            typeof(int),
            typeof(OriginalOwner),
            metadata);

        await Assert.That(() => property.OverrideMetadata(typeof(OriginalOwner), new(0))).Throws<ArgumentException>();
        await Assert.That(property.GetMetadata(typeof(OriginalOwner))).IsSameReferenceAs(metadata);
    }

    /// <summary>Selects each public short registration family.</summary>
    /// <param name="name">The unique scenario name.</param>
    /// <param name="valueType">The property type.</param>
    /// <param name="attached">Whether to register attached metadata.</param>
    /// <param name="readOnly">Whether to register with a key.</param>
    /// <param name="metadata">The optional supplied metadata.</param>
    /// <returns>The registered identity.</returns>
    private static DependencyProperty RegisterFamily(string name, Type valueType, bool attached, bool readOnly, PropertyMetadata? metadata) =>
        RegisterFamily(name, valueType, typeof(OriginalOwner), attached, readOnly, metadata);

    /// <summary>Selects each public short registration family with the supplied owner.</summary>
    /// <param name="name">The unique scenario name.</param>
    /// <param name="valueType">The property type.</param>
    /// <param name="ownerType">The registering owner.</param>
    /// <param name="attached">Whether to register attached metadata.</param>
    /// <param name="readOnly">Whether to register with a key.</param>
    /// <param name="metadata">The optional supplied metadata.</param>
    /// <returns>The registered identity.</returns>
    private static DependencyProperty RegisterFamily(string name, Type valueType, Type ownerType, bool attached, bool readOnly, PropertyMetadata? metadata)
    {
        return (attached, readOnly, metadata is not null) switch
        {
            (true, true, _) => DependencyProperty.RegisterAttachedReadOnly(name, valueType, ownerType, metadata).DependencyProperty,
            (false, true, _) => DependencyProperty.RegisterReadOnly(name, valueType, ownerType, metadata).DependencyProperty,
            (true, false, false) => DependencyProperty.RegisterAttached(name, valueType, ownerType),
            (false, false, false) => DependencyProperty.Register(name, valueType, ownerType),
            (true, false, true) => DependencyProperty.RegisterAttached(name, valueType, ownerType, metadata),
            (false, false, true) => DependencyProperty.Register(name, valueType, ownerType, metadata),
        };
    }

    /// <summary>Checks the concrete metadata contract.</summary>
    /// <param name="condition">The observed invariant.</param>
    private static void RequireParity(bool condition)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException("Callback ownership parity failed.");
    }

    /// <summary>Supplies metadata without registering a property owner name.</summary>
    private class NonOwnerBase : DependencyObject;

    /// <summary>Registers below a metadata-only base.</summary>
    private sealed class NonOwnerDescendant : NonOwnerBase;

    /// <summary>Observes virtual merge and application without replacing their behavior.</summary>
    private sealed class ObservingMetadata : PropertyMetadata
    {
        /// <summary>Gets the number of merge calls.</summary>
        public int MergeCount { get; private set; }

        /// <summary>Gets the actual base metadata.</summary>
        public PropertyMetadata? MergeBase { get; private set; }

        /// <summary>Gets the number of application calls.</summary>
        public int ApplyCount { get; private set; }

        /// <summary>Gets the actual target.</summary>
        public Type? Target { get; private set; }

        /// <summary>Gets the metadata resolved during application.</summary>
        public PropertyMetadata? LookupDuringApply { get; private set; }

        /// <summary>Gets whether authority existed before application.</summary>
        public bool ReadOnlyDuringApply { get; private set; }

        /// <summary>Gets whether the fresh global default was sealed before owner application.</summary>
        public bool DefaultWasSealedDuringApply { get; private set; }

        /// <inheritdoc/>
        protected override void Merge(PropertyMetadata baseMetadata, DependencyProperty dp)
        {
            MergeCount++;
            MergeBase = baseMetadata;
            base.Merge(baseMetadata, dp);
        }

        /// <inheritdoc/>
        protected override void OnApply(DependencyProperty dp, Type? targetType)
        {
            ApplyCount++;
            Target = targetType;
            LookupDuringApply = dp.GetMetadata(targetType ?? dp.OwnerType);
            ReadOnlyDuringApply = dp.ReadOnly;
            if (ReferenceEquals(dp.DefaultMetadata, this))
            {
                return;
            }

            try
            {
                dp.DefaultMetadata.DefaultValue = SecondValue;
            }
            catch (InvalidOperationException)
            {
                DefaultWasSealedDuringApply = true;
            }
        }
    }
}

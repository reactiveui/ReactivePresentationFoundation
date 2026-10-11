// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using PropertyMetadata = System.Windows.PropertyMetadata;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real metadata callbacks, extensibility and post-application immutability.</summary>
public sealed partial class FrameworkPropertyMetadataMergeTests
{
    /// <summary>Metadata overrides retain class-depth callback order and one inherited coercion per warmed write.</summary>
    /// <returns>The captured assertions.</returns>
    [Test]
    public async Task RealInheritedCallbacksRunOnceInClassDepthOrder()
    {
        var calls = new List<string>();
        var coercions = new Counter();
        var original = new FrameworkPropertyMetadata(0, (_, _) => calls.Add("base"), (_, value) =>
        {
            coercions.Value++;
            return value;
        });
        var property = Register(nameof(RealInheritedCallbacksRunOnceInClassDepthOrder), original);
        property.OverrideMetadata(typeof(DerivedOwner), new FrameworkPropertyMetadata { PropertyChangedCallback = (_, _) => calls.Add("derived") });
        property.OverrideMetadata(typeof(LeafOwner), new FrameworkPropertyMetadata { PropertyChangedCallback = (_, _) => calls.Add("leaf") });
        var owner = new LeafOwner();
        owner.CoerceValue(property);
        coercions.Value = 0;
        calls.Clear();
        owner.SetValue(property, 1);
        var actual = calls.ToArray();
        var count = coercions.Value;
        var effective = owner.GetValue(property);
        await Assert.That(actual).IsEquivalentTo(["base", "derived", "leaf"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(count).IsEqualTo(1);
        await Assert.That(effective).IsEqualTo(1);
    }

    /// <summary>An explicitly supplied coercer replaces rather than composes with its base coercer.</summary>
    /// <returns>The captured assertions.</returns>
    [Test]
    public async Task ExplicitDerivedCoercionReplacesTheBaseCallback()
    {
        var inherited = new Counter();
        var replaced = new Counter();
        var property = Register(nameof(ExplicitDerivedCoercionReplacesTheBaseCallback), new()
        {
            CoerceValueCallback = (_, value) =>
            {
                inherited.Value++;
                return value;
            },
        });
        property.OverrideMetadata(typeof(DerivedOwner), new FrameworkPropertyMetadata
        {
            CoerceValueCallback = (_, value) =>
            {
                replaced.Value++;
                return value;
            },
        });
        var owner = new DerivedOwner();
        owner.CoerceValue(property);
        inherited.Value = 0;
        replaced.Value = 0;
        owner.SetValue(property, new());
        var baseCalls = inherited.Value;
        var derivedCalls = replaced.Value;
        await Assert.That(baseCalls).IsEqualTo(0);
        await Assert.That(derivedCalls).IsEqualTo(1);
    }

    /// <summary>A real custom metadata subclass observes the canonical merged state and once-only application.</summary>
    /// <returns>The captured assertions.</returns>
    [Test]
    public async Task CustomMergeAndOnApplyObserveTheActualPropertyAndMergedFlags()
    {
        var original = new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits);
        var property = Register(nameof(CustomMergeAndOnApplyObserveTheActualPropertyAndMergedFlags), original);
        var metadata = new ObservedMetadata();
        property.OverrideMetadata(typeof(DerivedOwner), metadata);
        var merged = ReferenceEquals(metadata.MergedBase, original) && ReferenceEquals(metadata.MergedProperty, property);
        var applied = ReferenceEquals(metadata.AppliedProperty, property) && metadata.AppliedType == typeof(DerivedOwner);
        var inheritedAtApply = metadata.InheritedAtApply;
        var counts = metadata.MergeCalls == 1 && metadata.ApplyCalls == 1;
        var sealedAfter = metadata.Sealed;
        await Assert.That(merged && applied && inheritedAtApply && counts && sealedAfter).IsTrue();
    }

    /// <summary>Read-only authority is present when framework metadata applies and disables binding.</summary>
    /// <param name="readOnly">Whether registration creates an authorization key.</param>
    /// <returns>The captured assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FrameworkApplicationObservesActualReadOnlyBindingPolicy(bool readOnly)
    {
        var metadata = new ObservedMetadata();
        var propertyName = readOnly
            ? $"{nameof(FrameworkApplicationObservesActualReadOnlyBindingPolicy)}ReadOnly"
            : $"{nameof(FrameworkApplicationObservesActualReadOnlyBindingPolicy)}ReadWrite";
        var property = readOnly
            ? DependencyProperty.RegisterAttachedReadOnly(propertyName, typeof(object), typeof(BaseOwner), metadata).DependencyProperty
            : Register(propertyName, metadata);
        var observed = metadata.ReadOnlyAtApply;
        var allowedAtApply = metadata.BindingAllowedAtApply;
        var allowedAfter = metadata.IsDataBindingAllowed;
        var actualReadOnly = property.ReadOnly;
        await Assert.That(observed).IsEqualTo(readOnly);
        await Assert.That(actualReadOnly).IsEqualTo(readOnly);
        await Assert.That(allowedAtApply).IsEqualTo(!readOnly);
        await Assert.That(allowedAfter).IsEqualTo(!readOnly);
    }

    /// <summary>All framework flag and trigger mutations reject applied metadata without changing published state.</summary>
    /// <returns>The captured assertions.</returns>
    [Test]
    public async Task AppliedFrameworkSettingsRejectMutation()
    {
        var metadata = new FrameworkPropertyMetadata();
        _ = Register(nameof(AppliedFrameworkSettingsRejectMutation), metadata);
        Action[] changes =
        [
            () => metadata.AffectsMeasure = true,
            () => metadata.AffectsArrange = true,
            () => metadata.AffectsParentMeasure = true,
            () => metadata.AffectsParentArrange = true,
            () => metadata.AffectsRender = true,
            () => metadata.Inherits = true,
            () => metadata.IsNotDataBindable = true,
            () => metadata.BindsTwoWayByDefault = true,
            () => metadata.Journal = true,
            () => metadata.OverridesInheritanceBehavior = true,
            () => metadata.SubPropertiesDoNotAffectRender = true,
            () => metadata.DefaultUpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        ];
        var failures = new List<Exception?>();
        foreach (var change in changes)
        {
            failures.Add(Capture(change));
        }

        var trigger = metadata.DefaultUpdateSourceTrigger;
        var unchanged = !metadata.Inherits && !metadata.AffectsMeasure && metadata.IsDataBindingAllowed;
        foreach (var failure in failures)
        {
            await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        }

        await Assert.That(unchanged).IsTrue();
        await Assert.That(trigger).IsEqualTo(UpdateSourceTrigger.PropertyChanged);
    }

    /// <summary>Uses only real protected metadata hooks and records state after each base implementation.</summary>
    private sealed class ObservedMetadata : FrameworkPropertyMetadata
    {
        /// <summary>Gets the actual base metadata supplied to Merge.</summary>
        internal PropertyMetadata? MergedBase { get; private set; }

        /// <summary>Gets the actual merge identity.</summary>
        internal DependencyProperty? MergedProperty { get; private set; }

        /// <summary>Gets the actual application identity.</summary>
        internal DependencyProperty? AppliedProperty { get; private set; }

        /// <summary>Gets the supplied override type, or null for registration.</summary>
        internal Type? AppliedType { get; private set; }

        /// <summary>Gets whether inherited flags were merged before application.</summary>
        internal bool InheritedAtApply { get; private set; }

        /// <summary>Gets the actual read-only authority observed in OnApply.</summary>
        internal bool ReadOnlyAtApply { get; private set; }

        /// <summary>Gets the framework binding policy after the real base OnApply.</summary>
        internal bool BindingAllowedAtApply { get; private set; }

        /// <summary>Gets the merge count.</summary>
        internal int MergeCalls { get; private set; }

        /// <summary>Gets the application count.</summary>
        internal int ApplyCalls { get; private set; }

        /// <summary>Gets whether application completed and sealed the metadata.</summary>
        internal bool Sealed => IsSealed;

        /// <inheritdoc/>
        protected override void Merge(PropertyMetadata baseMetadata, DependencyProperty dp)
        {
            base.Merge(baseMetadata, dp);
            MergedBase = baseMetadata;
            MergedProperty = dp;
            MergeCalls++;
        }

        /// <inheritdoc/>
        protected override void OnApply(DependencyProperty dp, Type? targetType)
        {
            base.OnApply(dp, targetType);
            AppliedProperty = dp;
            AppliedType = targetType;
            InheritedAtApply = Inherits;
            ReadOnlyAtApply = dp.ReadOnly;
            BindingAllowedAtApply = IsDataBindingAllowed;
            ApplyCalls++;
        }
    }
}

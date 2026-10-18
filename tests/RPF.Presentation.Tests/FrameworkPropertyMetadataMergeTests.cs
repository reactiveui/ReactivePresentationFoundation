// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises documented framework metadata merging through real property registration.</summary>
public sealed partial class FrameworkPropertyMetadataMergeTests
{
    /// <summary>The finite available extent used for a real layout invalidation control.</summary>
    private const double LayoutExtent = 100;

    /// <summary>An explicit false cannot clear a documented monotonic behavior inherited from base metadata.</summary>
    /// <param name="name">The public metadata property.</param>
    /// <param name="flag">Its canonical constructor option.</param>
    /// <returns>The captured assertions.</returns>
    [Test]
    [Arguments(nameof(FrameworkPropertyMetadata.AffectsMeasure), FrameworkPropertyMetadataOptions.AffectsMeasure)]
    [Arguments(nameof(FrameworkPropertyMetadata.AffectsArrange), FrameworkPropertyMetadataOptions.AffectsArrange)]
    [Arguments(nameof(FrameworkPropertyMetadata.AffectsParentMeasure), FrameworkPropertyMetadataOptions.AffectsParentMeasure)]
    [Arguments(nameof(FrameworkPropertyMetadata.AffectsParentArrange), FrameworkPropertyMetadataOptions.AffectsParentArrange)]
    [Arguments(nameof(FrameworkPropertyMetadata.AffectsRender), FrameworkPropertyMetadataOptions.AffectsRender)]
    [Arguments(nameof(FrameworkPropertyMetadata.BindsTwoWayByDefault), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault)]
    [Arguments(nameof(FrameworkPropertyMetadata.IsNotDataBindable), FrameworkPropertyMetadataOptions.NotDataBindable)]
    public async Task DocumentedMonotonicFlagsRetainInheritedTrue(string name, FrameworkPropertyMetadataOptions flag)
    {
        var original = new FrameworkPropertyMetadata(null, flag);
        var property = Register(name, original);
        var derived = new FrameworkPropertyMetadata();
        WriteFlag(derived, name, false);
        property.OverrideMetadata(typeof(DerivedOwner), derived);
        property.OverrideMetadata(typeof(LeafOwner), new FrameworkPropertyMetadata());
        var baseValue = ReadFlag(original, name);
        var derivedValue = ReadFlag(derived, name);
        var leafValue = ReadFlag((FrameworkPropertyMetadata)property.GetMetadata(typeof(LeafOwner)), name);
        await Assert.That(baseValue && derivedValue && leafValue).IsTrue();
    }

    /// <summary>The four documented exceptions preserve an explicit false while leaving base metadata unchanged.</summary>
    /// <param name="name">The public metadata property.</param>
    /// <param name="flag">Its canonical constructor option.</param>
    /// <returns>The captured assertions.</returns>
    [Test]
    [Arguments(nameof(FrameworkPropertyMetadata.Inherits), FrameworkPropertyMetadataOptions.Inherits)]
    [Arguments(nameof(FrameworkPropertyMetadata.Journal), FrameworkPropertyMetadataOptions.Journal)]
    [Arguments(nameof(FrameworkPropertyMetadata.OverridesInheritanceBehavior), FrameworkPropertyMetadataOptions.OverridesInheritanceBehavior)]
    [Arguments(nameof(FrameworkPropertyMetadata.SubPropertiesDoNotAffectRender), FrameworkPropertyMetadataOptions.SubPropertiesDoNotAffectRender)]
    public async Task DocumentedReplaceableFlagsPermitExplicitFalse(string name, FrameworkPropertyMetadataOptions flag)
    {
        var original = new FrameworkPropertyMetadata(null, flag);
        var property = Register(name, original);
        var derived = new FrameworkPropertyMetadata();
        WriteFlag(derived, name, false);
        property.OverrideMetadata(typeof(DerivedOwner), derived);
        property.OverrideMetadata(typeof(LeafOwner), new FrameworkPropertyMetadata());
        var baseValue = ReadFlag(original, name);
        var derivedValue = ReadFlag(derived, name);
        var leafValue = ReadFlag((FrameworkPropertyMetadata)property.GetMetadata(typeof(LeafOwner)), name);
        await Assert.That(baseValue).IsTrue();
        await Assert.That(derivedValue || leafValue).IsFalse();
    }

    /// <summary>The bounded omitted-option policy retains inherited values; flags-None tracking is not a native observation.</summary>
    /// <param name="flagsConstructor">Whether the override uses the canonical flags-None constructor.</param>
    /// <returns>The captured assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task LocalOmittedOptionPolicyRetainsInheritanceAndSourceTrigger(bool flagsConstructor)
    {
        var original = new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.Journal)
        {
            DefaultUpdateSourceTrigger = UpdateSourceTrigger.LostFocus,
        };
        var propertyName = flagsConstructor
            ? $"{nameof(LocalOmittedOptionPolicyRetainsInheritanceAndSourceTrigger)}Flags"
            : $"{nameof(LocalOmittedOptionPolicyRetainsInheritanceAndSourceTrigger)}Default";
        var property = Register(propertyName, original);
        var derived = flagsConstructor ? new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.None) : new FrameworkPropertyMetadata();
        property.OverrideMetadata(typeof(DerivedOwner), derived);
        var inherited = derived.Inherits && derived.Journal;
        var trigger = derived.DefaultUpdateSourceTrigger;
        await Assert.That(inherited).IsTrue();
        await Assert.That(trigger).IsEqualTo(UpdateSourceTrigger.LostFocus);
    }

    /// <summary>A deliberately assigned trigger overrides inherited timing, while the documented Default value is rejected.</summary>
    /// <returns>The captured assertions.</returns>
    [Test]
    public async Task ExplicitSourceTriggerReplacesInheritedTimingAndRejectsDefault()
    {
        var original = new FrameworkPropertyMetadata { DefaultUpdateSourceTrigger = UpdateSourceTrigger.LostFocus };
        var property = Register(nameof(ExplicitSourceTriggerReplacesInheritedTimingAndRejectsDefault), original);
        var derived = new FrameworkPropertyMetadata { DefaultUpdateSourceTrigger = UpdateSourceTrigger.Explicit };
        var failure = Capture(() => derived.DefaultUpdateSourceTrigger = UpdateSourceTrigger.Default);
        var retained = derived.DefaultUpdateSourceTrigger;
        property.OverrideMetadata(typeof(DerivedOwner), derived);
        var applied = derived.DefaultUpdateSourceTrigger;
        await Assert.That(failure).IsTypeOf<ArgumentException>();
        await Assert.That(retained).IsEqualTo(UpdateSourceTrigger.Explicit);
        await Assert.That(applied).IsEqualTo(UpdateSourceTrigger.Explicit);
    }

    /// <summary>Omitted defaults inherit, while an object-typed explicit null replaces the base default.</summary>
    /// <returns>The captured assertions.</returns>
    [Test]
    public async Task OmittedAndExplicitNullDefaultsRemainDistinct()
    {
        var value = new object();
        var property = Register(nameof(OmittedAndExplicitNullDefaultsRemainDistinct), new(value));
        var inherited = new FrameworkPropertyMetadata();
        var cleared = new FrameworkPropertyMetadata((object?)null);
        property.OverrideMetadata(typeof(DerivedOwner), inherited);
        property.OverrideMetadata(typeof(LeafOwner), cleared);
        var inheritedValue = inherited.DefaultValue;
        var clearedValue = cleared.DefaultValue;
        await Assert.That(inheritedValue).IsSameReferenceAs(value);
        await Assert.That(clearedValue).IsNull();
    }

    /// <summary>A merged measure flag drives real invalidation even when the override disables the legacy unspecified-layout fallback.</summary>
    /// <returns>The captured owner observations.</returns>
    [Test]
    public async Task MergedMeasureBehaviorInvalidatesAnActuallyMeasuredOwner()
    {
        var property = Register(nameof(MergedMeasureBehaviorInvalidatesAnActuallyMeasuredOwner), new(null, FrameworkPropertyMetadataOptions.AffectsMeasure));
        property.OverrideMetadata(typeof(DerivedOwner), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.None));
        var owner = new DerivedOwner();
        owner.Measure(new(LayoutExtent, LayoutExtent));
        var wasValid = owner.IsMeasureValid;
        owner.SetValue(property, new());
        var invalidated = !owner.IsMeasureValid;
        await Assert.That(wasValid && invalidated).IsTrue();
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Input;
using System.Windows.Input.Manipulations;

namespace RPF.Presentation.Tests;

/// <summary>Checks manipulation wrappers and their conversion into real inertia processor settings.</summary>
[SuppressMessage(
    "Maintainability",
    "SST1471",
    Justification = "Literal vectors exercise independent coordinates, signed zero, float rounding, deferred validation, and degree conversion order.")]
public sealed class InertiaBehaviorContracts
{
    /// <summary>The canonical setter exception parameter name.</summary>
    private const string ValueParameterName = "value";

    /// <summary>The two-dimensional X velocity setting name.</summary>
    private const string InitialVelocityXPropertyName = "InitialVelocityX";

    /// <summary>The two-dimensional Y velocity setting name.</summary>
    private const string InitialVelocityYPropertyName = "InitialVelocityY";

    /// <summary>The desired deceleration setting name.</summary>
    private const string DesiredDecelerationPropertyName = "DesiredDeceleration";

    /// <summary>The rotational velocity setting name.</summary>
    private const string InitialVelocityPropertyName = "InitialVelocity";

    /// <summary>Every default sentinel remains observable without enabling application.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultsAreUnsetAndExpansionRadiusIsOne()
    {
        var translation = new InertiaTranslationBehavior();
        var rotation = new InertiaRotationBehavior();
        var expansion = new InertiaExpansionBehavior();
        await AssertVectorNaN(translation.InitialVelocity);
        await Assert.That(double.IsNaN(translation.DesiredDeceleration)).IsTrue();
        await Assert.That(double.IsNaN(translation.DesiredDisplacement)).IsTrue();
        await Assert.That(double.IsNaN(rotation.InitialVelocity)).IsTrue();
        await Assert.That(double.IsNaN(rotation.DesiredDeceleration)).IsTrue();
        await Assert.That(double.IsNaN(rotation.DesiredRotation)).IsTrue();
        await AssertVectorNaN(expansion.InitialVelocity);
        await AssertVectorNaN(expansion.DesiredExpansion);
        await Assert.That(double.IsNaN(expansion.DesiredDeceleration)).IsTrue();
        await Assert.That(expansion.InitialRadius).IsEqualTo(1);
        await Assert.That(CanUse(translation)).IsFalse();
        await Assert.That(CanUse(rotation)).IsFalse();
        await Assert.That(CanUse(expansion)).IsFalse();
    }

    /// <summary>Null and untouched wrappers leave existing behavior objects installed, even with unusable inputs.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullAndUnsetApplicationLeaveProcessorUntouched()
    {
        var processor = new InertiaProcessor2D();
        var translation = processor.TranslationBehavior;
        var rotation = processor.RotationBehavior;
        var expansion = processor.ExpansionBehavior;
        Apply<InertiaTranslationBehavior>(null, processor, new Vector(double.NaN, double.PositiveInfinity));
        Apply(new InertiaTranslationBehavior(), processor, new Vector(double.NaN, double.PositiveInfinity));
        Apply<InertiaRotationBehavior>(null, processor, double.NaN);
        Apply(new InertiaRotationBehavior(), processor, double.NaN);
        Apply<InertiaExpansionBehavior>(null, processor, new Vector(double.NaN, double.PositiveInfinity));
        Apply(new InertiaExpansionBehavior(), processor, new Vector(double.NaN, double.PositiveInfinity));
        await Assert.That(ReferenceEquals(translation, processor.TranslationBehavior)).IsTrue();
        await Assert.That(ReferenceEquals(rotation, processor.RotationBehavior)).IsTrue();
        await Assert.That(ReferenceEquals(expansion, processor.ExpansionBehavior)).IsTrue();
        Apply<InertiaTranslationBehavior>(null, null, new Vector(double.NaN, double.NaN));
        Apply(new InertiaTranslationBehavior(), null, new Vector(double.NaN, double.NaN));
        Apply<InertiaRotationBehavior>(null, null, double.NaN);
        Apply(new InertiaRotationBehavior(), null, double.NaN);
        Apply<InertiaExpansionBehavior>(null, null, new Vector(double.NaN, double.NaN));
        Apply(new InertiaExpansionBehavior(), null, new Vector(double.NaN, double.NaN));
    }

    /// <summary>Internal constructors store initial velocities without setting the explicit-velocity flag.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ImplicitVelocitiesDoNotEnableApplicationAndFallbackStillWins()
    {
        var initial = new Vector(11, 13);
        var translation = CreateImplicit<InertiaTranslationBehavior>(initial);
        var rotation = CreateImplicit<InertiaRotationBehavior>(17.0);
        var expansion = CreateImplicit<InertiaExpansionBehavior>(initial);
        await Assert.That(translation.InitialVelocity).IsEqualTo(initial);
        await Assert.That(rotation.InitialVelocity).IsEqualTo(17);
        await Assert.That(expansion.InitialVelocity).IsEqualTo(initial);
        await Assert.That(CanUse(translation)).IsFalse();
        await Assert.That(CanUse(rotation)).IsFalse();
        await Assert.That(CanUse(expansion)).IsFalse();
        var processor = new InertiaProcessor2D();
        translation.DesiredDisplacement = 19;
        rotation.DesiredRotation = 23;
        expansion.InitialRadius = 29;
        Apply(translation, processor, new Vector(31, 37));
        Apply(rotation, processor, 41.0);
        Apply(expansion, processor, new Vector(43, 47));
        await Assert.That(processor.TranslationBehavior.InitialVelocityX).IsEqualTo(31F);
        await Assert.That(processor.TranslationBehavior.InitialVelocityY).IsEqualTo(37F);
        await Assert.That(processor.RotationBehavior.InitialVelocity).IsEqualTo((float)(41.0 * Math.PI / 180.0));
        await Assert.That(processor.ExpansionBehavior.InitialVelocityX).IsEqualTo(43F);
        await Assert.That(processor.ExpansionBehavior.InitialVelocityY).IsEqualTo(47F);
        await Assert.That(processor.ExpansionBehavior.InitialRadius).IsEqualTo(29F);
    }

    /// <summary>Each assignable property independently enables its corresponding wrapper.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EveryExplicitPropertyEnablesApplication()
    {
        await Assert.That(CanUse(new InertiaTranslationBehavior { InitialVelocity = default })).IsTrue();
        await Assert.That(CanUse(new InertiaTranslationBehavior { DesiredDeceleration = 0 })).IsTrue();
        await Assert.That(CanUse(new InertiaTranslationBehavior { DesiredDisplacement = 0 })).IsTrue();
        await Assert.That(CanUse(new InertiaRotationBehavior { InitialVelocity = 0 })).IsTrue();
        await Assert.That(CanUse(new InertiaRotationBehavior { DesiredDeceleration = 0 })).IsTrue();
        await Assert.That(CanUse(new InertiaRotationBehavior { DesiredRotation = 0 })).IsTrue();
        await Assert.That(CanUse(new InertiaExpansionBehavior { InitialVelocity = default })).IsTrue();
        await Assert.That(CanUse(new InertiaExpansionBehavior { InitialRadius = 1 })).IsTrue();
        await Assert.That(CanUse(new InertiaExpansionBehavior { DesiredDeceleration = 0 })).IsTrue();
        await Assert.That(CanUse(new InertiaExpansionBehavior { DesiredExpansion = default })).IsTrue();
    }

    /// <summary>Desired scalar setters reject nonfinite values before changing stored state or flags.</summary>
    /// <param name="value">The rejected value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(double.NaN)]
    [Arguments(double.PositiveInfinity)]
    [Arguments(double.NegativeInfinity)]
    public async Task NonfiniteScalarTargetsAreRejectedAtomically(double value)
    {
        var translation = new InertiaTranslationBehavior { DesiredDisplacement = 11 };
        var rotation = new InertiaRotationBehavior { DesiredRotation = 13 };
        var expansion = new InertiaExpansionBehavior { DesiredExpansion = new(17, 19) };
        await AssertSetterFailure(() => translation.DesiredDeceleration = value);
        await AssertSetterFailure(() => rotation.DesiredDeceleration = value);
        await AssertSetterFailure(() => expansion.DesiredDeceleration = value);
        await Assert.That(translation.DesiredDisplacement).IsEqualTo(11);
        await Assert.That(rotation.DesiredRotation).IsEqualTo(13);
        await Assert.That(expansion.DesiredExpansion).IsEqualTo(new(17, 19));
        await Assert.That(double.IsNaN(translation.DesiredDeceleration)).IsTrue();
        await Assert.That(double.IsNaN(rotation.DesiredDeceleration)).IsTrue();
        await Assert.That(double.IsNaN(expansion.DesiredDeceleration)).IsTrue();
        var processor = new InertiaProcessor2D();
        Apply(translation, processor, new Vector(1, 2));
        Apply(rotation, processor, 3.0);
        Apply(expansion, processor, new Vector(5, 7));
        await Assert.That(processor.TranslationBehavior.DesiredDisplacement).IsEqualTo(11F);
        await Assert.That(processor.RotationBehavior.DesiredRotation).IsEqualTo((float)(13.0 * Math.PI / 180.0));
        await Assert.That(processor.ExpansionBehavior.DesiredExpansionX).IsEqualTo(17F);
        await Assert.That(processor.ExpansionBehavior.DesiredExpansionY).IsEqualTo(19F);
        translation.DesiredDeceleration = 23;
        rotation.DesiredDeceleration = 29;
        await AssertSetterFailure(() => translation.DesiredDisplacement = value);
        await AssertSetterFailure(() => rotation.DesiredRotation = value);
        await Assert.That(translation.DesiredDeceleration).IsEqualTo(23);
        await Assert.That(rotation.DesiredDeceleration).IsEqualTo(29);
        await Assert.That(double.IsNaN(translation.DesiredDisplacement)).IsTrue();
        await Assert.That(double.IsNaN(rotation.DesiredRotation)).IsTrue();
        Apply(translation, processor, new Vector(1, 2));
        Apply(rotation, processor, 3.0);
        await Assert.That(processor.TranslationBehavior.DesiredDeceleration).IsEqualTo(23F);
        await Assert.That(processor.RotationBehavior.DesiredDeceleration).IsEqualTo((float)(29.0 * Math.PI / 180.0));
        var untouchedTranslation = new InertiaTranslationBehavior();
        var untouchedRotation = new InertiaRotationBehavior();
        var untouchedExpansion = new InertiaExpansionBehavior();
        await AssertSetterFailure(() => untouchedTranslation.DesiredDeceleration = value);
        await AssertSetterFailure(() => untouchedTranslation.DesiredDisplacement = value);
        await AssertSetterFailure(() => untouchedRotation.DesiredDeceleration = value);
        await AssertSetterFailure(() => untouchedRotation.DesiredRotation = value);
        await AssertSetterFailure(() => untouchedExpansion.DesiredDeceleration = value);
        await Assert.That(CanUse(untouchedTranslation)).IsFalse();
        await Assert.That(CanUse(untouchedRotation)).IsFalse();
        await Assert.That(CanUse(untouchedExpansion)).IsFalse();
    }

    /// <summary>Finite negative scalar targets remain valid wrapper state and each target clears its alternative.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DesiredTargetsClearAlternativesAndAllowNegativeFiniteValues()
    {
        var translation = new InertiaTranslationBehavior { DesiredDisplacement = -11 };
        var rotation = new InertiaRotationBehavior { DesiredRotation = -13 };
        var expansion = new InertiaExpansionBehavior { DesiredExpansion = new(-17, -19) };
        await Assert.That(translation.DesiredDisplacement).IsEqualTo(-11);
        await Assert.That(rotation.DesiredRotation).IsEqualTo(-13);
        await Assert.That(expansion.DesiredExpansion).IsEqualTo(new(-17, -19));
        translation.DesiredDeceleration = -23;
        rotation.DesiredDeceleration = -29;
        expansion.DesiredDeceleration = -31;
        await Assert.That(translation.DesiredDeceleration).IsEqualTo(-23);
        await Assert.That(rotation.DesiredDeceleration).IsEqualTo(-29);
        await Assert.That(expansion.DesiredDeceleration).IsEqualTo(-31);
        await Assert.That(double.IsNaN(translation.DesiredDisplacement)).IsTrue();
        await Assert.That(double.IsNaN(rotation.DesiredRotation)).IsTrue();
        await AssertVectorNaN(expansion.DesiredExpansion);
        translation.DesiredDisplacement = -37;
        rotation.DesiredRotation = -41;
        expansion.DesiredExpansion = new(-43, -47);
        await Assert.That(double.IsNaN(translation.DesiredDeceleration)).IsTrue();
        await Assert.That(double.IsNaN(rotation.DesiredDeceleration)).IsTrue();
        await Assert.That(double.IsNaN(expansion.DesiredDeceleration)).IsTrue();
        await Assert.That(translation.DesiredDisplacement).IsEqualTo(-37);
        await Assert.That(rotation.DesiredRotation).IsEqualTo(-41);
        await Assert.That(expansion.DesiredExpansion).IsEqualTo(new(-43, -47));
    }

    /// <summary>Unvalidated velocities, vector targets, and radii preserve nonfinite values until application.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnvalidatedWrapperValuesRemainObservable()
    {
        var vector = new Vector(double.PositiveInfinity, double.NegativeInfinity);
        var translation = new InertiaTranslationBehavior { InitialVelocity = vector };
        var rotation = new InertiaRotationBehavior { InitialVelocity = double.NaN };
        var expansion = new InertiaExpansionBehavior
        {
            InitialVelocity = vector,
            DesiredDeceleration = 11,
            DesiredExpansion = new(double.NaN, double.NegativeInfinity),
            InitialRadius = double.NaN,
        };
        await Assert.That(translation.InitialVelocity).IsEqualTo(vector);
        await Assert.That(double.IsNaN(rotation.InitialVelocity)).IsTrue();
        await Assert.That(expansion.InitialVelocity).IsEqualTo(vector);
        await Assert.That(double.IsNaN(expansion.DesiredExpansion.X)).IsTrue();
        await Assert.That(double.IsNegativeInfinity(expansion.DesiredExpansion.Y)).IsTrue();
        await Assert.That(double.IsNaN(expansion.DesiredDeceleration)).IsTrue();
        await Assert.That(double.IsNaN(expansion.InitialRadius)).IsTrue();
        await Assert.That(CanUse(translation)).IsTrue();
        await Assert.That(CanUse(rotation)).IsTrue();
        await Assert.That(CanUse(expansion)).IsTrue();
        expansion.InitialRadius = double.NegativeInfinity;
        await Assert.That(double.IsNegativeInfinity(expansion.InitialRadius)).IsTrue();
        rotation.InitialVelocity = double.PositiveInfinity;
        await Assert.That(double.IsPositiveInfinity(rotation.InitialVelocity)).IsTrue();
    }

    /// <summary>Vector assignments make value copies and scalar assignments retain signed-zero bits.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WrapperStorageCopiesVectorsAndPreservesSignedZero()
    {
        var vector = new Vector(11, 13);
        var translation = new InertiaTranslationBehavior { InitialVelocity = vector, DesiredDeceleration = -0.0 };
        var rotation = new InertiaRotationBehavior { InitialVelocity = -0.0, DesiredDeceleration = -0.0 };
        var expansion = new InertiaExpansionBehavior
        {
            InitialVelocity = vector,
            DesiredExpansion = vector,
            InitialRadius = -0.0,
        };
        vector.X = 17;
        var retrieved = translation.InitialVelocity;
        retrieved.Y = 19;
        var retrievedExpansion = expansion.DesiredExpansion;
        retrievedExpansion.X = 23;
        await Assert.That(translation.InitialVelocity).IsEqualTo(new(11, 13));
        await Assert.That(expansion.InitialVelocity).IsEqualTo(new(11, 13));
        await Assert.That(expansion.DesiredExpansion).IsEqualTo(new(11, 13));
        await Assert.That(BitConverter.DoubleToInt64Bits(translation.DesiredDeceleration)).IsEqualTo(long.MinValue);
        await Assert.That(BitConverter.DoubleToInt64Bits(rotation.InitialVelocity)).IsEqualTo(long.MinValue);
        await Assert.That(BitConverter.DoubleToInt64Bits(rotation.DesiredDeceleration)).IsEqualTo(long.MinValue);
        await Assert.That(BitConverter.DoubleToInt64Bits(expansion.InitialRadius)).IsEqualTo(long.MinValue);
        translation.DesiredDisplacement = -0.0;
        rotation.DesiredRotation = -0.0;
        expansion.DesiredDeceleration = -0.0;
        await Assert.That(BitConverter.DoubleToInt64Bits(translation.DesiredDisplacement)).IsEqualTo(long.MinValue);
        await Assert.That(BitConverter.DoubleToInt64Bits(rotation.DesiredRotation)).IsEqualTo(long.MinValue);
        await Assert.That(BitConverter.DoubleToInt64Bits(expansion.DesiredDeceleration)).IsEqualTo(long.MinValue);
    }

    /// <summary>Initial velocity alone applies float-rounded components and overrides the fallback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitTranslationVelocityAppliesWithoutTarget()
    {
        var processor = new InertiaProcessor2D();
        var old = processor.TranslationBehavior;
        var velocity = new Vector(1.00000007, -2.00000014);
        var behavior = new InertiaTranslationBehavior { InitialVelocity = velocity };
        Apply(behavior, processor, new Vector(99, 101));
        await Assert.That(ReferenceEquals(old, processor.TranslationBehavior)).IsFalse();
        await Assert.That(processor.TranslationBehavior.InitialVelocityX).IsEqualTo((float)velocity.X);
        await Assert.That(processor.TranslationBehavior.InitialVelocityY).IsEqualTo((float)velocity.Y);
        await Assert.That(float.IsNaN(processor.TranslationBehavior.DesiredDeceleration)).IsTrue();
        await Assert.That(float.IsNaN(processor.TranslationBehavior.DesiredDisplacement)).IsTrue();
    }

    /// <summary>Translation uses only the last target and uses the supplied fallback when velocity is implicit.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [SuppressMessage("Style", "SST1139", Justification = "These expectations preserve explicit binary64-to-binary32 narrowing of the supplied double-valued test vectors.")]
    public async Task TranslationTargetsSelectLastAssignment()
    {
        var processor = new InertiaProcessor2D();
        var behavior = new InertiaTranslationBehavior { DesiredDisplacement = 11, DesiredDeceleration = 2.00000014 };
        Apply(behavior, processor, new Vector(3.00000021, -5.00000035));
        await Assert.That(processor.TranslationBehavior.InitialVelocityX).IsEqualTo((float)3.00000021);
        await Assert.That(processor.TranslationBehavior.InitialVelocityY).IsEqualTo((float)(-5.00000035));
        await Assert.That(processor.TranslationBehavior.DesiredDeceleration).IsEqualTo((float)2.00000014);
        await Assert.That(float.IsNaN(processor.TranslationBehavior.DesiredDisplacement)).IsTrue();
        behavior.DesiredDisplacement = 7.00000049;
        Apply(behavior, processor, new Vector(13, 17));
        await Assert.That(processor.TranslationBehavior.DesiredDisplacement).IsEqualTo((float)7.00000049);
        await Assert.That(float.IsNaN(processor.TranslationBehavior.DesiredDeceleration)).IsTrue();
    }

    /// <summary>Rotation converts degree settings before float rounding and leaves unselected targets unset.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RotationConvertsVelocityAndBothTargetModes()
    {
        var processor = new InertiaProcessor2D();
        var old = processor.RotationBehavior;
        var behavior = new InertiaRotationBehavior { InitialVelocity = -17.123456789 };
        Apply(behavior, processor, 99.0);
        await Assert.That(ReferenceEquals(old, processor.RotationBehavior)).IsFalse();
        await Assert.That(processor.RotationBehavior.InitialVelocity).IsEqualTo((float)(-17.123456789 * Math.PI / 180.0));
        await Assert.That(float.IsNaN(processor.RotationBehavior.DesiredDeceleration)).IsTrue();
        await Assert.That(float.IsNaN(processor.RotationBehavior.DesiredRotation)).IsTrue();
        behavior.DesiredRotation = 23;
        behavior.DesiredDeceleration = 29.123456789;
        Apply(behavior, processor, 101.0);
        await Assert.That(processor.RotationBehavior.DesiredDeceleration).IsEqualTo((float)(29.123456789 * Math.PI / 180.0));
        await Assert.That(float.IsNaN(processor.RotationBehavior.DesiredRotation)).IsTrue();
        behavior.DesiredRotation = 31.123456789;
        Apply(behavior, processor, 103.0);
        await Assert.That(processor.RotationBehavior.DesiredRotation).IsEqualTo((float)(31.123456789 * Math.PI / 180.0));
        await Assert.That(float.IsNaN(processor.RotationBehavior.DesiredDeceleration)).IsTrue();
        var fallback = new InertiaRotationBehavior { DesiredDeceleration = 37 };
        Apply(fallback, processor, -41.123456789);
        await Assert.That(processor.RotationBehavior.InitialVelocity).IsEqualTo((float)(-41.123456789 * Math.PI / 180.0));
    }

    /// <summary>Expansion supports initial velocity alone and float-rounded unequal coordinates.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [SuppressMessage("Style", "SST1139", Justification = "These expectations preserve explicit binary64-to-binary32 narrowing of the supplied double-valued test vectors.")]
    public async Task ExplicitExpansionVelocityAppliesWithoutTarget()
    {
        var processor = new InertiaProcessor2D();
        var old = processor.ExpansionBehavior;
        var behavior = new InertiaExpansionBehavior { InitialVelocity = new(1.00000007, -2.00000014) };
        Apply(behavior, processor, new Vector(99, 101));
        await Assert.That(ReferenceEquals(old, processor.ExpansionBehavior)).IsFalse();
        await Assert.That(processor.ExpansionBehavior.InitialVelocityX).IsEqualTo((float)1.00000007);
        await Assert.That(processor.ExpansionBehavior.InitialVelocityY).IsEqualTo((float)(-2.00000014));
        await Assert.That(float.IsNaN(processor.ExpansionBehavior.DesiredDeceleration)).IsTrue();
        await Assert.That(float.IsNaN(processor.ExpansionBehavior.DesiredExpansionX)).IsTrue();
        await Assert.That(float.IsNaN(processor.ExpansionBehavior.DesiredExpansionY)).IsTrue();
        await Assert.That(processor.ExpansionBehavior.InitialRadius).IsEqualTo(1F);
    }

    /// <summary>Expansion's target modes and optional radius each use their canonical assignment order.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [SuppressMessage("Style", "SST1139", Justification = "These expectations preserve explicit binary64-to-binary32 narrowing of the supplied double-valued test vectors.")]
    public async Task ExpansionTargetsAndRadiusApplyIndependently()
    {
        var processor = new InertiaProcessor2D();
        var behavior = new InertiaExpansionBehavior { DesiredExpansion = new(11, 13), DesiredDeceleration = 2.00000014 };
        Apply(behavior, processor, new Vector(3, 5));
        await Assert.That(processor.ExpansionBehavior.DesiredDeceleration).IsEqualTo((float)2.00000014);
        await Assert.That(float.IsNaN(processor.ExpansionBehavior.DesiredExpansionX)).IsTrue();
        await Assert.That(float.IsNaN(processor.ExpansionBehavior.DesiredExpansionY)).IsTrue();
        behavior.DesiredExpansion = new(7.00000049, 11.00000077);
        behavior.InitialRadius = 13.00000091;
        Apply(behavior, processor, new Vector(17, 19));
        await Assert.That(processor.ExpansionBehavior.InitialVelocityX).IsEqualTo(17F);
        await Assert.That(processor.ExpansionBehavior.InitialVelocityY).IsEqualTo(19F);
        await Assert.That(processor.ExpansionBehavior.DesiredExpansionX).IsEqualTo((float)7.00000049);
        await Assert.That(processor.ExpansionBehavior.DesiredExpansionY).IsEqualTo((float)11.00000077);
        await Assert.That(processor.ExpansionBehavior.InitialRadius).IsEqualTo((float)13.00000091);
        await Assert.That(float.IsNaN(processor.ExpansionBehavior.DesiredDeceleration)).IsTrue();
        Apply(new InertiaExpansionBehavior { InitialRadius = 23 }, processor, new Vector(29, 31));
        await Assert.That(processor.ExpansionBehavior.InitialRadius).IsEqualTo(23F);
        await Assert.That(float.IsNaN(processor.ExpansionBehavior.DesiredDeceleration)).IsTrue();
        await Assert.That(float.IsNaN(processor.ExpansionBehavior.DesiredExpansionX)).IsTrue();
        await Assert.That(float.IsNaN(processor.ExpansionBehavior.DesiredExpansionY)).IsTrue();
    }

    /// <summary>Conversion errors occur before installation and expose the first failing two-dimensional setting.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedTranslationApplicationPreservesInstalledBehaviorAndValidationOrder()
    {
        var processor = new InertiaProcessor2D();
        var original = processor.TranslationBehavior;
        var behavior = new InertiaTranslationBehavior
        {
            InitialVelocity = new(double.NaN, double.PositiveInfinity),
            DesiredDeceleration = -11,
        };
        await AssertApplyFailure(() => Apply(behavior, processor, default(Vector)), float.NaN, InitialVelocityXPropertyName);
        behavior.InitialVelocity = new(1, double.PositiveInfinity);
        await AssertApplyFailure(() => Apply(behavior, processor, default(Vector)), float.PositiveInfinity, InitialVelocityYPropertyName);
        behavior.InitialVelocity = new(1, 2);
        await AssertApplyFailure(() => Apply(behavior, processor, default(Vector)), -11F, DesiredDecelerationPropertyName);
        behavior.DesiredDisplacement = -13;
        await AssertApplyFailure(() => Apply(behavior, processor, default(Vector)), -13F, "DesiredDisplacement");
        await Assert.That(ReferenceEquals(original, processor.TranslationBehavior)).IsTrue();
        var fallback = new InertiaTranslationBehavior { DesiredDisplacement = 17 };
        await AssertApplyFailure(() => Apply(fallback, processor, new Vector(double.NaN, double.PositiveInfinity)), float.NaN, InitialVelocityXPropertyName);
        await AssertApplyFailure(() => Apply(fallback, processor, new Vector(1, double.PositiveInfinity)), float.PositiveInfinity, InitialVelocityYPropertyName);
        await Assert.That(ReferenceEquals(original, processor.TranslationBehavior)).IsTrue();
    }

    /// <summary>Rotation validates converted velocity before target and preserves the installed behavior on failure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedRotationApplicationPreservesInstalledBehaviorAndValidationOrder()
    {
        var processor = new InertiaProcessor2D();
        var original = processor.RotationBehavior;
        var behavior = new InertiaRotationBehavior { InitialVelocity = double.NaN, DesiredDeceleration = -11 };
        await AssertApplyFailure(() => Apply(behavior, processor, 0.0), float.NaN, InitialVelocityPropertyName);
        behavior.InitialVelocity = 17;
        await AssertApplyFailure(() => Apply(behavior, processor, 0.0), (float)(-11.0 * Math.PI / 180.0), DesiredDecelerationPropertyName);
        behavior.DesiredRotation = -23;
        await AssertApplyFailure(() => Apply(behavior, processor, 0.0), (float)(-23.0 * Math.PI / 180.0), "DesiredRotation");
        var fallback = new InertiaRotationBehavior { DesiredRotation = 29 };
        await AssertApplyFailure(() => Apply(fallback, processor, double.PositiveInfinity), float.PositiveInfinity, InitialVelocityPropertyName);
        await Assert.That(ReferenceEquals(original, processor.RotationBehavior)).IsTrue();
    }

    /// <summary>Expansion validates X, Y, target components, then radius before installing a behavior.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedExpansionApplicationPreservesInstalledBehaviorAndValidationOrder()
    {
        var processor = new InertiaProcessor2D();
        var original = processor.ExpansionBehavior;
        var behavior = new InertiaExpansionBehavior
        {
            InitialVelocity = new(double.NaN, double.PositiveInfinity),
            DesiredExpansion = new(-11, -13),
            InitialRadius = 0,
        };
        await AssertApplyFailure(() => Apply(behavior, processor, default(Vector)), float.NaN, InitialVelocityXPropertyName);
        behavior.InitialVelocity = new(1, double.PositiveInfinity);
        await AssertApplyFailure(() => Apply(behavior, processor, default(Vector)), float.PositiveInfinity, InitialVelocityYPropertyName);
        behavior.InitialVelocity = new(1, 2);
        await AssertApplyFailure(() => Apply(behavior, processor, default(Vector)), -11F, "DesiredExpansionX");
        behavior.DesiredExpansion = new(11, -13);
        await AssertApplyFailure(() => Apply(behavior, processor, default(Vector)), -13F, "DesiredExpansionY");
        behavior.DesiredExpansion = new(11, 13);
        await AssertApplyFailure(() => Apply(behavior, processor, default(Vector)), 0F, "InitialRadius");
        behavior.DesiredDeceleration = -17;
        await AssertApplyFailure(() => Apply(behavior, processor, default(Vector)), -17F, DesiredDecelerationPropertyName);
        var fallback = new InertiaExpansionBehavior { InitialRadius = 1 };
        await AssertApplyFailure(() => Apply(fallback, processor, new Vector(double.NaN, double.PositiveInfinity)), float.NaN, InitialVelocityXPropertyName);
        await AssertApplyFailure(() => Apply(fallback, processor, new Vector(1, double.PositiveInfinity)), float.PositiveInfinity, InitialVelocityYPropertyName);
        await Assert.That(ReferenceEquals(original, processor.ExpansionBehavior)).IsTrue();
    }

    /// <summary>Float narrowing occurs before validation, accepting tiny negatives that round to signed zero.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FloatNarrowingPrecedesValidationAndPreservesSignedZero()
    {
        var processor = new InertiaProcessor2D();
        var translation = new InertiaTranslationBehavior { InitialVelocity = new(-0.0, -0.0), DesiredDeceleration = -double.Epsilon };
        Apply(translation, processor, default(Vector));
        await AssertFloatNegativeZero(processor.TranslationBehavior.InitialVelocityX);
        await AssertFloatNegativeZero(processor.TranslationBehavior.InitialVelocityY);
        await AssertFloatNegativeZero(processor.TranslationBehavior.DesiredDeceleration);
        translation.DesiredDisplacement = -double.Epsilon;
        Apply(translation, processor, default(Vector));
        await AssertFloatNegativeZero(processor.TranslationBehavior.DesiredDisplacement);
        var rotation = new InertiaRotationBehavior { InitialVelocity = -0.0, DesiredDeceleration = -double.Epsilon };
        Apply(rotation, processor, 0.0);
        await AssertFloatNegativeZero(processor.RotationBehavior.InitialVelocity);
        await AssertFloatNegativeZero(processor.RotationBehavior.DesiredDeceleration);
        rotation.DesiredRotation = -double.Epsilon;
        Apply(rotation, processor, 0.0);
        await AssertFloatNegativeZero(processor.RotationBehavior.DesiredRotation);
        var expansion = new InertiaExpansionBehavior
        {
            InitialVelocity = new(-0.0, -0.0),
            DesiredExpansion = new(-double.Epsilon, -double.Epsilon),
            InitialRadius = Math.BitDecrement(1.0),
        };
        Apply(expansion, processor, default(Vector));
        await AssertFloatNegativeZero(processor.ExpansionBehavior.InitialVelocityX);
        await AssertFloatNegativeZero(processor.ExpansionBehavior.InitialVelocityY);
        await AssertFloatNegativeZero(processor.ExpansionBehavior.DesiredExpansionX);
        await AssertFloatNegativeZero(processor.ExpansionBehavior.DesiredExpansionY);
        await Assert.That(processor.ExpansionBehavior.InitialRadius).IsEqualTo(1F);
        expansion.DesiredDeceleration = -double.Epsilon;
        Apply(expansion, processor, default(Vector));
        await AssertFloatNegativeZero(processor.ExpansionBehavior.DesiredDeceleration);
    }

    /// <summary>Finite doubles that overflow a float remain valid wrapper state and fail during application.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FloatOverflowIsDeferredToRealProcessorBehavior()
    {
        var processor = new InertiaProcessor2D();
        var translation = new InertiaTranslationBehavior { InitialVelocity = new(double.MaxValue, 1) };
        await AssertApplyFailure(() => Apply(translation, processor, default(Vector)), float.PositiveInfinity, InitialVelocityXPropertyName);
        translation.InitialVelocity = new(1, double.MaxValue);
        await AssertApplyFailure(() => Apply(translation, processor, default(Vector)), float.PositiveInfinity, InitialVelocityYPropertyName);
        translation.InitialVelocity = new(1, 2);
        translation.DesiredDeceleration = double.MaxValue;
        await AssertApplyFailure(() => Apply(translation, processor, default(Vector)), float.PositiveInfinity, DesiredDecelerationPropertyName);
        translation.DesiredDisplacement = double.MaxValue;
        await AssertApplyFailure(() => Apply(translation, processor, default(Vector)), float.PositiveInfinity, "DesiredDisplacement");
        var rotation = new InertiaRotationBehavior { InitialVelocity = double.MaxValue };
        await AssertApplyFailure(() => Apply(rotation, processor, 0.0), float.PositiveInfinity, InitialVelocityPropertyName);
        rotation.InitialVelocity = 1;
        rotation.DesiredDeceleration = double.MaxValue;
        await AssertApplyFailure(() => Apply(rotation, processor, 0.0), float.PositiveInfinity, DesiredDecelerationPropertyName);
        rotation.DesiredRotation = double.MaxValue;
        await AssertApplyFailure(() => Apply(rotation, processor, 0.0), float.PositiveInfinity, "DesiredRotation");
        var expansion = new InertiaExpansionBehavior { InitialVelocity = new(1, 2), InitialRadius = double.MaxValue };
        await AssertApplyFailure(() => Apply(expansion, processor, default(Vector)), float.PositiveInfinity, "InitialRadius");
        expansion.DesiredDeceleration = double.MaxValue;
        await AssertApplyFailure(() => Apply(expansion, processor, default(Vector)), float.PositiveInfinity, DesiredDecelerationPropertyName);
        expansion.DesiredExpansion = new(double.MaxValue, 1);
        await AssertApplyFailure(() => Apply(expansion, processor, default(Vector)), float.PositiveInfinity, "DesiredExpansionX");
        expansion.DesiredExpansion = new(1, double.MaxValue);
        await AssertApplyFailure(() => Apply(expansion, processor, default(Vector)), float.PositiveInfinity, "DesiredExpansionY");
    }

    /// <summary>Null processor failures occur only after the constructed behavior's parameter validation succeeds.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullProcessorFailureOccursAfterParameterValidation()
    {
        var translation = new InertiaTranslationBehavior { InitialVelocity = new(1, 2) };
        var rotation = new InertiaRotationBehavior { InitialVelocity = 3 };
        var expansion = new InertiaExpansionBehavior { InitialVelocity = new(5, 7) };
        await Assert.That(Capture(() => Apply(translation, null, default(Vector))) is NullReferenceException).IsTrue();
        await Assert.That(Capture(() => Apply(rotation, null, 0.0)) is NullReferenceException).IsTrue();
        await Assert.That(Capture(() => Apply(expansion, null, default(Vector))) is NullReferenceException).IsTrue();
        translation.InitialVelocity = new(double.NaN, 2);
        rotation.InitialVelocity = double.NaN;
        expansion.InitialVelocity = new(double.NaN, 7);
        await AssertApplyFailure(() => Apply(translation, null, default(Vector)), float.NaN, InitialVelocityXPropertyName);
        await AssertApplyFailure(() => Apply(rotation, null, 0.0), float.NaN, InitialVelocityPropertyName);
        await AssertApplyFailure(() => Apply(expansion, null, default(Vector)), float.NaN, InitialVelocityXPropertyName);
    }

    /// <summary>Angle conversion keeps multiply-then-divide semantics, including overflow and signed zero.</summary>
    /// <param name="value">The converted input.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0.0)]
    [Arguments(-0.0)]
    [Arguments(17.123456789)]
    [Arguments(-31.987654321)]
    [Arguments(double.MaxValue)]
    [Arguments(double.NaN)]
    [Arguments(double.PositiveInfinity)]
    [Arguments(double.NegativeInfinity)]
    public async Task AngleConversionsPreserveCanonicalArithmetic(double value)
    {
        var type = typeof(InertiaRotationBehavior).Assembly.GetType("System.Windows.Input.AngleUtil", throwOnError: true)!;
        var toRadians = type.GetMethod("DegreesToRadians", BindingFlags.Public | BindingFlags.Static)!;
        var toDegrees = type.GetMethod("RadiansToDegrees", BindingFlags.Public | BindingFlags.Static)!;
        var radians = (double)toRadians.Invoke(null, [value])!;
        var degrees = (double)toDegrees.Invoke(null, [value])!;
        await Assert.That(BitConverter.DoubleToInt64Bits(radians)).IsEqualTo(BitConverter.DoubleToInt64Bits(value * Math.PI / 180.0));
        await Assert.That(BitConverter.DoubleToInt64Bits(degrees)).IsEqualTo(BitConverter.DoubleToInt64Bits(value * 180.0 / Math.PI));
    }

    /// <summary>Reads whether a wrapper has explicitly assigned settings.</summary>
    /// <param name="behavior">The wrapper to inspect.</param>
    /// <returns>The internal applicability result.</returns>
    private static bool CanUse(object behavior) =>
        (bool)behavior.GetType().GetMethod("CanUseForInertia", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(behavior, null)!;

    /// <summary>Constructs a wrapper using its genuine internal implicit-velocity constructor.</summary>
    /// <typeparam name="T">The wrapper type.</typeparam>
    /// <param name="initialVelocity">The implicit initial velocity.</param>
    /// <returns>The constructed wrapper.</returns>
    [SuppressMessage(
        "Performance",
        "PSH1100",
        Justification = "Single verifies that exactly one genuine internal constructor exists before invoking it in this reflection contract probe.")]
    private static T CreateImplicit<T>(object initialVelocity)
        where T : class =>
        (T)typeof(T).GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic).Single().Invoke([initialVelocity]);

    /// <summary>Calls the wrapper's internal bridge using the real public two-dimensional processor.</summary>
    /// <typeparam name="T">The wrapper type.</typeparam>
    /// <param name="behavior">The optional wrapper.</param>
    /// <param name="processor">The optional destination processor.</param>
    /// <param name="initialVelocity">The fallback velocity.</param>
    private static void Apply<T>(T? behavior, InertiaProcessor2D? processor, object initialVelocity)
        where T : class =>
        typeof(T).GetMethod("ApplyParameters", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [behavior, processor, initialVelocity]);

    /// <summary>Checks that both vector coordinates are unset.</summary>
    /// <param name="vector">The stored vector.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertVectorNaN(Vector vector)
    {
        await Assert.That(double.IsNaN(vector.X)).IsTrue();
        await Assert.That(double.IsNaN(vector.Y)).IsTrue();
    }

    /// <summary>Checks float sign bits independently of numeric equality.</summary>
    /// <param name="value">The stored single-precision value.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertFloatNegativeZero(float value) =>
        await Assert.That(BitConverter.SingleToInt32Bits(value)).IsEqualTo(int.MinValue);

    /// <summary>Checks the canonical scalar-wrapper validation exception without inventing an actual value.</summary>
    /// <param name="operation">The setter invocation.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertSetterFailure(Action operation)
    {
        var error = Capture(operation);
        await Assert.That(error?.GetType()).IsEqualTo(typeof(ArgumentOutOfRangeException));
        var range = (ArgumentOutOfRangeException)error!;
        await Assert.That(range.ParamName).IsEqualTo(ValueParameterName);
        await Assert.That(range.ActualValue).IsNull();
        await Assert.That(range.Message).IsEqualTo(new ArgumentOutOfRangeException(ValueParameterName).Message);
    }

    /// <summary>Checks the real two-dimensional setter exception and its first failing setting.</summary>
    /// <param name="operation">The bridge invocation.</param>
    /// <param name="actualValue">The rejected float value after conversion.</param>
    /// <param name="propertyName">The first rejected setting.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertApplyFailure(Action operation, float actualValue, string propertyName)
    {
        var error = Capture(operation);
        await Assert.That(error?.GetType()).IsEqualTo(typeof(ArgumentOutOfRangeException));
        var range = (ArgumentOutOfRangeException)error!;
        await Assert.That(range.ParamName).IsEqualTo(ValueParameterName);
        await Assert.That(range.ActualValue).IsEqualTo((object)actualValue);
        await Assert.That(range.Message.Contains(propertyName, StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Captures exceptions while unwrapping reflection's invocation envelope.</summary>
    /// <param name="operation">The operation under observation.</param>
    /// <returns>The original exception, or null on success.</returns>
    private static Exception? Capture(Action operation)
    {
        try
        {
            operation();
            return null;
        }
        catch (TargetInvocationException error)
        {
            return error.InnerException;
        }
        catch (Exception error)
        {
            return error;
        }
    }
}

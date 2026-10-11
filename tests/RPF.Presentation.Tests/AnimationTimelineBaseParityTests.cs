// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks the WPF animation base contract and shared property identities.</summary>
public sealed class AnimationTimelineBaseParityTests
{
    /// <summary>The number of distinct property updates observed in each exercise.</summary>
    private const int ExpectedPropertyChanges = 2;

    /// <summary>The WPF base declares both identifiers with boolean defaults.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task IdentifiersArePublicBaseFieldsWithBooleanDefaults()
    {
        foreach (var property in new[] { AnimationTimeline.IsAdditiveProperty, AnimationTimeline.IsCumulativeProperty })
        {
            var field = typeof(AnimationTimeline).GetField($"{property.Name}Property", BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);
            await Assert.That(field).IsNotNull();
            await Assert.That(field!.IsInitOnly).IsTrue();
            await Assert.That(field.FieldType).IsEqualTo(typeof(DependencyProperty));
            await Assert.That(field.GetValue(null)).IsSameReferenceAs(property);
            await Assert.That(property.OwnerType).IsEqualTo(typeof(AnimationTimeline));
            await Assert.That(property.PropertyType).IsEqualTo(typeof(bool));
            await Assert.That((bool)property.DefaultMetadata.DefaultValue).IsFalse();
        }
    }

    /// <summary>Scalar and color animations use the base identifiers in both directions.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ScalarAnimationsUseSharedIdentifiers()
    {
        await Exercise(new ByteAnimation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        await Exercise(new ColorAnimation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        await Exercise(new DecimalAnimation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        await Exercise(new DoubleAnimation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        await Exercise(new Int16Animation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        await Exercise(new Int32Animation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        await Exercise(new Int64Animation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        await Exercise(new SingleAnimation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
    }

    /// <summary>Geometry animations use the base identifiers in both directions.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task GeometryAnimationsUseSharedIdentifiers()
    {
        await Exercise(new PointAnimation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        await Exercise(new Point3DAnimation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        await Exercise(new QuaternionAnimation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        await Exercise(new RectAnimation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        await Exercise(new Rotation3DAnimation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        await Exercise(new SizeAnimation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        await Exercise(new VectorAnimation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        await Exercise(new Vector3DAnimation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
    }

    /// <summary>Scalar key-frame animations use the shared identifiers in both directions.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ScalarKeyFrameAnimationsUseSharedIdentifiers()
    {
        await Exercise(new ByteAnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        await Exercise(new ColorAnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        await Exercise(new DecimalAnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        await Exercise(new DoubleAnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        await Exercise(new Int16AnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        await Exercise(new Int32AnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        await Exercise(new Int64AnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
    }

    /// <summary>Geometry key-frame animations use the shared identifiers in both directions.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task GeometryKeyFrameAnimationsUseSharedIdentifiers()
    {
        await Exercise(new PointAnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        await Exercise(new Point3DAnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        await Exercise(new QuaternionAnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        await Exercise(new RectAnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        await Exercise(new Rotation3DAnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        await Exercise(new SingleAnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        await Exercise(new SizeAnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
    }

    /// <summary>Vector, thickness and path animations use the shared identifiers in both directions.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task VectorThicknessAndPathAnimationsUseSharedIdentifiers()
    {
        await Exercise(new VectorAnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        await Exercise(new Vector3DAnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        await Exercise(new ThicknessAnimation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        await Exercise(new ThicknessAnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        await Exercise(new DoubleAnimationUsingPath(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        await Exercise(new PointAnimationUsingPath(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
    }

    /// <summary>The matrix path animation uses the shared additive identifier.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MatrixPathUsesSharedAdditiveIdentifier()
    {
        var animation = new MatrixAnimationUsingPath { IsAdditive = true };
        await Assert.That((bool)animation.GetValue(AnimationTimeline.IsAdditiveProperty)).IsTrue().Because("CLR setter must update shared identifier.");
        animation.SetValue(AnimationTimeline.IsAdditiveProperty, false);
        await Assert.That(animation.IsAdditive).IsFalse().Because("Shared identifier must update CLR getter.");
    }

    /// <summary>Shared identifier reads and writes are confined to the animation's owner thread.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SharedIdentifierAccessVerifiesOwnerThread()
    {
        var animation = new DoubleAnimation();
        Exception? readError = null;
        Exception? writeError = null;
        var thread = new Thread(() =>
        {
            try
            {
                _ = animation.IsAdditive;
            }
            catch (Exception error)
            {
                readError = error;
            }

            try
            {
                animation.IsAdditive = true;
            }
            catch (Exception error)
            {
                writeError = error;
            }
        });
        thread.Start();
        thread.Join();
        await Assert.That(readError).IsTypeOf<InvalidOperationException>();
        await Assert.That(writeError).IsTypeOf<InvalidOperationException>();
        await Assert.That(animation.IsAdditive).IsFalse();
    }

    /// <summary>The base virtual returns its destination even without a clock or non-null values.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task BaseValueReturnsDestinationAndAcceptsNullClock()
    {
        var animation = new ProbeAnimation();
        var destination = new object();
        var actual = animation.GetCurrentValue(new(), destination, null!);
        var nullResult = animation.GetCurrentValue(null!, null!, null!);
        var isDefault = animation.IsDestinationDefault;
        await Assert.That(actual).IsSameReferenceAs(destination);
        await Assert.That(nullResult).IsNull();
        await Assert.That(isDefault).IsFalse();
    }

    /// <summary>Both base virtuals enforce the animation's owner access.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task BaseVirtualsVerifyAnimationAccess()
    {
        var animation = new ProbeAnimation();
        Exception? valueError = null;
        Exception? propertyError = null;
        var thread = new Thread(() =>
        {
            try
            {
                _ = animation.GetCurrentValue(null!, null!, null!);
            }
            catch (Exception error)
            {
                valueError = error;
            }

            try
            {
                _ = animation.IsDestinationDefault;
            }
            catch (Exception error)
            {
                propertyError = error;
            }
        });
        thread.Start();
        thread.Join();
        await Assert.That(valueError).IsTypeOf<InvalidOperationException>();
        await Assert.That(propertyError).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>The base implementation does not access the supplied clock.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task BaseValueDoesNotVerifyForeignClock()
    {
        AnimationClock? foreignClock = null;
        Exception? creationError = null;
        var thread = new Thread(() =>
        {
            try
            {
                foreignClock = new ProbeAnimation().CreateClock();
            }
            catch (Exception error)
            {
                creationError = error;
            }
        });
        thread.Start();
        thread.Join();
        var destination = new object();
        var result = new ProbeAnimation().GetCurrentValue(null!, destination, foreignClock!);
        await Assert.That(creationError).IsNull();
        await Assert.That(foreignClock).IsNotNull();
        await Assert.That(result).IsSameReferenceAs(destination);
    }

    /// <summary>Checks a concrete animation's CLR accessors and shared dependency values.</summary>
    /// <typeparam name="T">The animation type.</typeparam>
    /// <param name="animation">The animation.</param>
    /// <param name="setAdditive">The additive setter.</param>
    /// <param name="getAdditive">The additive getter.</param>
    /// <param name="setCumulative">The cumulative setter.</param>
    /// <param name="getCumulative">The cumulative getter.</param>
    /// <returns>The assertions.</returns>
    private static async Task Exercise<T>(T animation, Action<T, bool> setAdditive, Func<T, bool> getAdditive, Action<T, bool> setCumulative, Func<T, bool> getCumulative)
        where T : AnimationTimeline
    {
        var changed = 0;
        animation.Changed += (_, _) => changed++;
        setAdditive(animation, true);
        setCumulative(animation, true);
        await Assert.That((bool)animation.GetValue(AnimationTimeline.IsAdditiveProperty)).IsTrue().Because("CLR additive setter must update shared identifier.");
        await Assert.That((bool)animation.GetValue(AnimationTimeline.IsCumulativeProperty)).IsTrue().Because("CLR cumulative setter must update shared identifier.");
        await Assert.That(changed).IsEqualTo(ExpectedPropertyChanges).Because("Each effective property change must notify observers.");
        var clone = (T)animation.Clone();
        await Assert.That(getAdditive(clone) && getCumulative(clone)).IsTrue().Because("Clones must retain the shared property values.");
        animation.SetValue(AnimationTimeline.IsAdditiveProperty, false);
        animation.SetValue(AnimationTimeline.IsCumulativeProperty, false);
        await Assert.That(getAdditive(animation)).IsFalse().Because("Shared additive identifier must update CLR getter.");
        await Assert.That(getCumulative(animation)).IsFalse().Because("Shared cumulative identifier must update CLR getter.");
    }

    /// <summary>Uses the unmodified WPF base virtual implementations.</summary>
    private sealed class ProbeAnimation : AnimationTimeline
    {
        /// <inheritdoc/>
        public override Type TargetPropertyType => typeof(object);

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new ProbeAnimation();
    }
}

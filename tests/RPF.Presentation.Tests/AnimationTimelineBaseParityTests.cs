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
    [Test]
    public void ScalarAnimationsUseSharedIdentifiers()
    {
        Exercise(new ByteAnimation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        Exercise(new ColorAnimation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        Exercise(new DecimalAnimation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        Exercise(new DoubleAnimation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        Exercise(new Int16Animation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        Exercise(new Int32Animation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        Exercise(new Int64Animation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        Exercise(new SingleAnimation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
    }

    /// <summary>Geometry animations use the base identifiers in both directions.</summary>
    [Test]
    public void GeometryAnimationsUseSharedIdentifiers()
    {
        Exercise(new PointAnimation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        Exercise(new Point3DAnimation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        Exercise(new QuaternionAnimation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        Exercise(new RectAnimation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        Exercise(new Rotation3DAnimation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        Exercise(new SizeAnimation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        Exercise(new VectorAnimation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        Exercise(new Vector3DAnimation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
    }

    /// <summary>Checks additional key-frame and path animations use the shared identifiers.</summary>
    [Test]
    public void AdditionalAnimationsUseSharedIdentifiers1()
    {
        Exercise(new ByteAnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        Exercise(new ColorAnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        Exercise(new DecimalAnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        Exercise(new DoubleAnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        Exercise(new Int16AnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        Exercise(new Int32AnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        Exercise(new Int64AnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
    }

    /// <summary>Checks additional key-frame and path animations use the shared identifiers.</summary>
    [Test]
    public void AdditionalAnimationsUseSharedIdentifiers2()
    {
        Exercise(new PointAnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        Exercise(new Point3DAnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        Exercise(new QuaternionAnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        Exercise(new RectAnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        Exercise(new Rotation3DAnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        Exercise(new SingleAnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        Exercise(new SizeAnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
    }

    /// <summary>Checks additional key-frame and path animations use the shared identifiers.</summary>
    [Test]
    public void AdditionalAnimationsUseSharedIdentifiers3()
    {
        Exercise(new VectorAnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        Exercise(new Vector3DAnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        Exercise(new ThicknessAnimation(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        Exercise(new ThicknessAnimationUsingKeyFrames(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        Exercise(new DoubleAnimationUsingPath(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
        Exercise(new PointAnimationUsingPath(), static (a, x) => a.IsAdditive = x, static a => a.IsAdditive, static (a, x) => a.IsCumulative = x, static a => a.IsCumulative);
    }

    /// <summary>The matrix path animation uses the shared additive identifier.</summary>
    [Test]
    public void MatrixPathUsesSharedAdditiveIdentifier()
    {
        var animation = new MatrixAnimationUsingPath { IsAdditive = true };
        Check((bool)animation.GetValue(AnimationTimeline.IsAdditiveProperty), "CLR setter must update shared identifier.");
        animation.SetValue(AnimationTimeline.IsAdditiveProperty, false);
        Check(!animation.IsAdditive, "Shared identifier must update CLR getter.");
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
    private static void Exercise<T>(T animation, Action<T, bool> setAdditive, Func<T, bool> getAdditive, Action<T, bool> setCumulative, Func<T, bool> getCumulative)
        where T : AnimationTimeline
    {
        var changed = 0;
        animation.Changed += (_, _) => changed++;
        setAdditive(animation, true);
        setCumulative(animation, true);
        Check((bool)animation.GetValue(AnimationTimeline.IsAdditiveProperty), "CLR additive setter must update shared identifier.");
        Check((bool)animation.GetValue(AnimationTimeline.IsCumulativeProperty), "CLR cumulative setter must update shared identifier.");
        Check(changed == ExpectedPropertyChanges, "Each effective property change must notify observers.");
        var clone = (T)animation.Clone();
        Check(getAdditive(clone) && getCumulative(clone), "Clones must retain the shared property values.");
        animation.SetValue(AnimationTimeline.IsAdditiveProperty, false);
        animation.SetValue(AnimationTimeline.IsCumulativeProperty, false);
        Check(!getAdditive(animation), "Shared additive identifier must update CLR getter.");
        Check(!getCumulative(animation), "Shared cumulative identifier must update CLR getter.");
    }

    /// <summary>Throws when a shared identity assertion fails.</summary>
    /// <param name="condition">The condition.</param>
    /// <param name="message">The failure explanation.</param>
    private static void Check(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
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

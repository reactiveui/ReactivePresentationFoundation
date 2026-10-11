// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks that actual binding transfers retain animation and metadata composition.</summary>
public sealed partial class CurrentValueAnimation296Tests
{
    /// <summary>The independent incoming source value.</summary>
    private const double Transferred = 0.7;

    /// <summary>New raw expressions complete under animation without inventing a current assignment.</summary>
    /// <param name="distinct">Whether metadata constrains the animated value.</param>
    /// <param name="transfer">Whether the converter returns the source value.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task InitialBindingRetainsAnimationComposition(bool distinct, bool transfer)
    {
        var offset = distinct ? CoercionOffset : Zero;
        var target = new CoercionTarget(offset);
        target.SetValue(CoercionTarget.ValueProperty, Raw);
        _ = AttachConstantAnimation(target, CoercionTarget.ValueProperty);
        var source = new AnimationBindingSource(target);
        var expression = BindingOperations.SetBinding(target, CoercionTarget.ValueProperty, new Binding(nameof(AnimationBindingSource.Value))
        {
            Source = source,
            Mode = BindingMode.OneTime,
            Converter = new AnimationTransferConverter(transfer),
        });
        var value = target.GetValue(CoercionTarget.ValueProperty);
        var baseValue = target.GetAnimationBaseValue(CoercionTarget.ValueProperty);
        var local = target.ReadLocalValue(CoercionTarget.ValueProperty);
        var reads = source.Reads;
        var readingValue = source.ReadingValue;
        var readingBase = source.ReadingBase;
        target.Coercions = 0;
        target.CoerceValue(CoercionTarget.ValueProperty);
        var refreshed = target.GetValue(CoercionTarget.ValueProperty);
        var refreshedBase = target.GetAnimationBaseValue(CoercionTarget.ValueProperty);
        var calls = target.Coercions;
        var input = target.LastInput;
        target.ApplyAnimationClock(CoercionTarget.ValueProperty, null);
        BindingOperations.ClearBinding(target, CoercionTarget.ValueProperty);

        var uncoercedBase = transfer ? Transferred : Zero;
        var expectedBase = distinct ? Animated + offset : uncoercedBase;
        await Assert.That(value).IsEqualTo(Animated + offset);
        await Assert.That(baseValue).IsEqualTo(expectedBase);
        await Assert.That(local).IsSameReferenceAs(expression);
        await Assert.That(reads).IsEqualTo(1);
        await Assert.That(readingValue).IsEqualTo(Zero);
        await Assert.That(readingBase).IsEqualTo(Zero);
        await Assert.That(refreshed).IsEqualTo(Animated + offset);
        await Assert.That(refreshedBase).IsEqualTo(expectedBase);
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(input).IsEqualTo(Animated);
    }

    /// <summary>Supplies one actual public source getter.</summary>
    /// <param name="target">The target observed during actual source transfer.</param>
    private sealed class AnimationBindingSource(CoercionTarget target)
    {
        /// <summary>Gets the independent scalar source value.</summary>
        public double Value
        {
            get
            {
                Reads++;
                ReadingValue = (double)target.GetValue(CoercionTarget.ValueProperty)!;
                ReadingBase = (double)target.GetAnimationBaseValue(CoercionTarget.ValueProperty)!;
                return Transferred;
            }
        }

        /// <summary>Gets the actual source reads.</summary>
        internal int Reads { get; private set; }

        /// <summary>Gets the effective value observed from the source getter.</summary>
        internal double ReadingValue { get; private set; }

        /// <summary>Gets the animation base observed from the source getter.</summary>
        internal double ReadingBase { get; private set; }
    }

    /// <summary>Exercises actual source transfer versus the public DoNothing token.</summary>
    /// <param name="transfer">Whether to transfer the actual value.</param>
    private sealed class AnimationTransferConverter(bool transfer) : IValueConverter
    {
        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) => transfer ? value : Binding.DoNothing;

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) => throw new NotSupportedException();
    }
}

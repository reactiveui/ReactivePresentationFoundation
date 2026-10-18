// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Proposed, uncompiled focused probes of both Control initializer validators.</summary>
public sealed class AddedOwnerInitializerProbeTests
{
    /// <summary>Validates accepted enum values and rejected types without changing the last accepted value.</summary>
    /// <param name="horizontal">Whether to probe the horizontal alignment identity.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task AlignmentValidationPreservesAcceptedValues(bool horizontal)
    {
        const int undefinedAlignment = 4;
        var property = horizontal ? Control.HorizontalContentAlignmentProperty : Control.VerticalContentAlignmentProperty;
        var control = new Control();
        object expectedDefault = horizontal ? (object)HorizontalAlignment.Left : VerticalAlignment.Top;
        object[] validValues = horizontal
            ? [HorizontalAlignment.Left, HorizontalAlignment.Center, HorizontalAlignment.Right, HorizontalAlignment.Stretch]
            : [VerticalAlignment.Top, VerticalAlignment.Center, VerticalAlignment.Bottom, VerticalAlignment.Stretch];
        object?[] invalidValues = horizontal
            ? [null, "Left", 0, VerticalAlignment.Top, (HorizontalAlignment)(-1), (HorizontalAlignment)undefinedAlignment]
            : [null, "Top", 0, HorizontalAlignment.Left, (VerticalAlignment)(-1), (VerticalAlignment)undefinedAlignment];

        await Assert.That(control.GetValue(property)).IsEqualTo(expectedDefault);
        await Assert.That(control.ReadLocalValue(property)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        foreach (var value in validValues)
        {
            await Assert.That(property.ValidateValueCallback(value)).IsTrue();
            control.SetValue(property, value);
            await Assert.That(control.GetValue(property)).IsEqualTo(value);
            await Assert.That(control.ReadLocalValue(property)).IsEqualTo(value);
        }

        var retained = validValues[^1];
        foreach (var value in invalidValues)
        {
            await Assert.That(property.ValidateValueCallback(value!)).IsFalse();
            await Assert.That(() => control.SetValue(property, value!)).Throws<ArgumentException>();
            await Assert.That(control.GetValue(property)).IsEqualTo(retained);
            await Assert.That(control.ReadLocalValue(property)).IsEqualTo(retained);
        }

        control.ClearValue(property);
        await Assert.That(control.GetValue(property)).IsEqualTo(expectedDefault);
        await Assert.That(control.ReadLocalValue(property)).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }
}

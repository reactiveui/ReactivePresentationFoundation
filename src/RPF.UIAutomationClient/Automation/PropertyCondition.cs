// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/PropertyCondition.cs.
using System.Globalization;
using MS.Internal.Automation;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents a condition that tests one property of an element for a value.</summary>
public class PropertyCondition : Condition
{
    /// <summary>Initializes a new instance of the <see cref="PropertyCondition"/> class.</summary>
    /// <param name="property">The property to test.</param>
    /// <param name="value">The value it must have.</param>
    public PropertyCondition(AutomationProperty property, object value)
        : this(property, value, PropertyConditionFlags.None)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PropertyCondition"/> class.</summary>
    /// <param name="property">The property to test.</param>
    /// <param name="value">The value it must have.</param>
    /// <param name="flags">How to compare.</param>
    public PropertyCondition(AutomationProperty property, object value, PropertyConditionFlags flags)
    {
        ArgumentNullException.ThrowIfNull(property);
        if (!Schema.TryGetProperty(property, out var info))
        {
            throw new ArgumentException("The property is not supported by the automation client.", nameof(property));
        }

        var expected = info.Type;
        if (!ReferenceEquals(value, AutomationElement.NotSupported)
            && ((value is null && expected.IsValueType) || (value is not null && !expected.IsAssignableFrom(value.GetType()))))
        {
            throw new ArgumentException($"The value of {property.ProgrammaticName} must be of type {expected.Name}.", nameof(value));
        }

        if ((flags & PropertyConditionFlags.IgnoreCase) != 0 && value is not string)
        {
            throw new ArgumentException("IgnoreCase requires a string value.", nameof(flags));
        }

        Property = property;
        Value = ToConditionValue(value);
        Flags = flags;
    }

    /// <summary>Gets how the value is compared.</summary>
    public PropertyConditionFlags Flags { get; }

    /// <summary>Gets the property that is tested.</summary>
    public AutomationProperty Property { get; }

    /// <summary>Gets the value the property must have; a control type, a rectangle, a point, a culture and an element are held as their identifier or numbers.</summary>
    public object Value { get; }

    /// <inheritdoc/>
    internal override bool Matches(AutomationElement element)
    {
        if (ReferenceEquals(Value, AutomationElement.NotSupported))
        {
            return element.ReadLive(Property) is null;
        }

        var actual = ToConditionValue(element.GetCurrentPropertyValue(Property));
        return AreEqual(actual, Value);
    }

    /// <summary>Converts a property value to the form a condition holds and compares.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The converted value.</returns>
    private static object ToConditionValue(object value) => value switch
    {
        AutomationElement element => element.GetRuntimeId(),
        ControlType controlType => controlType.Id,
        Rect rect => new double[] { rect.Left, rect.Top, rect.Width, rect.Height },
        Point point => new double[] { point.X, point.Y },
        CultureInfo culture => culture.LCID,
        _ => value,
    };

    /// <summary>Compares an actual value with the value of the condition.</summary>
    /// <param name="actual">The actual value.</param>
    /// <param name="expected">The expected value.</param>
    /// <returns>True when they are equal.</returns>
    private bool AreEqual(object actual, object expected) => (actual, expected) switch
    {
        (string text, string expectedText) => string.Equals(text, expectedText, (Flags & PropertyConditionFlags.IgnoreCase) != 0 ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal),
        (int[] ids, int[] expectedIds) => ids.AsSpan().SequenceEqual(expectedIds),
        (double[] numbers, double[] expectedNumbers) => numbers.AsSpan().SequenceEqual(expectedNumbers),
        _ => Equals(actual, expected),
    };
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the range value pattern.</summary>
public class RangeValuePattern : BasePattern
{
    /// <summary>The is read only property value.</summary>
    public static readonly AutomationProperty IsReadOnlyProperty;

    /// <summary>The large change property value.</summary>
    public static readonly AutomationProperty LargeChangeProperty;

    /// <summary>The maximum property value.</summary>
    public static readonly AutomationProperty MaximumProperty;

    /// <summary>The minimum property value.</summary>
    public static readonly AutomationProperty MinimumProperty;

    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern;

    /// <summary>The small change property value.</summary>
    public static readonly AutomationProperty SmallChangeProperty;

    /// <summary>The value property value.</summary>
    public static readonly AutomationProperty ValueProperty;

    /// <summary>Gets the cached.</summary>
    public RangeValuePatternInformation Cached { get; }

    /// <summary>Gets the current.</summary>
    public RangeValuePatternInformation Current { get; }

    /// <summary>Sets the value.</summary>
    /// <param name="value">The value.</param>
    public void SetValue(double value) => throw new NotSupportedException("RangeValuePattern.SetValue is not implemented by RPF yet.");

    /// <summary>Represents the range value pattern information.</summary>
    [SuppressMessage("Performance", "PSH1005", Justification = "WPF declares this structure without equality members.")]
    public readonly struct RangeValuePatternInformation
    {
        /// <summary>Gets a value indicating whether is read only applies.</summary>
        public bool IsReadOnly { get; }

        /// <summary>Gets the large change.</summary>
        public double LargeChange { get; }

        /// <summary>Gets the maximum.</summary>
        public double Maximum { get; }

        /// <summary>Gets the minimum.</summary>
        public double Minimum { get; }

        /// <summary>Gets the small change.</summary>
        public double SmallChange { get; }

        /// <summary>Gets the value.</summary>
        public double Value { get; }
    }
}

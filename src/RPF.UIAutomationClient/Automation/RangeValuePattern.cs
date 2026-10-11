// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/RangeValuePattern.cs.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the range value pattern.</summary>
public class RangeValuePattern : BasePattern
{
    /// <summary>The is read only property value.</summary>
    public static readonly AutomationProperty IsReadOnlyProperty = RangeValuePatternIdentifiers.IsReadOnlyProperty;

    /// <summary>The large change property value.</summary>
    public static readonly AutomationProperty LargeChangeProperty = RangeValuePatternIdentifiers.LargeChangeProperty;

    /// <summary>The maximum property value.</summary>
    public static readonly AutomationProperty MaximumProperty = RangeValuePatternIdentifiers.MaximumProperty;

    /// <summary>The minimum property value.</summary>
    public static readonly AutomationProperty MinimumProperty = RangeValuePatternIdentifiers.MinimumProperty;

    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern = RangeValuePatternIdentifiers.Pattern;

    /// <summary>The small change property value.</summary>
    public static readonly AutomationProperty SmallChangeProperty = RangeValuePatternIdentifiers.SmallChangeProperty;

    /// <summary>The value property value.</summary>
    public static readonly AutomationProperty ValueProperty = RangeValuePatternIdentifiers.ValueProperty;

    /// <summary>The provider that does the work.</summary>
    private readonly IRangeValueProvider _provider;

    /// <summary>Initializes a new instance of the <see cref="RangeValuePattern"/> class.</summary>
    /// <param name="element">The element.</param>
    /// <param name="provider">The provider.</param>
    /// <param name="cached">Whether the pattern reads from the cache.</param>
    internal RangeValuePattern(AutomationElement element, IRangeValueProvider provider, bool cached)
        : base(element, cached) => _provider = provider;

    /// <summary>Gets the information the cache request stored.</summary>
    public RangeValuePatternInformation Cached
    {
        get
        {
            RequireCached();
            return new(Element, true);
        }
    }

    /// <summary>Gets the information the provider reports now.</summary>
    public RangeValuePatternInformation Current
    {
        get
        {
            RequireCurrent();
            return new(Element, false);
        }
    }

    /// <summary>Sets the value of the element.</summary>
    /// <param name="value">The value.</param>
    public void SetValue(double value)
    {
        RequireCurrent();
        _provider.SetValue(value);
    }

    /// <summary>The properties of the range value pattern.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1005", Justification = "WPF declares this structure without equality members.")]
    public readonly struct RangeValuePatternInformation
    {
        /// <summary>The element.</summary>
        private readonly AutomationElement _element;

        /// <summary>Whether to read from the cache.</summary>
        private readonly bool _cached;

        /// <summary>Initializes a new instance of the <see cref="RangeValuePatternInformation"/> struct.</summary>
        /// <param name="element">The element.</param>
        /// <param name="cached">Whether to read from the cache.</param>
        internal RangeValuePatternInformation(AutomationElement element, bool cached)
        {
            _element = element;
            _cached = cached;
        }

        /// <summary>Gets a value indicating whether the value cannot be changed.</summary>
        public bool IsReadOnly => (bool)_element.GetPatternValue(IsReadOnlyProperty, _cached);

        /// <summary>Gets the amount the value changes by a large step.</summary>
        public double LargeChange => (double)_element.GetPatternValue(LargeChangeProperty, _cached);

        /// <summary>Gets the largest value.</summary>
        public double Maximum => (double)_element.GetPatternValue(MaximumProperty, _cached);

        /// <summary>Gets the smallest value.</summary>
        public double Minimum => (double)_element.GetPatternValue(MinimumProperty, _cached);

        /// <summary>Gets the amount the value changes by a small step.</summary>
        public double SmallChange => (double)_element.GetPatternValue(SmallChangeProperty, _cached);

        /// <summary>Gets the value.</summary>
        public double Value => (double)_element.GetPatternValue(ValueProperty, _cached);
    }
}

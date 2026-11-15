// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/ValuePattern.cs.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the value pattern.</summary>
public class ValuePattern : BasePattern
{
    /// <summary>The is read only property value.</summary>
    public static readonly AutomationProperty IsReadOnlyProperty = ValuePatternIdentifiers.IsReadOnlyProperty;

    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern = ValuePatternIdentifiers.Pattern;

    /// <summary>The value property value.</summary>
    public static readonly AutomationProperty ValueProperty = ValuePatternIdentifiers.ValueProperty;

    /// <summary>The provider that does the work.</summary>
    private readonly IValueProvider _provider;

    /// <summary>Initializes a new instance of the <see cref="ValuePattern"/> class.</summary>
    /// <param name="element">The element.</param>
    /// <param name="provider">The provider.</param>
    /// <param name="cached">Whether the pattern reads from the cache.</param>
    internal ValuePattern(AutomationElement element, IValueProvider provider, bool cached)
        : base(element, cached) => _provider = provider;

    /// <summary>Gets the information the cache request stored.</summary>
    public ValuePatternInformation Cached
    {
        get
        {
            RequireCached();
            return new(Element, true);
        }
    }

    /// <summary>Gets the information the provider reports now.</summary>
    public ValuePatternInformation Current
    {
        get
        {
            RequireCurrent();
            return new(Element, false);
        }
    }

    /// <summary>Sets the value of the element.</summary>
    /// <param name="value">The value.</param>
    public void SetValue(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        RequireCurrent();
        _provider.SetValue(value);
    }

    /// <summary>The properties of the value pattern.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1005", Justification = "WPF declares this structure without equality members.")]
    public readonly struct ValuePatternInformation
    {
        /// <summary>The element.</summary>
        private readonly AutomationElement _element;

        /// <summary>Whether to read from the cache.</summary>
        private readonly bool _cached;

        /// <summary>Initializes a new instance of the <see cref="ValuePatternInformation"/> struct.</summary>
        /// <param name="element">The element.</param>
        /// <param name="cached">Whether to read from the cache.</param>
        internal ValuePatternInformation(AutomationElement element, bool cached)
        {
            _element = element;
            _cached = cached;
        }

        /// <summary>Gets a value indicating whether the value cannot be changed.</summary>
        public bool IsReadOnly => (bool)_element.GetPatternValue(IsReadOnlyProperty, _cached);

        /// <summary>Gets the value.</summary>
        public string Value => (string)_element.GetPatternValue(ValueProperty, _cached);
    }
}

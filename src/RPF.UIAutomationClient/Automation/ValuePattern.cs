// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the value pattern.</summary>
public class ValuePattern : BasePattern
{
    /// <summary>The is read only property value.</summary>
    public static readonly AutomationProperty IsReadOnlyProperty;

    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern;

    /// <summary>The value property value.</summary>
    public static readonly AutomationProperty ValueProperty;

    /// <summary>Gets the cached.</summary>
    public ValuePatternInformation Cached { get; }

    /// <summary>Gets the current.</summary>
    public ValuePatternInformation Current { get; }

    /// <summary>Sets the value.</summary>
    /// <param name="value">The value.</param>
    public void SetValue(string value) => throw new NotSupportedException("ValuePattern.SetValue is not implemented by RPF yet.");

    /// <summary>Represents the value pattern information.</summary>
    [SuppressMessage("Performance", "PSH1005", Justification = "WPF declares this structure without equality members.")]
    public readonly struct ValuePatternInformation
    {
        /// <summary>Gets a value indicating whether is read only applies.</summary>
        public bool IsReadOnly { get; }

        /// <summary>Gets the value.</summary>
        public string Value { get; }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/MS/Internal/Automation/AutomationPatternInfo.cs.
using System.Windows.Automation;

namespace MS.Internal.Automation;

/// <summary>Describes one control pattern: the properties it caches and the property that tells whether an element supports it.</summary>
internal sealed class PatternInfo
{
    /// <summary>Initializes a new instance of the <see cref="PatternInfo"/> class.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <param name="availableProperty">The property that tells whether an element supports the pattern.</param>
    /// <param name="properties">The properties of the pattern.</param>
    internal PatternInfo(AutomationPattern pattern, AutomationProperty availableProperty, AutomationProperty[] properties)
    {
        Pattern = pattern;
        AvailableProperty = availableProperty;
        Properties = properties;
    }

    /// <summary>Gets the pattern.</summary>
    internal AutomationPattern Pattern { get; }

    /// <summary>Gets the property that tells whether an element supports the pattern.</summary>
    internal AutomationProperty AvailableProperty { get; }

    /// <summary>Gets the properties of the pattern.</summary>
    internal AutomationProperty[] Properties { get; }
}

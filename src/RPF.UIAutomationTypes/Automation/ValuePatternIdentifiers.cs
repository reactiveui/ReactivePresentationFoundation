// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Provides the identifiers of the value control pattern.</summary>
public static class ValuePatternIdentifiers
{
    /// <summary>Identifies the value control pattern.</summary>
    public static readonly AutomationPattern Pattern = new(10_002, "ValuePatternIdentifiers.Pattern");

    /// <summary>Identifies the is read only property.</summary>
    public static readonly AutomationProperty IsReadOnlyProperty = new(30_046, "ValuePatternIdentifiers.IsReadOnlyProperty");

    /// <summary>Identifies the value property.</summary>
    public static readonly AutomationProperty ValueProperty = new(30_045, "ValuePatternIdentifiers.ValueProperty");
}

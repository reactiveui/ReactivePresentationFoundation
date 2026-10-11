// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Provides the identifiers of the range value control pattern.</summary>
public static class RangeValuePatternIdentifiers
{
    /// <summary>Identifies the range value control pattern.</summary>
    public static readonly AutomationPattern Pattern = new(10_003, "RangeValuePatternIdentifiers.Pattern");

    /// <summary>Identifies the is read only property.</summary>
    public static readonly AutomationProperty IsReadOnlyProperty = new(30_048, "RangeValuePatternIdentifiers.IsReadOnlyProperty");

    /// <summary>Identifies the large change property.</summary>
    public static readonly AutomationProperty LargeChangeProperty = new(30_051, "RangeValuePatternIdentifiers.LargeChangeProperty");

    /// <summary>Identifies the maximum property.</summary>
    public static readonly AutomationProperty MaximumProperty = new(30_050, "RangeValuePatternIdentifiers.MaximumProperty");

    /// <summary>Identifies the minimum property.</summary>
    public static readonly AutomationProperty MinimumProperty = new(30_049, "RangeValuePatternIdentifiers.MinimumProperty");

    /// <summary>Identifies the small change property.</summary>
    public static readonly AutomationProperty SmallChangeProperty = new(30_052, "RangeValuePatternIdentifiers.SmallChangeProperty");

    /// <summary>Identifies the value property.</summary>
    public static readonly AutomationProperty ValueProperty = new(30_047, "RangeValuePatternIdentifiers.ValueProperty");
}

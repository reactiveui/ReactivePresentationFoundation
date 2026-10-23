// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Provides the property identifiers of the RangeValue control pattern.</summary>
public static class RangeValuePatternIdentifiers
{
    /// <summary>Identifies the value property.</summary>
    public static readonly AutomationProperty ValueProperty = new(30_047, nameof(ValueProperty));

    /// <summary>Identifies the read-only property.</summary>
    public static readonly AutomationProperty IsReadOnlyProperty = new(30_048, nameof(IsReadOnlyProperty));

    /// <summary>Identifies the maximum property.</summary>
    public static readonly AutomationProperty MaximumProperty = new(30_049, nameof(MaximumProperty));

    /// <summary>Identifies the minimum property.</summary>
    public static readonly AutomationProperty MinimumProperty = new(30_050, nameof(MinimumProperty));

    /// <summary>Identifies the large change property.</summary>
    public static readonly AutomationProperty LargeChangeProperty = new(30_051, nameof(LargeChangeProperty));

    /// <summary>Identifies the small change property.</summary>
    public static readonly AutomationProperty SmallChangeProperty = new(30_052, nameof(SmallChangeProperty));
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Provides the identifiers of the multiple view control pattern.</summary>
public static class MultipleViewPatternIdentifiers
{
    /// <summary>Identifies the multiple view control pattern.</summary>
    public static readonly AutomationPattern Pattern = new(10_008, "MultipleViewPatternIdentifiers.Pattern");

    /// <summary>Identifies the current view property.</summary>
    public static readonly AutomationProperty CurrentViewProperty = new(30_071, "MultipleViewPatternIdentifiers.CurrentViewProperty");

    /// <summary>Identifies the supported views property.</summary>
    public static readonly AutomationProperty SupportedViewsProperty = new(30_072, "MultipleViewPatternIdentifiers.SupportedViewsProperty");
}

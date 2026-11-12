// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Provides the identifiers of the dock control pattern.</summary>
public static class DockPatternIdentifiers
{
    /// <summary>Identifies the dock control pattern.</summary>
    public static readonly AutomationPattern Pattern = new(10_011, "DockPatternIdentifiers.Pattern");

    /// <summary>Identifies the dock position property.</summary>
    public static readonly AutomationProperty DockPositionProperty = new(30_069, "DockPatternIdentifiers.DockPositionProperty");
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Provides the identifiers of the toggle control pattern.</summary>
public static class TogglePatternIdentifiers
{
    /// <summary>Identifies the toggle control pattern.</summary>
    public static readonly AutomationPattern Pattern = new(10_015, "TogglePatternIdentifiers.Pattern");

    /// <summary>Identifies the toggle state property.</summary>
    public static readonly AutomationProperty ToggleStateProperty = new(30_086, "TogglePatternIdentifiers.ToggleStateProperty");
}

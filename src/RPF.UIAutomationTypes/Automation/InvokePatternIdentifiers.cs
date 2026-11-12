// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Provides the identifiers of the invoke control pattern.</summary>
public static class InvokePatternIdentifiers
{
    /// <summary>Identifies the invoked event.</summary>
    public static readonly AutomationEvent InvokedEvent = new(20_009, "InvokePatternIdentifiers.InvokedEvent");

    /// <summary>Identifies the invoke control pattern.</summary>
    public static readonly AutomationPattern Pattern = new(10_000, "InvokePatternIdentifiers.Pattern");
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Provides the identifiers of the window control pattern.</summary>
public static class WindowPatternIdentifiers
{
    /// <summary>Identifies the window closed event.</summary>
    public static readonly AutomationEvent WindowClosedEvent = new(20_017, "WindowPatternIdentifiers.WindowClosedEvent");

    /// <summary>Identifies the window opened event.</summary>
    public static readonly AutomationEvent WindowOpenedEvent = new(20_016, "WindowPatternIdentifiers.WindowOpenedEvent");

    /// <summary>Identifies the window control pattern.</summary>
    public static readonly AutomationPattern Pattern = new(10_009, "WindowPatternIdentifiers.Pattern");

    /// <summary>Identifies the can maximize property.</summary>
    public static readonly AutomationProperty CanMaximizeProperty = new(30_073, "WindowPatternIdentifiers.CanMaximizeProperty");

    /// <summary>Identifies the can minimize property.</summary>
    public static readonly AutomationProperty CanMinimizeProperty = new(30_074, "WindowPatternIdentifiers.CanMinimizeProperty");

    /// <summary>Identifies the is modal property.</summary>
    public static readonly AutomationProperty IsModalProperty = new(30_077, "WindowPatternIdentifiers.IsModalProperty");

    /// <summary>Identifies the is topmost property.</summary>
    public static readonly AutomationProperty IsTopmostProperty = new(30_078, "WindowPatternIdentifiers.IsTopmostProperty");

    /// <summary>Identifies the window interaction state property.</summary>
    public static readonly AutomationProperty WindowInteractionStateProperty = new(30_076, "WindowPatternIdentifiers.WindowInteractionStateProperty");

    /// <summary>Identifies the window visual state property.</summary>
    public static readonly AutomationProperty WindowVisualStateProperty = new(30_075, "WindowPatternIdentifiers.WindowVisualStateProperty");
}

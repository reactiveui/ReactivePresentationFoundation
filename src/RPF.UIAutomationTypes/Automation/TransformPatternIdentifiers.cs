// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Provides the identifiers of the transform control pattern.</summary>
public static class TransformPatternIdentifiers
{
    /// <summary>Identifies the transform control pattern.</summary>
    public static readonly AutomationPattern Pattern = new(10_016, "TransformPatternIdentifiers.Pattern");

    /// <summary>Identifies the can move property.</summary>
    public static readonly AutomationProperty CanMoveProperty = new(30_087, "TransformPatternIdentifiers.CanMoveProperty");

    /// <summary>Identifies the can resize property.</summary>
    public static readonly AutomationProperty CanResizeProperty = new(30_088, "TransformPatternIdentifiers.CanResizeProperty");

    /// <summary>Identifies the can rotate property.</summary>
    public static readonly AutomationProperty CanRotateProperty = new(30_089, "TransformPatternIdentifiers.CanRotateProperty");
}

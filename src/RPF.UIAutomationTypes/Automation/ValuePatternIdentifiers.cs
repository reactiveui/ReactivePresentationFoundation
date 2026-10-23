// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Provides the property identifiers of the Value control pattern.</summary>
public static class ValuePatternIdentifiers
{
    /// <summary>Identifies the value property.</summary>
    public static readonly AutomationProperty ValueProperty = new(30_045, nameof(ValueProperty));

    /// <summary>Identifies the read-only property.</summary>
    public static readonly AutomationProperty IsReadOnlyProperty = new(30_046, nameof(IsReadOnlyProperty));
}

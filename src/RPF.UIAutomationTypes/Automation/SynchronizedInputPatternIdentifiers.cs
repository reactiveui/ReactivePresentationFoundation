// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Provides the identifiers of the synchronized input control pattern.</summary>
public static class SynchronizedInputPatternIdentifiers
{
    /// <summary>Identifies the input discarded event.</summary>
    public static readonly AutomationEvent InputDiscardedEvent = new(20_022, "SynchronizedInputPatternIdentifiers.InputDiscardedEvent");

    /// <summary>Identifies the input reached other element event.</summary>
    public static readonly AutomationEvent InputReachedOtherElementEvent = new(20_021, "SynchronizedInputPatternIdentifiers.InputReachedOtherElementEvent");

    /// <summary>Identifies the input reached target event.</summary>
    public static readonly AutomationEvent InputReachedTargetEvent = new(20_020, "SynchronizedInputPatternIdentifiers.InputReachedTargetEvent");

    /// <summary>Identifies the synchronized input control pattern.</summary>
    public static readonly AutomationPattern Pattern = new(10_021, "SynchronizedInputPatternIdentifiers.Pattern");
}

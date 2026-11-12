// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the synchronized input pattern.</summary>
public class SynchronizedInputPattern : BasePattern
{
    /// <summary>The input discarded event value.</summary>
    public static readonly AutomationEvent InputDiscardedEvent;

    /// <summary>The input reached other element event value.</summary>
    public static readonly AutomationEvent InputReachedOtherElementEvent;

    /// <summary>The input reached target event value.</summary>
    public static readonly AutomationEvent InputReachedTargetEvent;

    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern;

    /// <summary>Performs the cancel operation.</summary>
    public void Cancel() => throw new NotSupportedException("SynchronizedInputPattern.Cancel is not implemented by RPF yet.");

    /// <summary>Performs the start listening operation.</summary>
    /// <param name="inputType">The input type.</param>
    public void StartListening(SynchronizedInputType inputType) => throw new NotSupportedException("SynchronizedInputPattern.StartListening is not implemented by RPF yet.");
}

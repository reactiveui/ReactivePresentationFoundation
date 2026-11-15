// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/SynchronizedInputPattern.cs.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the synchronized input pattern.</summary>
public class SynchronizedInputPattern : BasePattern
{
    /// <summary>The input discarded event value.</summary>
    public static readonly AutomationEvent InputDiscardedEvent = SynchronizedInputPatternIdentifiers.InputDiscardedEvent;

    /// <summary>The input reached other element event value.</summary>
    public static readonly AutomationEvent InputReachedOtherElementEvent = SynchronizedInputPatternIdentifiers.InputReachedOtherElementEvent;

    /// <summary>The input reached target event value.</summary>
    public static readonly AutomationEvent InputReachedTargetEvent = SynchronizedInputPatternIdentifiers.InputReachedTargetEvent;

    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern = SynchronizedInputPatternIdentifiers.Pattern;

    /// <summary>The provider that does the work.</summary>
    private readonly ISynchronizedInputProvider _provider;

    /// <summary>Initializes a new instance of the <see cref="SynchronizedInputPattern"/> class.</summary>
    /// <param name="element">The element.</param>
    /// <param name="provider">The provider.</param>
    /// <param name="cached">Whether the pattern reads from the cache.</param>
    internal SynchronizedInputPattern(AutomationElement element, ISynchronizedInputProvider provider, bool cached)
        : base(element, cached) => _provider = provider;

    /// <summary>Stops listening for the input.</summary>
    public void Cancel()
    {
        RequireCurrent();
        _provider.Cancel();
    }

    /// <summary>Starts listening for input of a type.</summary>
    /// <param name="inputType">The type of input.</param>
    public void StartListening(SynchronizedInputType inputType)
    {
        RequireCurrent();
        _provider.StartListening(inputType);
    }
}

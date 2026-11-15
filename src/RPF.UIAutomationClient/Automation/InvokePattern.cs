// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/InvokePattern.cs.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the invoke pattern.</summary>
public class InvokePattern : BasePattern
{
    /// <summary>The invoked event value.</summary>
    public static readonly AutomationEvent InvokedEvent = InvokePatternIdentifiers.InvokedEvent;

    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern = InvokePatternIdentifiers.Pattern;

    /// <summary>The provider that does the work.</summary>
    private readonly IInvokeProvider _provider;

    /// <summary>Initializes a new instance of the <see cref="InvokePattern"/> class.</summary>
    /// <param name="element">The element.</param>
    /// <param name="provider">The provider.</param>
    /// <param name="cached">Whether the pattern reads from the cache.</param>
    internal InvokePattern(AutomationElement element, IInvokeProvider provider, bool cached)
        : base(element, cached) => _provider = provider;

    /// <summary>Sends a request to activate the element and returns without waiting for the element to finish.</summary>
    public void Invoke()
    {
        RequireCurrent();
        _provider.Invoke();
    }
}

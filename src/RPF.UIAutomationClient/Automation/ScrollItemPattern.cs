// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/ScrollItemPattern.cs.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the scroll item pattern.</summary>
public class ScrollItemPattern : BasePattern
{
    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern = ScrollItemPatternIdentifiers.Pattern;

    /// <summary>The provider that does the work.</summary>
    private readonly IScrollItemProvider _provider;

    /// <summary>Initializes a new instance of the <see cref="ScrollItemPattern"/> class.</summary>
    /// <param name="element">The element.</param>
    /// <param name="provider">The provider.</param>
    /// <param name="cached">Whether the pattern reads from the cache.</param>
    internal ScrollItemPattern(AutomationElement element, IScrollItemProvider provider, bool cached)
        : base(element, cached) => _provider = provider;

    /// <summary>Scrolls the element into view.</summary>
    public void ScrollIntoView()
    {
        RequireCurrent();
        _provider.ScrollIntoView();
    }
}

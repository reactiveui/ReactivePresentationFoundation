// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/VirtualizedItemPattern.cs.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the virtualized item pattern.</summary>
public class VirtualizedItemPattern : BasePattern
{
    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern = VirtualizedItemPatternIdentifiers.Pattern;

    /// <summary>The provider that does the work.</summary>
    private readonly IVirtualizedItemProvider _provider;

    /// <summary>Initializes a new instance of the <see cref="VirtualizedItemPattern"/> class.</summary>
    /// <param name="element">The element.</param>
    /// <param name="provider">The provider.</param>
    /// <param name="cached">Whether the pattern reads from the cache.</param>
    internal VirtualizedItemPattern(AutomationElement element, IVirtualizedItemProvider provider, bool cached)
        : base(element, cached) => _provider = provider;

    /// <summary>Creates the full user interface element of a virtualized item.</summary>
    public void Realize()
    {
        RequireCurrent();
        _provider.Realize();
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/BasePattern.cs.
namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the base of the control patterns of the client.</summary>
public class BasePattern
{
    /// <summary>Initializes a new instance of the <see cref="BasePattern"/> class.</summary>
    /// <param name="element">The element the pattern belongs to.</param>
    /// <param name="cached">Whether the pattern reads from the cache of the element.</param>
    internal BasePattern(AutomationElement element, bool cached)
    {
        Element = element;
        IsCached = cached;
    }

    /// <summary>Gets the element the pattern belongs to.</summary>
    internal AutomationElement Element { get; }

    /// <summary>Gets a value indicating whether the pattern reads from the cache of the element.</summary>
    internal bool IsCached { get; }

    /// <summary>Throws when the pattern was obtained from the cache, because then it has no connection to the user interface element.</summary>
    internal void RequireCurrent()
    {
        if (!IsCached)
        {
            return;
        }

        throw new InvalidOperationException("The pattern was obtained from the cache and cannot call the user interface element.");
    }

    /// <summary>Throws when the pattern was not obtained from the cache.</summary>
    internal void RequireCached()
    {
        if (IsCached)
        {
            return;
        }

        throw new InvalidOperationException("The pattern was not obtained from the cache.");
    }
}

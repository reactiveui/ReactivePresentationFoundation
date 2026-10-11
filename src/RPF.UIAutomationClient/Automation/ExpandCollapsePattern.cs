// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/ExpandCollapsePattern.cs.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the expand collapse pattern.</summary>
public class ExpandCollapsePattern : BasePattern
{
    /// <summary>The expand collapse state property value.</summary>
    public static readonly AutomationProperty ExpandCollapseStateProperty = ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty;

    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern = ExpandCollapsePatternIdentifiers.Pattern;

    /// <summary>The provider that does the work.</summary>
    private readonly IExpandCollapseProvider _provider;

    /// <summary>Initializes a new instance of the <see cref="ExpandCollapsePattern"/> class.</summary>
    /// <param name="element">The element.</param>
    /// <param name="provider">The provider.</param>
    /// <param name="cached">Whether the pattern reads from the cache.</param>
    internal ExpandCollapsePattern(AutomationElement element, IExpandCollapseProvider provider, bool cached)
        : base(element, cached) => _provider = provider;

    /// <summary>Gets the information the cache request stored.</summary>
    public ExpandCollapsePatternInformation Cached
    {
        get
        {
            RequireCached();
            return new(Element, true);
        }
    }

    /// <summary>Gets the information the provider reports now.</summary>
    public ExpandCollapsePatternInformation Current
    {
        get
        {
            RequireCurrent();
            return new(Element, false);
        }
    }

    /// <summary>Hides the content of the element.</summary>
    public void Collapse()
    {
        RequireCurrent();
        _provider.Collapse();
    }

    /// <summary>Shows the content of the element.</summary>
    public void Expand()
    {
        RequireCurrent();
        _provider.Expand();
    }

    /// <summary>The properties of the expand collapse pattern.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1005", Justification = "WPF declares this structure without equality members.")]
    public readonly struct ExpandCollapsePatternInformation
    {
        /// <summary>The element.</summary>
        private readonly AutomationElement _element;

        /// <summary>Whether to read from the cache.</summary>
        private readonly bool _cached;

        /// <summary>Initializes a new instance of the <see cref="ExpandCollapsePatternInformation"/> struct.</summary>
        /// <param name="element">The element.</param>
        /// <param name="cached">Whether to read from the cache.</param>
        internal ExpandCollapsePatternInformation(AutomationElement element, bool cached)
        {
            _element = element;
            _cached = cached;
        }

        /// <summary>Gets the expand collapse state.</summary>
        public ExpandCollapseState ExpandCollapseState => (ExpandCollapseState)_element.GetPatternValue(ExpandCollapseStateProperty, _cached);
    }
}

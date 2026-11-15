// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/DockPattern.cs.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the dock pattern.</summary>
public class DockPattern : BasePattern
{
    /// <summary>The dock position property value.</summary>
    public static readonly AutomationProperty DockPositionProperty = DockPatternIdentifiers.DockPositionProperty;

    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern = DockPatternIdentifiers.Pattern;

    /// <summary>The provider that does the work.</summary>
    private readonly IDockProvider _provider;

    /// <summary>Initializes a new instance of the <see cref="DockPattern"/> class.</summary>
    /// <param name="element">The element.</param>
    /// <param name="provider">The provider.</param>
    /// <param name="cached">Whether the pattern reads from the cache.</param>
    internal DockPattern(AutomationElement element, IDockProvider provider, bool cached)
        : base(element, cached) => _provider = provider;

    /// <summary>Gets the information the cache request stored.</summary>
    public DockPatternInformation Cached
    {
        get
        {
            RequireCached();
            return new(Element, true);
        }
    }

    /// <summary>Gets the information the provider reports now.</summary>
    public DockPatternInformation Current
    {
        get
        {
            RequireCurrent();
            return new(Element, false);
        }
    }

    /// <summary>Docks the element.</summary>
    /// <param name="dockPosition">The position.</param>
    public void SetDockPosition(DockPosition dockPosition)
    {
        RequireCurrent();
        _provider.SetDockPosition(dockPosition);
    }

    /// <summary>The properties of the dock pattern.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1005", Justification = "WPF declares this structure without equality members.")]
    public readonly struct DockPatternInformation
    {
        /// <summary>The element.</summary>
        private readonly AutomationElement _element;

        /// <summary>Whether to read from the cache.</summary>
        private readonly bool _cached;

        /// <summary>Initializes a new instance of the <see cref="DockPatternInformation"/> struct.</summary>
        /// <param name="element">The element.</param>
        /// <param name="cached">Whether to read from the cache.</param>
        internal DockPatternInformation(AutomationElement element, bool cached)
        {
            _element = element;
            _cached = cached;
        }

        /// <summary>Gets the dock position.</summary>
        public DockPosition DockPosition => (DockPosition)_element.GetPatternValue(DockPositionProperty, _cached);
    }
}

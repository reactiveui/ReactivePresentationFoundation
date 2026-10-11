// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/MultipleViewPattern.cs.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the multiple view pattern.</summary>
public class MultipleViewPattern : BasePattern
{
    /// <summary>The current view property value.</summary>
    public static readonly AutomationProperty CurrentViewProperty = MultipleViewPatternIdentifiers.CurrentViewProperty;

    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern = MultipleViewPatternIdentifiers.Pattern;

    /// <summary>The supported views property value.</summary>
    public static readonly AutomationProperty SupportedViewsProperty = MultipleViewPatternIdentifiers.SupportedViewsProperty;

    /// <summary>The provider that does the work.</summary>
    private readonly IMultipleViewProvider _provider;

    /// <summary>Initializes a new instance of the <see cref="MultipleViewPattern"/> class.</summary>
    /// <param name="element">The element.</param>
    /// <param name="provider">The provider.</param>
    /// <param name="cached">Whether the pattern reads from the cache.</param>
    internal MultipleViewPattern(AutomationElement element, IMultipleViewProvider provider, bool cached)
        : base(element, cached) => _provider = provider;

    /// <summary>Gets the information the cache request stored.</summary>
    public MultipleViewPatternInformation Cached
    {
        get
        {
            RequireCached();
            return new(Element, true);
        }
    }

    /// <summary>Gets the information the provider reports now.</summary>
    public MultipleViewPatternInformation Current
    {
        get
        {
            RequireCurrent();
            return new(Element, false);
        }
    }

    /// <summary>Gets the name of a view.</summary>
    /// <param name="viewId">The identifier of the view.</param>
    /// <returns>The name.</returns>
    public string GetViewName(int viewId)
    {
        RequireCurrent();
        return _provider.GetViewName(viewId);
    }

    /// <summary>Switches to a view.</summary>
    /// <param name="viewId">The identifier of the view.</param>
    public void SetCurrentView(int viewId)
    {
        RequireCurrent();
        _provider.SetCurrentView(viewId);
    }

    /// <summary>The properties of the multiple view pattern.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1024", Justification = "WPF declares these members as methods.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1005", Justification = "WPF declares this structure without equality members.")]
    public readonly struct MultipleViewPatternInformation
    {
        /// <summary>The element.</summary>
        private readonly AutomationElement _element;

        /// <summary>Whether to read from the cache.</summary>
        private readonly bool _cached;

        /// <summary>Initializes a new instance of the <see cref="MultipleViewPatternInformation"/> struct.</summary>
        /// <param name="element">The element.</param>
        /// <param name="cached">Whether to read from the cache.</param>
        internal MultipleViewPatternInformation(AutomationElement element, bool cached)
        {
            _element = element;
            _cached = cached;
        }

        /// <summary>Gets the identifier of the current view.</summary>
        public int CurrentView => (int)_element.GetPatternValue(CurrentViewProperty, _cached);

        /// <summary>Gets the identifiers of the supported views.</summary>
        /// <returns>The identifiers.</returns>
        public int[] GetSupportedViews() => (int[])_element.GetPatternValue(SupportedViewsProperty, _cached);
    }
}

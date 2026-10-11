// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/WindowPattern.cs.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the window pattern.</summary>
public class WindowPattern : BasePattern
{
    /// <summary>The can maximize property value.</summary>
    public static readonly AutomationProperty CanMaximizeProperty = WindowPatternIdentifiers.CanMaximizeProperty;

    /// <summary>The can minimize property value.</summary>
    public static readonly AutomationProperty CanMinimizeProperty = WindowPatternIdentifiers.CanMinimizeProperty;

    /// <summary>The is modal property value.</summary>
    public static readonly AutomationProperty IsModalProperty = WindowPatternIdentifiers.IsModalProperty;

    /// <summary>The is topmost property value.</summary>
    public static readonly AutomationProperty IsTopmostProperty = WindowPatternIdentifiers.IsTopmostProperty;

    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern = WindowPatternIdentifiers.Pattern;

    /// <summary>The window closed event value.</summary>
    public static readonly AutomationEvent WindowClosedEvent = WindowPatternIdentifiers.WindowClosedEvent;

    /// <summary>The window interaction state property value.</summary>
    public static readonly AutomationProperty WindowInteractionStateProperty = WindowPatternIdentifiers.WindowInteractionStateProperty;

    /// <summary>The window opened event value.</summary>
    public static readonly AutomationEvent WindowOpenedEvent = WindowPatternIdentifiers.WindowOpenedEvent;

    /// <summary>The window visual state property value.</summary>
    public static readonly AutomationProperty WindowVisualStateProperty = WindowPatternIdentifiers.WindowVisualStateProperty;

    /// <summary>The provider that does the work.</summary>
    private readonly IWindowProvider _provider;

    /// <summary>Initializes a new instance of the <see cref="WindowPattern"/> class.</summary>
    /// <param name="element">The element.</param>
    /// <param name="provider">The provider.</param>
    /// <param name="cached">Whether the pattern reads from the cache.</param>
    internal WindowPattern(AutomationElement element, IWindowProvider provider, bool cached)
        : base(element, cached) => _provider = provider;

    /// <summary>Gets the information the cache request stored.</summary>
    public WindowPatternInformation Cached
    {
        get
        {
            RequireCached();
            return new(Element, true);
        }
    }

    /// <summary>Gets the information the provider reports now.</summary>
    public WindowPatternInformation Current
    {
        get
        {
            RequireCurrent();
            return new(Element, false);
        }
    }

    /// <summary>Closes the window.</summary>
    public void Close()
    {
        RequireCurrent();
        _provider.Close();
    }

    /// <summary>Sets the visual state of the window.</summary>
    /// <param name="state">The state.</param>
    public void SetWindowVisualState(WindowVisualState state)
    {
        RequireCurrent();
        _provider.SetVisualState(state);
    }

    /// <summary>Waits until the window is idle.</summary>
    /// <param name="milliseconds">The time to wait.</param>
    /// <returns>True when the window is idle before the time is over.</returns>
    public bool WaitForInputIdle(int milliseconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(milliseconds);
        RequireCurrent();
        return _provider.WaitForInputIdle(milliseconds);
    }

    /// <summary>The properties of the window pattern.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1005", Justification = "WPF declares this structure without equality members.")]
    public readonly struct WindowPatternInformation
    {
        /// <summary>The element.</summary>
        private readonly AutomationElement _element;

        /// <summary>Whether to read from the cache.</summary>
        private readonly bool _cached;

        /// <summary>Initializes a new instance of the <see cref="WindowPatternInformation"/> struct.</summary>
        /// <param name="element">The element.</param>
        /// <param name="cached">Whether to read from the cache.</param>
        internal WindowPatternInformation(AutomationElement element, bool cached)
        {
            _element = element;
            _cached = cached;
        }

        /// <summary>Gets a value indicating whether the window can be maximized.</summary>
        public bool CanMaximize => (bool)_element.GetPatternValue(CanMaximizeProperty, _cached);

        /// <summary>Gets a value indicating whether the window can be minimized.</summary>
        public bool CanMinimize => (bool)_element.GetPatternValue(CanMinimizeProperty, _cached);

        /// <summary>Gets a value indicating whether the window is modal.</summary>
        public bool IsModal => (bool)_element.GetPatternValue(IsModalProperty, _cached);

        /// <summary>Gets a value indicating whether the window is on top of all others.</summary>
        public bool IsTopmost => (bool)_element.GetPatternValue(IsTopmostProperty, _cached);

        /// <summary>Gets the interaction state.</summary>
        public WindowInteractionState WindowInteractionState => (WindowInteractionState)_element.GetPatternValue(WindowInteractionStateProperty, _cached);

        /// <summary>Gets the visual state.</summary>
        public WindowVisualState WindowVisualState => (WindowVisualState)_element.GetPatternValue(WindowVisualStateProperty, _cached);
    }
}

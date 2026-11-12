// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the multiple view pattern.</summary>
public class MultipleViewPattern : BasePattern
{
    /// <summary>The current view property value.</summary>
    public static readonly AutomationProperty CurrentViewProperty;

    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern;

    /// <summary>The supported views property value.</summary>
    public static readonly AutomationProperty SupportedViewsProperty;

    /// <summary>Gets the cached.</summary>
    public MultipleViewPatternInformation Cached { get; }

    /// <summary>Gets the current.</summary>
    public MultipleViewPatternInformation Current { get; }

    /// <summary>Gets the view name.</summary>
    /// <param name="viewId">The view id.</param>
    /// <returns>The string.</returns>
    public string GetViewName(int viewId) => throw new NotSupportedException("MultipleViewPattern.GetViewName is not implemented by RPF yet.");

    /// <summary>Sets the current view.</summary>
    /// <param name="viewId">The view id.</param>
    public void SetCurrentView(int viewId) => throw new NotSupportedException("MultipleViewPattern.SetCurrentView is not implemented by RPF yet.");

    /// <summary>Represents the multiple view pattern information.</summary>
    [SuppressMessage("Design", "CA1024", Justification = "WPF declares these members as methods.")]
    [SuppressMessage("Performance", "PSH1005", Justification = "WPF declares this structure without equality members.")]
    public readonly struct MultipleViewPatternInformation
    {
        /// <summary>Gets the current view.</summary>
        public int CurrentView { get; }

        /// <summary>Gets the supported views.</summary>
        /// <returns>The int32.</returns>
        public int[] GetSupportedViews() => throw new NotSupportedException("MultipleViewPatternInformation.GetSupportedViews is not implemented by RPF yet.");
    }
}

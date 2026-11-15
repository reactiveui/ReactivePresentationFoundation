// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/TransformPattern.cs.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the transform pattern.</summary>
public class TransformPattern : BasePattern
{
    /// <summary>The can move property value.</summary>
    public static readonly AutomationProperty CanMoveProperty = TransformPatternIdentifiers.CanMoveProperty;

    /// <summary>The can resize property value.</summary>
    public static readonly AutomationProperty CanResizeProperty = TransformPatternIdentifiers.CanResizeProperty;

    /// <summary>The can rotate property value.</summary>
    public static readonly AutomationProperty CanRotateProperty = TransformPatternIdentifiers.CanRotateProperty;

    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern = TransformPatternIdentifiers.Pattern;

    /// <summary>The provider that does the work.</summary>
    private readonly ITransformProvider _provider;

    /// <summary>Initializes a new instance of the <see cref="TransformPattern"/> class.</summary>
    /// <param name="element">The element.</param>
    /// <param name="provider">The provider.</param>
    /// <param name="cached">Whether the pattern reads from the cache.</param>
    internal TransformPattern(AutomationElement element, ITransformProvider provider, bool cached)
        : base(element, cached) => _provider = provider;

    /// <summary>Gets the information the cache request stored.</summary>
    public TransformPatternInformation Cached
    {
        get
        {
            RequireCached();
            return new(Element, true);
        }
    }

    /// <summary>Gets the information the provider reports now.</summary>
    public TransformPatternInformation Current
    {
        get
        {
            RequireCurrent();
            return new(Element, false);
        }
    }

    /// <summary>Moves the element.</summary>
    /// <param name="x">The horizontal position.</param>
    /// <param name="y">The vertical position.</param>
    public void Move(double x, double y)
    {
        RequireCurrent();
        _provider.Move(x, y);
    }

    /// <summary>Resizes the element.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    public void Resize(double width, double height)
    {
        RequireCurrent();
        _provider.Resize(width, height);
    }

    /// <summary>Rotates the element.</summary>
    /// <param name="degrees">The angle in degrees.</param>
    public void Rotate(double degrees)
    {
        RequireCurrent();
        _provider.Rotate(degrees);
    }

    /// <summary>The properties of the transform pattern.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1005", Justification = "WPF declares this structure without equality members.")]
    public readonly struct TransformPatternInformation
    {
        /// <summary>The element.</summary>
        private readonly AutomationElement _element;

        /// <summary>Whether to read from the cache.</summary>
        private readonly bool _cached;

        /// <summary>Initializes a new instance of the <see cref="TransformPatternInformation"/> struct.</summary>
        /// <param name="element">The element.</param>
        /// <param name="cached">Whether to read from the cache.</param>
        internal TransformPatternInformation(AutomationElement element, bool cached)
        {
            _element = element;
            _cached = cached;
        }

        /// <summary>Gets a value indicating whether the element can be moved.</summary>
        public bool CanMove => (bool)_element.GetPatternValue(CanMoveProperty, _cached);

        /// <summary>Gets a value indicating whether the element can be resized.</summary>
        public bool CanResize => (bool)_element.GetPatternValue(CanResizeProperty, _cached);

        /// <summary>Gets a value indicating whether the element can be rotated.</summary>
        public bool CanRotate => (bool)_element.GetPatternValue(CanRotateProperty, _cached);
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls.Ribbon.Primitives;

namespace RPF.Ribbon.Tests;

/// <summary>An element that takes part in star layout and records how its panel measures it.</summary>
internal sealed class StarLayoutElement : FrameworkElement, IProvideStarLayoutInfoBase
{
    /// <summary>The width the element asks for.</summary>
    internal const double ContentWidth = 60;

    /// <summary>The height the element asks for when it is not limited.</summary>
    internal const double ContentHeight = 40;

    /// <summary>Gets the element the panel measures for this provider.</summary>
    public UIElement TargetElement => Target ?? this;

    /// <summary>Gets or sets the element reported to the panel in place of this one.</summary>
    internal UIElement? Target { get; set; }

    /// <summary>Gets or sets the panel whose star layout pass is recorded.</summary>
    internal ISupportStarLayout? Panel { get; set; }

    /// <summary>Gets the number of layout passes the panel announced.</summary>
    internal int Announced { get; private set; }

    /// <summary>Gets the space the panel offered in its star layout pass.</summary>
    internal Size StarConstraint { get; private set; }

    /// <summary>Gets the number of times the element was measured in a star layout pass.</summary>
    internal int StarMeasures { get; private set; }

    /// <summary>Counts a layout pass announced by the panel.</summary>
    public void OnInitializeLayout() => Announced++;

    /// <summary>Records the offered space and asks for the content size, or the whole offered height in a star layout pass.</summary>
    /// <param name="availableSize">The offered space.</param>
    /// <returns>The size the element asks for.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        if (Panel is not { IsStarLayoutPass: true })
        {
            return new(ContentWidth, ContentHeight);
        }

        StarConstraint = availableSize;
        StarMeasures++;
        return new(ContentWidth, availableSize.Height);
    }
}

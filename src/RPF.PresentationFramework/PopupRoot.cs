// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary>
/// The root of the surface of a popup. As the root of a popup in WPF, it measures its content against the largest size the surface may
/// take and not against the size the surface has now, so what the content asks for is known whichever size its window offers.
/// </summary>
internal sealed class PopupRoot : ContentPresenter
{
    /// <summary>Stores the largest size the surface may take.</summary>
    private Size _limit;

    /// <summary>Gets or sets the largest size the surface may take. Until it is set, the content is measured against the size offered.</summary>
    internal Size Limit
    {
        get => _limit;

        set
        {
            if (_limit == value)
            {
                return;
            }

            _limit = value;
            InvalidateMeasure();
        }
    }

    /// <summary>Gets the size the content asked for when it was last measured, before the size of the window held it.</summary>
    internal Size WantedSize { get; private set; }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size constraint)
    {
        var limit = _limit;
        var available = limit == default
            ? constraint
            : new Size(Hold(limit.Width, Width, MinWidth, MaxWidth), Hold(limit.Height, Height, MinHeight, MaxHeight));
        var wanted = base.MeasureOverride(available);
        WantedSize = wanted;
        return wanted;
    }

    /// <summary>Holds a dimension of the limit to the size properties of the root, by the rule the layout applies to the size offered.</summary>
    /// <param name="limit">The dimension of the limit.</param>
    /// <param name="size">The width or height of the root, which is not a number when it is automatic.</param>
    /// <param name="minimum">The smallest value the root takes.</param>
    /// <param name="maximum">The largest value the root takes.</param>
    /// <returns>The dimension the content is measured against.</returns>
    private static double Hold(double limit, double size, double minimum, double maximum)
    {
        var automatic = double.IsNaN(size);
        var upper = Math.Max(Math.Min(automatic ? double.PositiveInfinity : size, maximum), minimum);
        var lower = Math.Max(Math.Min(maximum, automatic ? 0 : size), minimum);
        return Math.Max(lower, Math.Min(limit, upper));
    }
}

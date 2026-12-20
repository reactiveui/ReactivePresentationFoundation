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

    /// <summary>Gets the size the content asked for when it was last measured, restricted as the popup restricts it, before the size of the window held it.</summary>
    internal Size WantedSize { get; private set; }

    /// <summary>Gets or sets the popup that shows this root, which restricts the size of the content to what fits on the screen.</summary>
    internal Popup? Owner { get; set; }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        var limit = _limit;
        var available = limit == default
            ? availableSize
            : new Size(Hold(limit.Width, Width, MinWidth, MaxWidth), Hold(limit.Height, Height, MinHeight, MaxHeight));
        var wanted = base.MeasureOverride(available);
        if (limit != default && Owner is { } popup)
        {
            wanted = Restrict(popup, wanted, available);
        }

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

    /// <summary>
    /// Restricts the size of the content to what the popup allows. When one dimension is restricted the content is measured again against it and nothing
    /// in the other, which lets text wrap; when that leaves a restriction in place, or both dimensions are restricted, the content is clipped to the allowed size.
    /// </summary>
    /// <param name="popup">The popup.</param>
    /// <param name="desired">The size the content asked for.</param>
    /// <param name="available">The size the content was measured against.</param>
    /// <returns>The size of the content.</returns>
    private Size Restrict(Popup popup, Size desired, Size available)
    {
        var restricted = popup.RestrictSize(desired);
        var restrictWidth = Math.Abs(restricted.Width - desired.Width) > PopupPlacement.Tolerance;
        var restrictHeight = Math.Abs(restricted.Height - desired.Height) > PopupPlacement.Tolerance;
        if (!restrictWidth && !restrictHeight)
        {
            return desired;
        }

        if (restrictWidth == restrictHeight)
        {
            return MeasureRestricted(restricted);
        }

        var single = base.MeasureOverride(new(restrictWidth ? restricted.Width : available.Width, restrictHeight ? restricted.Height : available.Height));

        // Restricting one dimension can grow the other, so the restriction is checked again; what still does not fit is clipped.
        restricted = popup.RestrictSize(single);
        return Math.Abs(restricted.Width - single.Width) > PopupPlacement.Tolerance || Math.Abs(restricted.Height - single.Height) > PopupPlacement.Tolerance
            ? MeasureRestricted(restricted)
            : single;
    }

    /// <summary>Measures the content against a restricted size.</summary>
    /// <param name="restricted">The size the popup allows.</param>
    /// <returns>The size of the content, which is not larger than the allowed size.</returns>
    private Size MeasureRestricted(Size restricted)
    {
        var measured = base.MeasureOverride(restricted);
        return new(Math.Min(restricted.Width, measured.Width), Math.Min(restricted.Height, measured.Height));
    }
}

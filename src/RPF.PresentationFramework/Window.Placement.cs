// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/InterOp/HwndSource.cs (SizeToContent, OnLayoutUpdated, DisableSizeToContent).
using System.Windows.Media;
using RPF.Presentation;

namespace System.Windows;

/// <summary>Provides the position, size-to-content and icon members of the window that reach the native window.</summary>
public partial class Window
{
    /// <summary>The distance in logical units under which two native sizes are the same size.</summary>
    private const double NativeSizeTolerance = 2;

    /// <summary>The distance in logical units under which two positions are the same position.</summary>
    private const double PositionTolerance = 0.5;

    /// <summary>The position the native window had when it was last sampled.</summary>
    private Point? _lastNativePosition;

    /// <summary>Records that the position of the native window is being copied into Left and Top.</summary>
    private bool _applyingNativePosition;

    /// <summary>The axes that are being measured to their content: width first, height second.</summary>
    private (bool Width, bool Height) _measuringToContent;

    /// <summary>The client size that the window is being measured against while it is measured to its content.</summary>
    private Size? _measuringSize;

    /// <summary>Records that the layout is applied again after SizeToContent changed, so that the size is not taken for a resize by the user.</summary>
    private bool _reapplyingSizeToContent;

    /// <summary>The client size that was last requested because of <see cref="SizeToContent"/>.</summary>
    private Size? _sizeToContentRequested;

    /// <summary>The client size before the last size-to-content request, which the native window may still report.</summary>
    private Size? _sizeToContentPrevious;

    /// <summary>Reads the bounds that fix the client size of the window during layout.</summary>
    /// <param name="minimumWidth">Receives the minimum width.</param>
    /// <param name="maximumWidth">Receives the maximum width.</param>
    /// <param name="minimumHeight">Receives the minimum height.</param>
    /// <param name="maximumHeight">Receives the maximum height.</param>
    /// <returns>Whether the client size is known, so that the bounds are set.</returns>
    internal override bool TryGetClientLayoutBounds(out double minimumWidth, out double maximumWidth, out double minimumHeight, out double maximumHeight)
    {
        minimumWidth = 0;
        maximumWidth = 0;
        minimumHeight = 0;
        maximumHeight = 0;
        if ((_clientLayoutSize ?? _measuringSize) is not { } clientSize)
        {
            return false;
        }

        minimumWidth = _measuringToContent.Width ? 0 : clientSize.Width;
        maximumWidth = _measuringToContent.Width ? double.PositiveInfinity : clientSize.Width;
        minimumHeight = _measuringToContent.Height ? 0 : clientSize.Height;
        maximumHeight = _measuringToContent.Height ? double.PositiveInfinity : clientSize.Height;
        return true;
    }

    /// <summary>Compares two sizes with the tolerance of a native size.</summary>
    /// <param name="first">The first size.</param>
    /// <param name="second">The second size.</param>
    /// <returns>Whether the sizes are the same size.</returns>
    private static bool IsNearSize(Size first, Size second) =>
        Math.Abs(first.Width - second.Width) < NativeSizeTolerance && Math.Abs(first.Height - second.Height) < NativeSizeTolerance;

    /// <summary>Compares two positions with the tolerance of a native position.</summary>
    /// <param name="first">The first position.</param>
    /// <param name="second">The second position.</param>
    /// <returns>Whether the positions are the same position.</returns>
    private static bool IsSamePosition(Point first, Point second) =>
        Math.Abs(first.X - second.X) < PositionTolerance && Math.Abs(first.Y - second.Y) < PositionTolerance;

    /// <summary>Rejects a window that WPF cannot show: a maximized window that does not take activation.</summary>
    /// <exception cref="InvalidOperationException">ShowActivated is false while WindowState is Maximized.</exception>
    private void VerifyShowConsistency()
    {
        VerifyConsistencyWithAllowsTransparency(WindowStyle);
        if (WindowState != WindowState.Maximized || ShowActivated)
        {
            return;
        }

        throw new InvalidOperationException("Cannot show Window when ShowActivated is false and WindowState is set to Maximized.");
    }

    /// <summary>Moves the native window when <see cref="Left"/> or <see cref="Top"/> changed.</summary>
    private void OnLeftOrTopValueChanged()
    {
        OnLocationChanged(EventArgs.Empty);
        if (_applyingNativePosition || _host is not IWindowPlacementHost host)
        {
            return;
        }

        if (!IsNativeStateNormal)
        {
            UpdateRestoreBounds(LeftProperty, Left);
            UpdateRestoreBounds(TopProperty, Top);
        }

        if (!TryResolveRequestedPosition(host, out var position))
        {
            return;
        }

        host.SetNativePosition(position.X, position.Y);
        _lastNativePosition = position;
    }

    /// <summary>Completes Left and Top with the position of the native window where one of them is not a number.</summary>
    /// <param name="host">The host of the native window.</param>
    /// <param name="position">Receives the position to move the window to.</param>
    /// <returns>Whether the position is known.</returns>
    private bool TryResolveRequestedPosition(IWindowPlacementHost host, out Point position)
    {
        position = new(Left, Top);
        if (double.IsNaN(position.X) && double.IsNaN(position.Y))
        {
            return false;
        }

        if ((double.IsNaN(position.X) || double.IsNaN(position.Y)) && host.TryGetNativeBounds(out var bounds))
        {
            position = new(double.IsNaN(position.X) ? bounds.X : position.X, double.IsNaN(position.Y) ? bounds.Y : position.Y);
        }

        return !double.IsNaN(position.X) && !double.IsNaN(position.Y);
    }

    /// <summary>Copies a move of the native window, made by the user or the system, into <see cref="Left"/> and <see cref="Top"/>.</summary>
    private void SynchronizeNativePosition()
    {
        // As in WPF the position of a window that is minimized or maximized is not its position when restored, so Left and Top keep the restored one.
        if (WindowState != WindowState.Normal || !IsNativeStateNormal || _host is not IWindowPlacementHost host || !host.TryGetNativeBounds(out var bounds))
        {
            return;
        }

        var position = bounds.TopLeft;
        if (_lastNativePosition is { } last && IsSamePosition(last, position))
        {
            return;
        }

        _lastNativePosition = position;
        if (IsSamePosition(new(Left, Top), position))
        {
            return;
        }

        _applyingNativePosition = true;
        try
        {
            SetCurrentValue(LeftProperty, position.X);
            SetCurrentValue(TopProperty, position.Y);
        }
        finally
        {
            _applyingNativePosition = false;
        }
    }

    /// <summary>Shows a new icon on the native window.</summary>
    /// <param name="icon">The new icon, or null.</param>
    private void OnIconValueChanged(ImageSource? icon)
    {
        if (_host is not IWindowIconHost host)
        {
            return;
        }

        host.SetNativeIcon(icon);
    }

    /// <summary>Lays the window out again, sized to its content, after <see cref="SizeToContent"/> changed.</summary>
    private void OnSizeToContentValueChanged()
    {
        if (_host is null || _clientLayoutSize is not { } size)
        {
            return;
        }

        _sizeToContentRequested = null;
        _sizeToContentPrevious = null;
        _reapplyingSizeToContent = true;
        try
        {
            SetClientSize(size);
        }
        finally
        {
            _reapplyingSizeToContent = false;
        }
    }

    /// <summary>Turns <see cref="SizeToContent"/> off, as WPF does when the user resizes or maximizes the window.</summary>
    private void DisableSizeToContent()
    {
        if (SizeToContent == SizeToContent.Manual)
        {
            return;
        }

        _sizeToContentRequested = null;
        _sizeToContentPrevious = null;
        SetCurrentValue(SizeToContentProperty, SizeToContent.Manual);
    }

    /// <summary>Decides whether a client size that the native window reported is the echo of a size-to-content request.</summary>
    /// <param name="size">The reported client size.</param>
    /// <returns>Whether the report changes nothing.</returns>
    private bool IsSizeToContentEcho(Size size)
    {
        if (SizeToContent == SizeToContent.Manual || _reapplyingSizeToContent || _clientLayoutSize is null)
        {
            return false;
        }

        if (_sizeToContentRequested is { } requested && IsNearSize(size, requested))
        {
            return true;
        }

        if (_sizeToContentPrevious is { } previous && IsNearSize(size, previous))
        {
            return true;
        }

        DisableSizeToContent();
        return false;
    }

    /// <summary>Sizes the client area to the content on the axes that <see cref="SizeToContent"/> names.</summary>
    /// <param name="size">The client size the native window has.</param>
    /// <returns>The client size the layout uses.</returns>
    private Size ApplySizeToContent(Size size)
    {
        var mode = SizeToContent;
        if (mode == SizeToContent.Manual || WindowState != WindowState.Normal)
        {
            return size;
        }

        var toWidth = mode is SizeToContent.Width or SizeToContent.WidthAndHeight;
        var toHeight = mode is SizeToContent.Height or SizeToContent.WidthAndHeight;
        var desired = MeasureToContent(size, toWidth, toHeight);
        var content = LimitToContent(desired, size, toWidth, toHeight);
        if (IsNearSize(content, size) && _sizeToContentRequested is not null)
        {
            return size;
        }

        _sizeToContentPrevious = size;
        _sizeToContentRequested = content;
        _clientLayoutSize = content;
        var published = GetContentOuterSize(content, size, toWidth, toHeight);
        SetClientDimension(WidthProperty, published.Width);
        SetClientDimension(HeightProperty, published.Height);
        (_host as IWindowPlacementHost)?.RequestNativeClientSize(toWidth ? content.Width : double.NaN, toHeight ? content.Height : double.NaN);
        return content;
    }

    /// <summary>Builds outer dimensions for a content-sized client area.</summary>
    /// <param name="content">The desired client size.</param>
    /// <param name="size">The current client size.</param>
    /// <param name="toWidth">Whether width follows content.</param>
    /// <param name="toHeight">Whether height follows content.</param>
    /// <returns>The dimensions to publish.</returns>
    private Size GetContentOuterSize(Size content, Size size, bool toWidth, bool toHeight)
    {
        if (_nativeOuterLayoutSize is not { } bounds)
        {
            return content;
        }

        var published = new Size(
            toWidth ? content.Width + Math.Max(0, bounds.Width - size.Width) : bounds.Width,
            toHeight ? content.Height + Math.Max(0, bounds.Height - size.Height) : bounds.Height);
        _nativeOuterLayoutSize = published;
        return published;
    }

    /// <summary>Limits the desired size by the minimum and maximum of the window on the axes that follow the content.</summary>
    /// <param name="desired">The desired size of the content.</param>
    /// <param name="size">The current client size, which the other axes keep.</param>
    /// <param name="toWidth">Whether the width follows the content.</param>
    /// <param name="toHeight">Whether the height follows the content.</param>
    /// <returns>The client size.</returns>
    private Size LimitToContent(Size desired, Size size, bool toWidth, bool toHeight)
    {
        var frameWidth = _nativeOuterLayoutSize is { } outer ? Math.Max(0, outer.Width - size.Width) : 0;
        var frameHeight = _nativeOuterLayoutSize is { } bounds ? Math.Max(0, bounds.Height - size.Height) : 0;
        var minimumWidth = Math.Max(0, MinWidth - frameWidth);
        var minimumHeight = Math.Max(0, MinHeight - frameHeight);
        var maximumWidth = Math.Max(minimumWidth, MaxWidth - frameWidth);
        var maximumHeight = Math.Max(minimumHeight, MaxHeight - frameHeight);
        return new(
            toWidth ? Math.Clamp(desired.Width, minimumWidth, maximumWidth) : size.Width,
            toHeight ? Math.Clamp(desired.Height, minimumHeight, maximumHeight) : size.Height);
    }

    /// <summary>Measures the window with no limit on the axes that follow the content.</summary>
    /// <param name="size">The current client size.</param>
    /// <param name="toWidth">Whether the width follows the content.</param>
    /// <param name="toHeight">Whether the height follows the content.</param>
    /// <returns>The desired size.</returns>
    private Size MeasureToContent(Size size, bool toWidth, bool toHeight)
    {
        _measuringToContent = (toWidth, toHeight);
        _measuringSize = size;
        try
        {
            InvalidateMeasure();
            Measure(new(toWidth ? double.PositiveInfinity : size.Width, toHeight ? double.PositiveInfinity : size.Height));
            return DesiredSize;
        }
        finally
        {
            _measuringToContent = default;
            _measuringSize = null;
            InvalidateMeasure();
        }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Window.cs (IWindowServiceProperty, SetResizeGripControl, HandleWmNcHitTestMsg).
using System.Windows.Controls;

namespace System.Windows;

/// <content>The link to the resize grip of the template of the window, which the platform asks where the pointer starts a resize.</content>
public partial class Window : IWindowService
{
    /// <summary>Identifies the inheritable property that gives every element of a window its host.</summary>
    internal static readonly DependencyProperty IWindowServiceProperty = DependencyProperty.RegisterAttached(
        nameof(IWindowService),
        typeof(IWindowService),
        typeof(Window),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.OverridesInheritanceBehavior));

    /// <summary>The resize grip of the template, which a press resizes the window from.</summary>
    private Control? _resizeGripControl;

    /// <summary>Gets the resize grip of the template of the window, or null when it has none.</summary>
    internal Control? ResizeGripControl => _resizeGripControl;

    /// <inheritdoc/>
    Window IWindowService.HostWindow => this;

    /// <summary>Called by a resize grip that enters the visual tree of the window.</summary>
    /// <param name="control">The grip.</param>
    internal void SetResizeGripControl(Control control) => _resizeGripControl = control;

    /// <summary>Called by a resize grip that leaves the visual tree of the window.</summary>
    /// <param name="oldControl">The grip.</param>
    internal void ClearResizeGripControl(Control oldControl)
    {
        if (!ReferenceEquals(oldControl, _resizeGripControl))
        {
            return;
        }

        _resizeGripControl = null;
    }

    /// <summary>Tells whether a point of the window is on its resize grip, as the window procedure of WPF does for WM_NCHITTEST.</summary>
    /// <param name="position">The point in the coordinates of the window.</param>
    /// <returns>True while the resize mode is <see cref="ResizeMode.CanResizeWithGrip"/> and the point is on the grip.</returns>
    internal bool IsOnResizeGrip(Point position)
    {
        if (_resizeGripControl is not { } grip || ResizeMode != ResizeMode.CanResizeWithGrip)
        {
            return false;
        }

        if (TransformToDescendant(grip) is not { } transform || !transform.TryTransform(position, out var local))
        {
            return false;
        }

        return local.X >= 0 && local.Y >= 0 && local.X <= grip.RenderSize.Width && local.Y <= grip.RenderSize.Height;
    }
}

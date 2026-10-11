// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/ResizeGrip.cs.
namespace System.Windows.Controls.Primitives;

/// <summary>Provides the resize handle that is placed in the corner of a window.</summary>
public class ResizeGrip : Control
{
    /// <summary>Initializes static members of the <see cref="ResizeGrip"/> class: its default style key and the link to its window.</summary>
    static ResizeGrip()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ResizeGrip), new FrameworkPropertyMetadata(typeof(ResizeGrip)));
        Window.IWindowServiceProperty.OverrideMetadata(typeof(ResizeGrip), new FrameworkPropertyMetadata(OnWindowServiceChanged));
    }

    /// <summary>Tells the old window that the grip left it and the new window that the grip is part of it.</summary>
    /// <param name="d">The grip.</param>
    /// <param name="e">The change of the window service.</param>
    private static void OnWindowServiceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var grip = (ResizeGrip)d;
        var oldWindow = (e.OldValue as IWindowService)?.HostWindow;
        var newWindow = (e.NewValue as IWindowService)?.HostWindow;
        if (oldWindow is not null && !ReferenceEquals(oldWindow, newWindow))
        {
            oldWindow.ClearResizeGripControl(grip);
        }

        newWindow?.SetResizeGripControl(grip);
    }
}

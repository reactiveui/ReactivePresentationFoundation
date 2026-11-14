// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonDismissPopupEventArgs.cs.
namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Provides the data of the event that asks the open popups of a ribbon to close.</summary>
public class RibbonDismissPopupEventArgs : RoutedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="RibbonDismissPopupEventArgs"/> class that closes every popup.</summary>
    public RibbonDismissPopupEventArgs()
        : this(RibbonDismissPopupMode.Always)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="RibbonDismissPopupEventArgs"/> class.</summary>
    /// <param name="dismissMode">Which popups close.</param>
    public RibbonDismissPopupEventArgs(RibbonDismissPopupMode dismissMode)
    {
        RoutedEvent = RibbonControlService.DismissPopupEvent;
        DismissMode = dismissMode;
    }

    /// <summary>Gets which popups close.</summary>
    public RibbonDismissPopupMode DismissMode { get; }

    /// <inheritdoc/>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget) => ((RibbonDismissPopupEventHandler)genericHandler)(genericTarget, this);
}

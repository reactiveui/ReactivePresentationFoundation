// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Represents the ribbon dismiss popup event args.</summary>
public class RibbonDismissPopupEventArgs : RoutedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="RibbonDismissPopupEventArgs"/> class.</summary>
    public RibbonDismissPopupEventArgs()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="RibbonDismissPopupEventArgs"/> class.</summary>
    /// <param name="dismissMode">The dismiss mode.</param>
    public RibbonDismissPopupEventArgs(RibbonDismissPopupMode dismissMode)
    {
        DismissMode = dismissMode;
    }

    /// <summary>Gets the dismiss mode.</summary>
    public RibbonDismissPopupMode DismissMode { get; }
}

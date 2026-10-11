// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Hosts the visual content of a reusable view.</summary>
public class UserControl : ContentControl
{
    /// <summary>Initializes the default user control focus behavior.</summary>
    static UserControl()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(UserControl), new FrameworkPropertyMetadata(typeof(UserControl)));
        FocusableProperty.OverrideMetadata(typeof(UserControl), new FrameworkPropertyMetadata(false));
        IsTabStopProperty.OverrideMetadata(typeof(UserControl), new FrameworkPropertyMetadata(false));
        HorizontalContentAlignmentProperty.OverrideMetadata(typeof(UserControl), new FrameworkPropertyMetadata(HorizontalAlignment.Stretch, FrameworkPropertyMetadataOptions.None));
        VerticalContentAlignmentProperty.OverrideMetadata(typeof(UserControl), new FrameworkPropertyMetadata(VerticalAlignment.Stretch, FrameworkPropertyMetadataOptions.None));
    }
}

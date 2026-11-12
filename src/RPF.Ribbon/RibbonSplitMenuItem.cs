// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Media;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Represents the ribbon split menu item.</summary>
[SuppressMessage("Design", "SST2318", Justification = "Each method raises the routed event carried by its own event data.")]
public class RibbonSplitMenuItem : RibbonMenuItem
{
    /// <summary>Identifies the drop down tool tip description dependency property.</summary>
    public static readonly DependencyProperty DropDownToolTipDescriptionProperty =
        DependencyProperty.Register(nameof(DropDownToolTipDescription), typeof(string), typeof(RibbonSplitMenuItem));

    /// <summary>Identifies the drop down tool tip footer description dependency property.</summary>
    public static readonly DependencyProperty DropDownToolTipFooterDescriptionProperty =
        DependencyProperty.Register(nameof(DropDownToolTipFooterDescription), typeof(string), typeof(RibbonSplitMenuItem));

    /// <summary>Identifies the drop down tool tip footer image source dependency property.</summary>
    public static readonly DependencyProperty DropDownToolTipFooterImageSourceProperty =
        DependencyProperty.Register(nameof(DropDownToolTipFooterImageSource), typeof(ImageSource), typeof(RibbonSplitMenuItem));

    /// <summary>Identifies the drop down tool tip footer title dependency property.</summary>
    public static readonly DependencyProperty DropDownToolTipFooterTitleProperty =
        DependencyProperty.Register(nameof(DropDownToolTipFooterTitle), typeof(string), typeof(RibbonSplitMenuItem));

    /// <summary>Identifies the drop down tool tip image source dependency property.</summary>
    public static readonly DependencyProperty DropDownToolTipImageSourceProperty =
        DependencyProperty.Register(nameof(DropDownToolTipImageSource), typeof(ImageSource), typeof(RibbonSplitMenuItem));

    /// <summary>Identifies the drop down tool tip title dependency property.</summary>
    public static readonly DependencyProperty DropDownToolTipTitleProperty = DependencyProperty.Register(nameof(DropDownToolTipTitle), typeof(string), typeof(RibbonSplitMenuItem));

    /// <summary>Identifies the header key tip dependency property.</summary>
    public static readonly DependencyProperty HeaderKeyTipProperty = DependencyProperty.Register(nameof(HeaderKeyTip), typeof(string), typeof(RibbonSplitMenuItem));

    /// <summary>Identifies the header quick access tool bar id dependency property.</summary>
    public static readonly DependencyProperty HeaderQuickAccessToolBarIdProperty =
        DependencyProperty.Register(nameof(HeaderQuickAccessToolBarId), typeof(object), typeof(RibbonSplitMenuItem));

    /// <summary>Gets or sets the drop down tool tip description.</summary>
    public string DropDownToolTipDescription
    {
        get => (string)GetValue(DropDownToolTipDescriptionProperty);
        set => SetValue(DropDownToolTipDescriptionProperty, value);
    }

    /// <summary>Gets or sets the drop down tool tip footer description.</summary>
    public string DropDownToolTipFooterDescription
    {
        get => (string)GetValue(DropDownToolTipFooterDescriptionProperty);
        set => SetValue(DropDownToolTipFooterDescriptionProperty, value);
    }

    /// <summary>Gets or sets the drop down tool tip footer image source.</summary>
    public ImageSource DropDownToolTipFooterImageSource
    {
        get => (ImageSource)GetValue(DropDownToolTipFooterImageSourceProperty);
        set => SetValue(DropDownToolTipFooterImageSourceProperty, value);
    }

    /// <summary>Gets or sets the drop down tool tip footer title.</summary>
    public string DropDownToolTipFooterTitle
    {
        get => (string)GetValue(DropDownToolTipFooterTitleProperty);
        set => SetValue(DropDownToolTipFooterTitleProperty, value);
    }

    /// <summary>Gets or sets the drop down tool tip image source.</summary>
    public ImageSource DropDownToolTipImageSource
    {
        get => (ImageSource)GetValue(DropDownToolTipImageSourceProperty);
        set => SetValue(DropDownToolTipImageSourceProperty, value);
    }

    /// <summary>Gets or sets the drop down tool tip title.</summary>
    public string DropDownToolTipTitle
    {
        get => (string)GetValue(DropDownToolTipTitleProperty);
        set => SetValue(DropDownToolTipTitleProperty, value);
    }

    /// <summary>Gets or sets the header key tip.</summary>
    public string HeaderKeyTip
    {
        get => (string)GetValue(HeaderKeyTipProperty);
        set => SetValue(HeaderKeyTipProperty, value);
    }

    /// <summary>Gets or sets the header quick access tool bar id.</summary>
    public object HeaderQuickAccessToolBarId
    {
        get => GetValue(HeaderQuickAccessToolBarIdProperty);
        set => SetValue(HeaderQuickAccessToolBarIdProperty, value);
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using System.Windows.Media;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Represents the ribbon tool tip.</summary>
public class RibbonToolTip : ToolTip
{
    /// <summary>Identifies the description dependency property.</summary>
    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(nameof(Description), typeof(string), typeof(RibbonToolTip));

    /// <summary>Identifies the footer description dependency property.</summary>
    public static readonly DependencyProperty FooterDescriptionProperty = DependencyProperty.Register(nameof(FooterDescription), typeof(string), typeof(RibbonToolTip));

    /// <summary>Identifies the footer image source dependency property.</summary>
    public static readonly DependencyProperty FooterImageSourceProperty = DependencyProperty.Register(nameof(FooterImageSource), typeof(ImageSource), typeof(RibbonToolTip));

    /// <summary>Identifies the footer title dependency property.</summary>
    public static readonly DependencyProperty FooterTitleProperty = DependencyProperty.Register(nameof(FooterTitle), typeof(string), typeof(RibbonToolTip));

    /// <summary>Identifies the has footer dependency property.</summary>
    public static readonly DependencyProperty HasFooterProperty;

    /// <summary>Identifies the has header dependency property.</summary>
    public static readonly DependencyProperty HasHeaderProperty;

    /// <summary>Identifies the image source dependency property.</summary>
    public static readonly DependencyProperty ImageSourceProperty = DependencyProperty.Register(nameof(ImageSource), typeof(ImageSource), typeof(RibbonToolTip));

    /// <summary>Identifies the is placement target in ribbon group dependency property.</summary>
    public static readonly DependencyProperty IsPlacementTargetInRibbonGroupProperty;

    /// <summary>Identifies the ribbon dependency property.</summary>
    public static readonly DependencyProperty RibbonProperty;

    /// <summary>Identifies the title dependency property.</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(nameof(Title), typeof(string), typeof(RibbonToolTip));

    /// <summary>Stores the key that writes the has footer dependency property.</summary>
    private static readonly DependencyPropertyKey HasFooterPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(HasFooter), typeof(bool), typeof(RibbonToolTip), new(default(bool)));

    /// <summary>Stores the key that writes the has header dependency property.</summary>
    private static readonly DependencyPropertyKey HasHeaderPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(HasHeader), typeof(bool), typeof(RibbonToolTip), new(default(bool)));

    /// <summary>Stores the key that writes the is placement target in ribbon group dependency property.</summary>
    private static readonly DependencyPropertyKey IsPlacementTargetInRibbonGroupPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsPlacementTargetInRibbonGroup), typeof(bool), typeof(RibbonToolTip), new(default(bool)));

    /// <summary>Stores the key that writes the ribbon dependency property.</summary>
    private static readonly DependencyPropertyKey RibbonPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(Ribbon), typeof(Ribbon), typeof(RibbonToolTip), new(default(Ribbon)));

    /// <summary>Initializes static members of the <see cref="RibbonToolTip"/> class.</summary>
    static RibbonToolTip()
    {
        HasFooterProperty = HasFooterPropertyKey.DependencyProperty;
        HasHeaderProperty = HasHeaderPropertyKey.DependencyProperty;
        IsPlacementTargetInRibbonGroupProperty = IsPlacementTargetInRibbonGroupPropertyKey.DependencyProperty;
        RibbonProperty = RibbonPropertyKey.DependencyProperty;
    }

    /// <summary>Gets or sets the description.</summary>
    public string Description
    {
        get => (string)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <summary>Gets or sets the footer description.</summary>
    public string FooterDescription
    {
        get => (string)GetValue(FooterDescriptionProperty);
        set => SetValue(FooterDescriptionProperty, value);
    }

    /// <summary>Gets or sets the footer image source.</summary>
    public ImageSource FooterImageSource
    {
        get => (ImageSource)GetValue(FooterImageSourceProperty);
        set => SetValue(FooterImageSourceProperty, value);
    }

    /// <summary>Gets or sets the footer title.</summary>
    public string FooterTitle
    {
        get => (string)GetValue(FooterTitleProperty);
        set => SetValue(FooterTitleProperty, value);
    }

    /// <summary>Gets a value indicating whether has footer applies.</summary>
    public bool HasFooter
    {
        get => (bool)GetValue(HasFooterProperty);
    }

    /// <summary>Gets a value indicating whether has header applies.</summary>
    public bool HasHeader
    {
        get => (bool)GetValue(HasHeaderProperty);
    }

    /// <summary>Gets or sets the image source.</summary>
    public ImageSource ImageSource
    {
        get => (ImageSource)GetValue(ImageSourceProperty);
        set => SetValue(ImageSourceProperty, value);
    }

    /// <summary>Gets a value indicating whether is placement target in ribbon group applies.</summary>
    public bool IsPlacementTargetInRibbonGroup
    {
        get => (bool)GetValue(IsPlacementTargetInRibbonGroupProperty);
    }

    /// <summary>Gets the ribbon.</summary>
    public Ribbon Ribbon
    {
        get => (Ribbon)GetValue(RibbonProperty);
    }

    /// <summary>Gets or sets the title.</summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>Responds to the create automation peer notification.</summary>
    /// <returns>The automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonToolTipAutomationPeer(this);
}

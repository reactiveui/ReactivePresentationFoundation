// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

using System.Windows.Markup;

namespace System.Windows.Controls;

/// <summary>Stretch direction, base URI and failure events of <see cref="Image"/>.</summary>
public partial class Image : IUriContext
{
    /// <summary>Identifies the property that limits scaling to enlarging or shrinking.</summary>
    public static readonly DependencyProperty StretchDirectionProperty = DependencyProperty.Register(
        nameof(StretchDirection),
        typeof(StretchDirection),
        typeof(Image),
        new FrameworkPropertyMetadata(StretchDirection.Both, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Identifies the event raised when the image source changes DPI.</summary>
    public static readonly RoutedEvent DpiChangedEvent = EventManager.RegisterRoutedEvent(
        nameof(DpiChanged),
        RoutingStrategy.Bubble,
        typeof(DpiChangedEventHandler),
        typeof(Image));

    /// <summary>Identifies the event raised when the image fails to load.</summary>
    public static readonly RoutedEvent ImageFailedEvent = EventManager.RegisterRoutedEvent(
        nameof(ImageFailed),
        RoutingStrategy.Bubble,
        typeof(EventHandler<ExceptionRoutedEventArgs>),
        typeof(Image));

    /// <summary>Occurs when the image source is rendered at a different DPI.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the public WPF event signature.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the public WPF event signature.")]
    public event DpiChangedEventHandler DpiChanged
    {
        add => AddHandler(DpiChangedEvent, value);
        remove => RemoveHandler(DpiChangedEvent, value);
    }

    /// <summary>Occurs when the image source cannot be loaded.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the public WPF event signature.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the public WPF event signature.")]
    public event EventHandler<ExceptionRoutedEventArgs> ImageFailed
    {
        add => AddHandler(ImageFailedEvent, value);
        remove => RemoveHandler(ImageFailedEvent, value);
    }

    /// <summary>Gets or sets whether the image may only scale up, only scale down, or both.</summary>
    public StretchDirection StretchDirection
    {
        get => (StretchDirection)GetValue(StretchDirectionProperty);
        set => SetValue(StretchDirectionProperty, value);
    }

    /// <inheritdoc/>
    Uri IUriContext.BaseUri
    {
        get => BaseUri;
        set => BaseUri = value;
    }

    /// <summary>Gets or sets the base URI used to resolve relative image sources.</summary>
    protected virtual Uri BaseUri { get; set; }
}

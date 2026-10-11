// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace OperationsDashboard.App;

/// <summary>Hosts an image supplied to an application-defined XAML property.</summary>
public sealed class InspectionImageReceiver : Border
{
    /// <summary>Identifies the image property.</summary>
    public static readonly DependencyProperty TemplatePictureProperty = DependencyProperty.Register(
        nameof(TemplatePicture), typeof(ImageSource), typeof(InspectionImageReceiver));

    /// <summary>Identifies an object-typed fallback target.</summary>
    public static readonly DependencyProperty FallbackObjectProperty = DependencyProperty.Register(
        nameof(FallbackObject), typeof(object), typeof(InspectionImageReceiver));

    /// <summary>Identifies an image-source-typed fallback target.</summary>
    public static readonly DependencyProperty FallbackImageProperty = DependencyProperty.Register(
        nameof(FallbackImage), typeof(ImageSource), typeof(InspectionImageReceiver));

    /// <summary>Identifies a bitmap-source-typed fallback target.</summary>
    public static readonly DependencyProperty FallbackBitmapProperty = DependencyProperty.Register(
        nameof(FallbackBitmap), typeof(BitmapSource), typeof(InspectionImageReceiver));

    /// <summary>Identifies a specifically typed converted-bitmap target.</summary>
    public static readonly DependencyProperty FallbackConvertedProperty = DependencyProperty.Register(
        nameof(FallbackConverted), typeof(ColorConvertedBitmap), typeof(InspectionImageReceiver));

    /// <summary>Gets or sets the image to inspect.</summary>
    public ImageSource? Picture { get; set; }

    /// <summary>Gets or sets an image through its bitmap base type.</summary>
    public BitmapSource? BitmapPicture { get; set; }

    /// <summary>Gets or sets an image through its converted bitmap type.</summary>
    public ColorConvertedBitmap? ConvertedPicture { get; set; }

    /// <summary>Gets or sets the image supplied by a template.</summary>
    public ImageSource? TemplatePicture { get => (ImageSource?)GetValue(TemplatePictureProperty); set => SetValue(TemplatePictureProperty, value); }

    /// <summary>Gets or sets the fallback as an object.</summary>
    public object? FallbackObject { get => GetValue(FallbackObjectProperty); set => SetValue(FallbackObjectProperty, value); }

    /// <summary>Gets or sets the fallback as an image source.</summary>
    public ImageSource? FallbackImage { get => (ImageSource?)GetValue(FallbackImageProperty); set => SetValue(FallbackImageProperty, value); }

    /// <summary>Gets or sets the fallback as a bitmap source.</summary>
    public BitmapSource? FallbackBitmap { get => (BitmapSource?)GetValue(FallbackBitmapProperty); set => SetValue(FallbackBitmapProperty, value); }

    /// <summary>Gets or sets a specifically typed converted bitmap.</summary>
    public ColorConvertedBitmap? FallbackConverted { get => (ColorConvertedBitmap?)GetValue(FallbackConvertedProperty); set => SetValue(FallbackConvertedProperty, value); }
}

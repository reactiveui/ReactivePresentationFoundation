// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Windows.Media.Imaging;

namespace System.Windows;

#nullable disable annotations

/// <summary>Creates a bitmap using a source image and external color profiles.</summary>
[MarkupExtensionReturnType(typeof(ColorConvertedBitmap))]
public class ColorConvertedBitmapExtension : MarkupExtension
{
    /// <summary>The image URI text.</summary>
    private readonly string _image;

    /// <summary>The source profile URI text.</summary>
    private readonly string _sourceProfile;

    /// <summary>The optional destination profile URI text.</summary>
    private readonly string _destinationProfile;

    /// <summary>Initializes a new instance of the <see cref="ColorConvertedBitmapExtension"/> class.</summary>
    public ColorConvertedBitmapExtension()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ColorConvertedBitmapExtension"/> class from its markup text.</summary>
    /// <param name="image">The image, source profile and optional destination profile URI text.</param>
    public ColorConvertedBitmapExtension(object image)
    {
        ArgumentNullException.ThrowIfNull(image);
        foreach (string token in ((string)image).Split(' '))
        {
            if (token.Length == 0)
            {
                continue;
            }

            if (_image is null)
            {
                _image = token;
            }
            else if (_sourceProfile is null)
            {
                _sourceProfile = token;
            }
            else if (_destinationProfile is null)
            {
                _destinationProfile = token;
            }
            else
            {
                throw new InvalidOperationException("The syntax for the ProfileImage markup is not correct.");
            }
        }
    }

    /// <summary>Loads and color-converts the image using the XAML URI context.</summary>
    /// <param name="serviceProvider">The markup extension services.</param>
    /// <returns>The color-converted bitmap.</returns>
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        if (_image is null)
        {
            throw new InvalidOperationException("The source image for the ProfileImage markup is not specified.");
        }

        if (_sourceProfile is null)
        {
            throw new InvalidOperationException("The source profile for the ProfileImage markup is not specified.");
        }

        if (serviceProvider.GetService(typeof(IUriContext)) is not IUriContext context)
        {
            throw new InvalidOperationException("The markup extension requires an IUriContext service.");
        }

        Uri baseUri = context.BaseUri;
        Uri imageUri = new(baseUri, _image);
        Uri sourceUri = new(baseUri, _sourceProfile);
        Uri destinationUri = _destinationProfile is null ? null : new(baseUri, _destinationProfile);
        var sourceContext = new ColorContext(sourceUri);
        var destinationContext = destinationUri is null ? new ColorContext(PixelFormats.Default) : new ColorContext(destinationUri);
        var image = new BitmapImage();
        image.BeginInit();
        image.UriSource = imageUri;
        image.CreateOptions = BitmapCreateOptions.IgnoreColorProfile | BitmapCreateOptions.IgnoreImageCache;
        image.CacheOption = BitmapCacheOption.None;
        image.EndInit();
        int width = image.PixelWidth;
        int height = image.PixelHeight;
        const int Channels = 4;
        var pixels = ColorConvertedBitmap.GetStraightPixels(image, width, height);
        var bitmap = BitmapSource.Create(width, height, image.DpiX, image.DpiY, PixelFormats.Bgra32, null, pixels, checked(width * Channels));
        return new ColorConvertedBitmap(bitmap, sourceContext, destinationContext, PixelFormats.Bgra32);
    }
}

#nullable restore annotations

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.0 BitmapSizeOptions.cs; source provenance is
// retained in validation/COHORTS.md (cohort BitmapSizeOptionsParityV552); license: third-party/dotnet-wpf/LICENSE.TXT.

#nullable disable

namespace System.Windows.Media.Imaging;

/// <summary>Specifies the dimensions and rotation of a bitmap.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1225", Justification = "The canonical WPF type is not sealed.")]
public class BitmapSizeOptions
{
    /// <summary>Provides localized bitmap size option messages.</summary>
    private static readonly System.Resources.ResourceManager s_resources = new(typeof(BitmapSizeOptions));

    /// <summary>Indicates whether the original aspect ratio is preserved.</summary>
    private bool _preservesAspectRatio;

    /// <summary>Stores the requested pixel width.</summary>
    private int _pixelWidth;

    /// <summary>Stores the requested pixel height.</summary>
    private int _pixelHeight;

    /// <summary>Stores the requested rotation.</summary>
    private Rotation _rotationAngle;

    /// <summary>Initializes a new instance of the <see cref="BitmapSizeOptions"/> class.</summary>
    private BitmapSizeOptions() { }

    /// <summary>Gets whether the original bitmap aspect ratio is preserved.</summary>
    /// <value>Whether the original bitmap aspect ratio is preserved.</value>
    public bool PreservesAspectRatio => _preservesAspectRatio;

    /// <summary>Gets the requested pixel width, or zero when unspecified.</summary>
    /// <value>The requested pixel width, or zero when unspecified.</value>
    public int PixelWidth => _pixelWidth;

    /// <summary>Gets the requested pixel height, or zero when unspecified.</summary>
    /// <value>The requested pixel height, or zero when unspecified.</value>
    public int PixelHeight => _pixelHeight;

    /// <summary>Gets the requested rotation.</summary>
    /// <value>The requested rotation.</value>
    public Rotation Rotation => _rotationAngle;

    /// <summary>Gets whether the options ask for a different size.</summary>
    internal bool DoesScale => _pixelWidth != 0 || _pixelHeight != 0;

    /// <summary>Creates options with no scaling or rotation.</summary>
    /// <returns>Options with no scaling or rotation.</returns>
    public static BitmapSizeOptions FromEmptyOptions() => new()
    {
        _preservesAspectRatio = true,
        _rotationAngle = Rotation.Rotate0,
    };

    /// <summary>Creates options that preserve aspect ratio at the specified height.</summary>
    /// <param name="pixelHeight">The positive height in pixels.</param>
    /// <returns>Options with the specified height and preserved aspect ratio.</returns>
    public static BitmapSizeOptions FromHeight(int pixelHeight)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelHeight);
        return new() { _preservesAspectRatio = true, _pixelHeight = pixelHeight, _rotationAngle = Rotation.Rotate0 };
    }

    /// <summary>Creates options that preserve aspect ratio at the specified width.</summary>
    /// <param name="pixelWidth">The positive width in pixels.</param>
    /// <returns>Options with the specified width and preserved aspect ratio.</returns>
    public static BitmapSizeOptions FromWidth(int pixelWidth)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelWidth);
        return new() { _preservesAspectRatio = true, _pixelWidth = pixelWidth, _rotationAngle = Rotation.Rotate0 };
    }

    /// <summary>Creates options that stretch the bitmap to the specified dimensions.</summary>
    /// <param name="pixelWidth">The positive width in pixels.</param>
    /// <param name="pixelHeight">The positive height in pixels.</param>
    /// <returns>Options with the specified width and height.</returns>
    public static BitmapSizeOptions FromWidthAndHeight(int pixelWidth, int pixelHeight)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelHeight);
        return new() { _preservesAspectRatio = false, _pixelWidth = pixelWidth, _pixelHeight = pixelHeight, _rotationAngle = Rotation.Rotate0 };
    }

    /// <summary>Creates options that rotate the bitmap without scaling.</summary>
    /// <param name="rotation">The rotation to apply.</param>
    /// <returns>Options with the specified rotation and no scaling.</returns>
    public static BitmapSizeOptions FromRotation(Rotation rotation)
    {
        if (rotation is not (Rotation.Rotate0 or Rotation.Rotate90 or Rotation.Rotate180 or Rotation.Rotate270))
        {
            ThrowInvalidRotation(rotation);
        }

        return new() { _preservesAspectRatio = true, _rotationAngle = rotation };
    }

    /// <summary>Gets the size that the options give a bitmap of a size.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="newWidth">Receives the new width in pixels.</param>
    /// <param name="newHeight">Receives the new height in pixels.</param>
    internal void GetScaledWidthAndHeight(int width, int height, out int newWidth, out int newHeight)
    {
        if (_pixelWidth == 0 && _pixelHeight != 0)
        {
            newWidth = (int)((long)_pixelHeight * width / height);
            newHeight = _pixelHeight;
        }
        else if (_pixelWidth != 0 && _pixelHeight == 0)
        {
            newWidth = _pixelWidth;
            newHeight = (int)((long)_pixelWidth * height / width);
        }
        else if (_pixelWidth != 0)
        {
            newWidth = _pixelWidth;
            newHeight = _pixelHeight;
        }
        else
        {
            newWidth = width;
            newHeight = height;
        }
    }

    /// <summary>Throws an exception for an unsupported bitmap rotation.</summary>
    /// <param name="rotation">The unsupported rotation.</param>
    /// <exception cref="ArgumentException">The rotation is not a supported bitmap rotation.</exception>
    [System.Diagnostics.CodeAnalysis.DoesNotReturn]
    private static void ThrowInvalidRotation(Rotation rotation) =>
        throw new ArgumentException(s_resources.GetString("Image_SizeOptionsAngle", System.Globalization.CultureInfo.CurrentUICulture), nameof(rotation));
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia;

/// <summary>Keeps the native image of a mutable writeable bitmap until its pixels change.</summary>
public sealed partial class SkiaVisualRenderer
{
    /// <summary>The kept native image of each drawn mutable writeable bitmap, for the lifetime of the bitmap.</summary>
    private static readonly ConditionalWeakTable<WriteableBitmap, KeptWriteableImage> WriteableImages = [];

    /// <summary>Gets the native image of a mutable writeable bitmap, uploading its pixels on the first draw and after they change.</summary>
    /// <param name="bitmap">The mutable bitmap.</param>
    /// <returns>The kept image, which the caller must not dispose.</returns>
    /// <remarks>Every change of the pixels of a writeable bitmap raises <see cref="Freezable.Changed"/>, which drops the image.</remarks>
    private static SKImage GetWriteableImage(WriteableBitmap bitmap) =>
        WriteableImages.GetValue(bitmap, static source => new(source)).Get(bitmap);

    /// <summary>The native image of one mutable writeable bitmap.</summary>
    private sealed class KeptWriteableImage
    {
        /// <summary>The image, or null until the next draw uploads the pixels.</summary>
        private SKImage? _image;

        /// <summary>Initializes a new instance of the <see cref="KeptWriteableImage"/> class.</summary>
        /// <param name="bitmap">The mutable bitmap.</param>
        internal KeptWriteableImage(WriteableBitmap bitmap) => bitmap.Changed += OnBitmapChanged;

        /// <summary>Gets the image, uploading the current pixels when there is none.</summary>
        /// <param name="bitmap">The mutable bitmap, drawn only on its own thread.</param>
        /// <returns>The image.</returns>
        internal SKImage Get(WriteableBitmap bitmap) => _image ??= CreateBitmapImage(bitmap);

        /// <summary>Drops the image of changed pixels; the bitmap's thread, which raises the change, is the only one that draws it.</summary>
        /// <param name="sender">The changed bitmap.</param>
        /// <param name="args">The event data.</param>
        private void OnBitmapChanged(object? sender, EventArgs args)
        {
            var image = _image;
            _image = null;
            image?.Dispose();
        }
    }
}

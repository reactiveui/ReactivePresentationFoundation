// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Defines the bitmap creation options dependency property.</summary>
public sealed partial class BitmapImage
{
    /// <summary>Identifies the bitmap creation options dependency property.</summary>
    public static readonly DependencyProperty CreateOptionsProperty = DependencyProperty.Register(
        nameof(CreateOptions),
        typeof(BitmapCreateOptions),
        typeof(BitmapImage),
        new UIPropertyMetadata(BitmapCreateOptions.None, OnCreateOptionsChanged, CoerceCreateOptions));

    /// <summary>Remembers the effective creation options.</summary>
    /// <param name="owner">The bitmap whose options changed.</param>
    /// <param name="args">The effective value change.</param>
    private static void OnCreateOptionsChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args) =>
        ((BitmapImage)owner)._createOptions = (BitmapCreateOptions)args.NewValue;

    /// <summary>Retains the effective options outside the initialization window.</summary>
    /// <param name="owner">The bitmap being initialized.</param>
    /// <param name="value">The proposed value.</param>
    /// <returns>The proposed or previously effective options.</returns>
    private static object CoerceCreateOptions(DependencyObject owner, object value)
    {
        var image = (BitmapImage)owner;
        return image._initializing || image._clearingCreateOptions ? value : image._createOptions;
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

#nullable disable annotations

/// <summary>Converts between deferred content and a XAML node reader.</summary>
public abstract class XamlDeferringLoader
{
    /// <summary>Initializes a new instance of the <see cref="XamlDeferringLoader"/> class.</summary>
    protected XamlDeferringLoader()
    {
    }

    /// <summary>Loads deferred content from the specified reader.</summary>
    /// <param name="xamlReader">The reader containing the deferred content.</param>
    /// <param name="serviceProvider">Services available while loading.</param>
    /// <returns>The loaded deferred content.</returns>
    public abstract object Load(XamlReader xamlReader, IServiceProvider serviceProvider);

    /// <summary>Creates a reader for the specified deferred content.</summary>
    /// <param name="value">The deferred content to save.</param>
    /// <param name="serviceProvider">Services available while saving.</param>
    /// <returns>A reader containing the deferred content.</returns>
    public abstract XamlReader Save(object value, IServiceProvider serviceProvider);
}

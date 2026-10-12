// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Describes an image in device independent units.</summary>
public class ImageSource
{
    /// <summary>Initializes a new instance of the <see cref="ImageSource"/> class.</summary>
    protected ImageSource()
    {
    }

    /// <summary>Gets the width.</summary>
    public double Width { get; protected set; }

    /// <summary>Gets the height.</summary>
    public double Height { get; protected set; }
}

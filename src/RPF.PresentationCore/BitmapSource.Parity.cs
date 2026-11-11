// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Site-of-origin check of <see cref="BitmapSource"/>.</summary>
public partial class BitmapSource
{
    /// <summary>Checks that the source's URI may be exposed; code access security does not exist on .NET, so every source passes.</summary>
    protected void CheckIfSiteOfOrigin()
    {
        // Code access security demands were removed from .NET; nothing to enforce.
    }
}

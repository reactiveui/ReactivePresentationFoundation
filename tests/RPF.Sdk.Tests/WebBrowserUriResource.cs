// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Provides a valid URI-typed XAML resource for compiler coverage.</summary>
public sealed class WebBrowserUriResource : Uri
{
    /// <summary>The URI used by compiler fixtures.</summary>
    private const string ResourceUri = "https://example.com";

    /// <summary>Initializes a new instance of the <see cref="WebBrowserUriResource"/> class.</summary>
    public WebBrowserUriResource()
        : base(ResourceUri, UriKind.RelativeOrAbsolute)
    {
    }
}

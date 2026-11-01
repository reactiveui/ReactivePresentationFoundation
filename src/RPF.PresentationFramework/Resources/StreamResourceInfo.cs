// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Resources;

#nullable disable annotations

/// <summary>Describes a resource stream and its content type.</summary>
public class StreamResourceInfo
{
    /// <summary>Initializes a new instance of the <see cref="StreamResourceInfo"/> class without a stream or content type.</summary>
    public StreamResourceInfo()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="StreamResourceInfo"/> class.</summary>
    /// <param name="stream">The resource stream.</param>
    /// <param name="contentType">The content type of the resource.</param>
    public StreamResourceInfo(Stream stream, string contentType)
    {
        Stream = stream;
        ContentType = contentType;
    }

    /// <summary>Gets the content type of the resource.</summary>
    public string ContentType { get; }

    /// <summary>Gets the resource stream.</summary>
    public Stream Stream { get; }
}

#nullable restore annotations

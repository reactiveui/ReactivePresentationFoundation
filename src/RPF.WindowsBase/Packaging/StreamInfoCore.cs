// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.IO.Packaging;

/// <summary>The shared state of one stream name. It is retired when the stream is deleted.</summary>
internal sealed class StreamInfoCore
{
    /// <summary>Initializes a new instance of the <see cref="StreamInfoCore"/> class.</summary>
    /// <param name="name">The stream name.</param>
    internal StreamInfoCore(string name)
    {
        Name = name;
    }

    /// <summary>Gets or sets the stream name. It is <see langword="null"/> once the stream has been deleted.</summary>
    internal string? Name { get; set; }

    /// <summary>Gets or sets the most recently exposed stream, which is closed when the stream is replaced or deleted.</summary>
    internal Stream? ExposedStream { get; set; }
}

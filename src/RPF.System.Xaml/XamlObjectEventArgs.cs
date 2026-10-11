// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Xaml;

#nullable disable annotations

/// <summary>Provides data about an object during XAML object initialization.</summary>
public class XamlObjectEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="XamlObjectEventArgs"/> class.</summary>
    /// <param name="instance">The object associated with the event.</param>
    /// <exception cref="ArgumentNullException"><paramref name="instance"/> is null.</exception>
    public XamlObjectEventArgs(object instance)
    {
        Instance = instance ?? throw new ArgumentNullException(nameof(instance));
    }

    /// <summary>Initializes a new instance of the <see cref="XamlObjectEventArgs"/> class with source information.</summary>
    /// <param name="instance">The object associated with the event.</param>
    /// <param name="sourceBamlUri">The source BAML URI of the object.</param>
    /// <param name="elementLineNumber">The line number of the object.</param>
    /// <param name="elementLinePosition">The position within the line of the object.</param>
    internal XamlObjectEventArgs(object instance, Uri sourceBamlUri, int elementLineNumber, int elementLinePosition)
        : this(instance)
    {
        SourceBamlUri = sourceBamlUri;
        ElementLineNumber = elementLineNumber;
        ElementLinePosition = elementLinePosition;
    }

    /// <summary>Gets the line number of the object.</summary>
    [SuppressMessage("Style", "RCS1170", Justification = "WPF exposes a private setter in the reflected property metadata.")]
    [SuppressMessage("Style", "SST2332", Justification = "WPF exposes a private setter in the reflected property metadata.")]
    public int ElementLineNumber { get; private set; }

    /// <summary>Gets the position within the line of the object.</summary>
    [SuppressMessage("Style", "RCS1170", Justification = "WPF exposes a private setter in the reflected property metadata.")]
    [SuppressMessage("Style", "SST2332", Justification = "WPF exposes a private setter in the reflected property metadata.")]
    public int ElementLinePosition { get; private set; }

    /// <summary>Gets the object associated with the event.</summary>
    [SuppressMessage("Style", "RCS1170", Justification = "WPF exposes a private setter in the reflected property metadata.")]
    [SuppressMessage("Style", "SST2332", Justification = "WPF exposes a private setter in the reflected property metadata.")]
    public object Instance { get; private set; }

    /// <summary>Gets the source BAML URI of the object.</summary>
    [SuppressMessage("Style", "RCS1170", Justification = "WPF exposes a private setter in the reflected property metadata.")]
    [SuppressMessage("Style", "SST2332", Justification = "WPF exposes a private setter in the reflected property metadata.")]
    public Uri SourceBamlUri { get; private set; }
}

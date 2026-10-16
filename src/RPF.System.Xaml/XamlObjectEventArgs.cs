// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

#nullable disable annotations

/// <summary>Provides data about an object during XAML object initialization.</summary>
public class XamlObjectEventArgs : EventArgs
{
    /// <summary>The object associated with the event.</summary>
    private readonly object _instance;

    /// <summary>Initializes a new instance of the <see cref="XamlObjectEventArgs"/> class.</summary>
    /// <param name="instance">The object associated with the event.</param>
    /// <exception cref="ArgumentNullException"><paramref name="instance"/> is null.</exception>
    public XamlObjectEventArgs(object instance)
    {
        ArgumentNullException.ThrowIfNull(instance);

        _instance = instance;
    }

    /// <summary>Gets the line number of the object.</summary>
    public int ElementLineNumber => 0;

    /// <summary>Gets the position within the line of the object.</summary>
    public int ElementLinePosition => 0;

    /// <summary>Gets the object associated with the event.</summary>
    public object Instance => _instance;

    /// <summary>Gets the source BAML URI of the object.</summary>
    public Uri SourceBamlUri => null;
}

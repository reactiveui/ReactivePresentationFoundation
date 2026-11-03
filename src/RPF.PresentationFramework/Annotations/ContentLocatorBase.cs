// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Annotations;

/// <summary>Describes a location in the content of a document, and is the base of the content locator types.</summary>
public abstract class ContentLocatorBase : INotifyPropertyChanged
{
    /// <summary>The handlers of the property changed event.</summary>
    private PropertyChangedEventHandler? _propertyChanged;

    /// <summary>Initializes a new instance of the <see cref="ContentLocatorBase"/> class.</summary>
    internal ContentLocatorBase()
    {
    }

    /// <summary>Raised when a property of the locator changes.</summary>
    event PropertyChangedEventHandler? INotifyPropertyChanged.PropertyChanged
    {
        add => _propertyChanged += value;
        remove => _propertyChanged -= value;
    }

    /// <summary>Creates a deep copy of the locator.</summary>
    /// <returns>The copy.</returns>
    public abstract object Clone();
}

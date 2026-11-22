// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using MS.Internal.Annotations;

namespace System.Windows.Annotations;

/// <summary>Describes a location in the content of a document, and is the base of the content locator types.</summary>
public abstract class ContentLocatorBase : INotifyPropertyChanged, IOwnedObject
{
    /// <summary>Whether a collection owns the object.</summary>
    private readonly OwnedState _ownedState = new();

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

    /// <summary>Gets or sets a value indicating whether a collection owns the locator.</summary>
    bool IOwnedObject.Owned
    {
        get => _ownedState.Owned;
        set => _ownedState.Owned = value;
    }

    /// <summary>Creates a deep copy of the locator.</summary>
    /// <returns>The copy.</returns>
    public abstract object Clone();

    /// <summary>Appends another locator or group onto the end of this one.</summary>
    /// <param name="other">The locator or group to append, or null.</param>
    /// <returns>This locator, or a group that holds the combinations.</returns>
    internal abstract ContentLocatorBase Merge(ContentLocatorBase? other);

    /// <summary>Reports that a property of the locator changed.</summary>
    /// <param name="name">The name of the property.</param>
    internal void FireLocatorChanged(string name) => _propertyChanged?.Invoke(this, new(name));
}

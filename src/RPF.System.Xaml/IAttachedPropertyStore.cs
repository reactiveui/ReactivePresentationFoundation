// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations
namespace System.Xaml;

/// <summary>Provides storage for attached properties on an object.</summary>
public interface IAttachedPropertyStore
{
    /// <summary>Gets the number of stored attached properties.</summary>
    int PropertyCount { get; }

    /// <summary>Copies stored properties to an array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The first destination index.</param>
    void CopyPropertiesTo(KeyValuePair<AttachableMemberIdentifier, object>[] array, int index);

    /// <summary>Removes an attached property.</summary>
    /// <param name="attachableMemberIdentifier">The property identifier.</param>
    /// <returns>Whether the property was removed.</returns>
    bool RemoveProperty(AttachableMemberIdentifier attachableMemberIdentifier);

    /// <summary>Stores an attached property value.</summary>
    /// <param name="attachableMemberIdentifier">The property identifier.</param>
    /// <param name="value">The property value.</param>
    void SetProperty(AttachableMemberIdentifier attachableMemberIdentifier, object value);

    /// <summary>Attempts to retrieve an attached property value.</summary>
    /// <param name="attachableMemberIdentifier">The property identifier.</param>
    /// <param name="value">Receives the property value.</param>
    /// <returns>Whether the property was found.</returns>
    bool TryGetProperty(AttachableMemberIdentifier attachableMemberIdentifier, out object value);
}

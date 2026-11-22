// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace MS.Internal.Annotations;

/// <summary>Holds whether a collection owns an object, for public types that implement <see cref="IOwnedObject"/> explicitly.</summary>
internal sealed class OwnedState
{
    /// <summary>Gets or sets a value indicating whether a collection owns the object.</summary>
    internal bool Owned { get; set; }
}

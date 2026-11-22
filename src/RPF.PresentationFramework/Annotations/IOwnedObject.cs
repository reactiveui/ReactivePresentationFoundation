// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/OwnedObject.cs.
namespace MS.Internal.Annotations;

/// <summary>Marks an object that can belong to at most one collection at a time.</summary>
internal interface IOwnedObject
{
    /// <summary>Gets or sets a value indicating whether a collection owns the object.</summary>
    bool Owned { get; set; }
}

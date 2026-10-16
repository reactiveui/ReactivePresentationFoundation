// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

/// <summary>Supplies the root object of the current markup or object graph.</summary>
public interface IRootObjectProvider
{
    /// <summary>Gets the root object reported by the current service context.</summary>
#nullable disable annotations
    object RootObject { get; }
#nullable restore annotations
}

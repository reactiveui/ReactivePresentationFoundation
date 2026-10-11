// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.WindowsBase.Tests.XamlNsRegistered;

/// <summary>A generic type that the registered manifest lists as an open definition.</summary>
/// <typeparam name="T">The item type.</typeparam>
public sealed class RegisteredBeta<T>
{
    /// <summary>Gets or sets an item.</summary>
    public T? Item { get; set; }
}

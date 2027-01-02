// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>A resource key that a public static property holds, so that XAML can name it through that property.</summary>
internal interface IStaticMemberKey
{
    /// <summary>Gets the type whose static property holds the key. The text form of the key names the property.</summary>
    Type OwnerType { get; }
}

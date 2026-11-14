// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>
/// A resource key that stands for a value of the system, such as a system color. Resource lookup ends with these keys, after the
/// element tree and the application resources, as in WPF.
/// </summary>
internal interface ISystemResourceKey
{
    /// <summary>Gets the current value of the system resource.</summary>
    object Resource { get; }
}

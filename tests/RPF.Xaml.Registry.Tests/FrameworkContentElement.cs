// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Minimal content-element context contract for registration validation.</summary>
public class FrameworkContentElement
{
    /// <summary>Gets or sets the data context.</summary>
    public object? DataContext { get; set; }
}

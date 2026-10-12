// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides named, parented nonvisual framework content.</summary>
public class FrameworkContentElement : ContentElement
{
    /// <summary>Gets or sets the content name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets the owning content element.</summary>
    public DependencyObject? Parent { get; internal set; }
}

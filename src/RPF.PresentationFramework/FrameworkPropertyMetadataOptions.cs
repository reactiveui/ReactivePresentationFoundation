// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Describes property behavior used by framework elements.</summary>
[Flags]
public enum FrameworkPropertyMetadataOptions
{
    /// <summary>Uses the default behavior.</summary>
    None = 0,
    /// <summary>Inherits effective values through the element tree.</summary>
    Inherits = 32,
    /// <summary>Uses two-way binding by default.</summary>
    BindsTwoWayByDefault = 256
}

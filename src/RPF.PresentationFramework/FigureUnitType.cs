// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Specifies the reference used to size a figure.</summary>
public enum FigureUnitType
{
    /// <summary>Sizes the figure automatically.</summary>
    Auto,
    /// <summary>Uses device independent pixels.</summary>
    Pixel,
    /// <summary>Uses text columns.</summary>
    Column,
    /// <summary>Uses a fraction of the content area.</summary>
    Content,
    /// <summary>Uses a fraction of the page.</summary>
    Page,
}

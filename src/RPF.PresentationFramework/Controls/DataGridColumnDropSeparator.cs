// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/DataGridColumnDropSeparator.cs.

using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

/// <summary>The separator that marks where a dragged column header is dropped.</summary>
internal sealed class DataGridColumnDropSeparator : Separator
{
    /// <summary>Stores the width of the separator when none is set.</summary>
    private const double DefaultWidth = 2.0;

    /// <summary>Initializes static members of the <see cref="DataGridColumnDropSeparator"/> class.</summary>
    static DataGridColumnDropSeparator()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(DataGridColumnDropSeparator), new FrameworkPropertyMetadata(DataGridColumnHeader.ColumnHeaderDropSeparatorStyleKey));
        WidthProperty.OverrideMetadata(typeof(DataGridColumnDropSeparator), new FrameworkPropertyMetadata(double.NaN, null, CoerceWidth));
        HeightProperty.OverrideMetadata(typeof(DataGridColumnDropSeparator), new FrameworkPropertyMetadata(double.NaN, null, CoerceHeight));
    }

    /// <summary>Gets or sets the header whose height the separator takes when it has none.</summary>
    internal DataGridColumnHeader? ReferenceHeader { get; set; }

    /// <summary>Gives the separator a width of two units when it has none.</summary>
    /// <param name="d">The separator.</param>
    /// <param name="baseValue">The width that was set.</param>
    /// <returns>The effective width.</returns>
    private static object CoerceWidth(DependencyObject d, object? baseValue) => baseValue is double width && double.IsNaN(width) ? DefaultWidth : baseValue!;

    /// <summary>Gives the separator the height of the reference header when it has none.</summary>
    /// <param name="d">The separator.</param>
    /// <param name="baseValue">The height that was set.</param>
    /// <returns>The effective height.</returns>
    private static object CoerceHeight(DependencyObject d, object? baseValue) =>
        baseValue is double height && double.IsNaN(height) && ((DataGridColumnDropSeparator)d).ReferenceHeader is { } header ? header.ActualHeight : baseValue!;
}

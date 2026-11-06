// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

/// <summary>Provides a global-namespace XAML-mapped property owner.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2312", Justification = "WPF permits presentation mappings to the global CLR namespace, which this fixture must exercise.")]
public sealed class PathNamespaceGlobal : DependencyObject
{
    /// <summary>Identifies the fixture property.</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(string), typeof(PathNamespaceGlobal));
}

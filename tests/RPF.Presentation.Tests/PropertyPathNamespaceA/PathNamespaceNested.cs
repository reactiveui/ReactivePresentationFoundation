// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests.PropertyPathNamespaceA;

/// <summary>Contains a private nested mapped type.</summary>
public static class PathNamespaceNested
{
    /// <summary>Creates the nested fixture without exposing its type.</summary>
    /// <returns>The fixture instance.</returns>
    public static object CreateHidden() => new Hidden();

    /// <summary>Provides a private nested owner that WPF does not resolve.</summary>
    private sealed class Hidden : DependencyObject
    {
        /// <summary>Identifies the fixture property.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(string), typeof(Hidden));
    }
}

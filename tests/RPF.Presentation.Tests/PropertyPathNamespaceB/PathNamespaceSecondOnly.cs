// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests.PropertyPathNamespaceB;

/// <summary>Provides an XML-mapped property-path owner.</summary>
public sealed class PathNamespaceSecondOnly : DependencyObject
{
    /// <summary>Identifies the fixture property.</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(string), typeof(PathNamespaceSecondOnly));
}

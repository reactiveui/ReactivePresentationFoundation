// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides a policy for layout effects of computed property changes.</summary>
public partial class FrameworkElement
{
    /// <summary>Determines whether an effective property change needs measurement invalidation.</summary>
    /// <param name="change">The effective property change.</param>
    /// <returns>Whether measurement should be invalidated.</returns>
    internal virtual bool ShouldInvalidatePropertyMeasure(DependencyPropertyChangedEventArgs change) => true;
}

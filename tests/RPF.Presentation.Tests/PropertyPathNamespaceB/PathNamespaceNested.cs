// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests.PropertyPathNamespaceB;

/// <summary>Contains a public candidate after a private candidate in another mapping.</summary>
public static class PathNamespaceNested
{
    /// <summary>Provides the later public owner.</summary>
    public sealed class Hidden : DependencyObject
    {
        /// <summary>Identifies the fixture property.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(string), typeof(Hidden));
    }
}

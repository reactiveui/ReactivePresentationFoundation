// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides style serialization behavior for framework content.</summary>
public partial class FrameworkContentElement
{
    /// <summary>Reports whether the locally supplied style should be serialized.</summary>
    /// <returns>Whether the style has a local value or expression.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeStyle() => !ReferenceEquals(ReadLocalValue(StyleProperty), DependencyProperty.UnsetValue);
}

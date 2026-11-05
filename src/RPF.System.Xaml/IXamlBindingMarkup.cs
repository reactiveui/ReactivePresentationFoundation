// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Xaml;

/// <summary>Identifies the target expression installed by binding markup.</summary>
internal interface IXamlBindingMarkup
{
    /// <summary>Checks whether the returned expression belongs to the destination.</summary>
    /// <param name="value">The returned value.</param>
    /// <param name="target">The destination object.</param>
    /// <param name="property">The destination property.</param>
    /// <returns>Whether the returned expression identifies the destination.</returns>
    bool IsInstalledExpression(object value, object target, object property);
}

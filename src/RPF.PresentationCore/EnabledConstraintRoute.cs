// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Retains the precise captured route for one actual child identity.</summary>
/// <param name="Node">The captured child identity.</param>
/// <param name="IsCurrent">Checks the precise captured route without callbacks.</param>
internal readonly record struct EnabledConstraintRoute(DependencyObject Node, Func<bool> IsCurrent);

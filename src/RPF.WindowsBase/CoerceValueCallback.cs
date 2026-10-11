// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Determines the effective dependency-property value from its requested value.</summary>
/// <param name="d">The property owner.</param>
/// <param name="baseValue">The requested value.</param>
/// <returns>The effective value.</returns>
#nullable disable annotations
public delegate object CoerceValueCallback(DependencyObject d, object baseValue);
#nullable restore annotations

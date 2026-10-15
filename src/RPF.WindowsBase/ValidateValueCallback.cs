// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Determines whether a requested dependency-property value is valid.</summary>
/// <param name="value">The requested value.</param>
/// <returns>Whether the value is valid.</returns>
#nullable disable annotations
public delegate bool ValidateValueCallback(object value);
#nullable restore annotations

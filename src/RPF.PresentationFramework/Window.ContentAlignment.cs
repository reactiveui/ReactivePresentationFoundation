// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Preserves the portable window's stretching default content surface.</summary>
public partial class Window
{
    /// <summary>Gets whether the window's default client presenter consumes owner content alignment.</summary>
    internal override bool UsesDefaultContentAlignment => false;
}

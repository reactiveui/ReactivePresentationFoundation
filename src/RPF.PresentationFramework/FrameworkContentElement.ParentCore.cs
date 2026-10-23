// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
namespace System.Windows;

/// <summary>Provides the overridable logical parent used by UI ancestry lookup.</summary>
public partial class FrameworkContentElement
{
    /// <summary>Gets the logical parent used to traverse the UI element tree.</summary>
    /// <returns>The logical parent, or null when this element has no parent.</returns>
#nullable disable annotations
    protected internal override DependencyObject GetUIParentCore() => Parent;
#nullable restore annotations
}

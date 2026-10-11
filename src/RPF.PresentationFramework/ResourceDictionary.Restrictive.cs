// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d, ResourceDictionary.cs and WpfXamlLoader.cs.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
namespace System.Windows;

/// <summary>Retains trusted restrictive-reader provenance for dictionaries created during loading.</summary>
public partial class ResourceDictionary
{
    /// <summary>Gets or sets whether source loading must preserve the originating restrictive reader policy.</summary>
    internal bool IsUnsafe { get; set; }
}

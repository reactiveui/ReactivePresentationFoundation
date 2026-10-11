// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Exact resource values are adapted from dotnet/wpf v10.0.13, commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
using System.Globalization;
using System.Resources;

namespace System.Windows;

#nullable disable annotations

/// <summary>Supplies the canonical localized empty-format diagnostic.</summary>
internal static class DataFormatResources
{
    /// <summary>Loads the neutral diagnostic and retained satellite resources.</summary>
    private static readonly ResourceManager _resources = new(typeof(DataFormatResources));

    /// <summary>Gets the diagnostic for an empty data-format name.</summary>
    internal static string DataObject_EmptyFormatNotAllowed =>
        _resources.GetString(nameof(DataObject_EmptyFormatNotAllowed), CultureInfo.CurrentUICulture);
}

#nullable restore annotations

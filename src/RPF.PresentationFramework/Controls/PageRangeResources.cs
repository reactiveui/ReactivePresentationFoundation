// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Globalization;
using System.Resources;

namespace System.Windows.Controls;

/// <summary>Provides the canonical localized page range template.</summary>
internal static class PageRangeResources
{
    /// <summary>Loads page range templates from the neutral and satellite resources.</summary>
    private static readonly ResourceManager _resources = new(typeof(PageRangeResources));

    /// <summary>Gets the template in the current user interface culture.</summary>
    internal static string PrintDialogPageRange => _resources.GetString(nameof(PrintDialogPageRange), CultureInfo.CurrentUICulture)!;
}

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

/// <summary>Supplies the canonical localized invalid-drag-action diagnostic.</summary>
internal static class QueryContinueDragEventArgsResources
{
    /// <summary>Loads the neutral diagnostic and retained satellite resources.</summary>
    private static readonly ResourceManager _resources = new(typeof(QueryContinueDragEventArgsResources));

    /// <summary>Gets the diagnostic for an undefined drag action.</summary>
    internal static string DragDrop_DragActionInvalid =>
        _resources.GetString(nameof(DragDrop_DragActionInvalid), CultureInfo.CurrentUICulture);

    /// <summary>Formats a localized diagnostic using the current formatting culture.</summary>
    /// <param name="format">The localized composite format.</param>
    /// <param name="args">The values to insert.</param>
    /// <returns>The formatted diagnostic.</returns>
    internal static string Format(string format, params object[] args) =>
        string.Format(CultureInfo.CurrentCulture, format, args);
}

#nullable restore annotations

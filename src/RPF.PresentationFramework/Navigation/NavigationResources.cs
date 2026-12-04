// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Globalization;
using System.Resources;

namespace System.Windows.Navigation;

/// <summary>Provides the localized strings of the navigation journal.</summary>
internal static class NavigationResources
{
    /// <summary>Loads the strings from the neutral and satellite resources.</summary>
    private static readonly ResourceManager _resources = new(typeof(NavigationResources));

    /// <summary>Gets the name of a journal entry that has no title and no address, in the current user interface culture.</summary>
    internal static string Untitled => _resources.GetString(nameof(Untitled), CultureInfo.CurrentUICulture)!;
}

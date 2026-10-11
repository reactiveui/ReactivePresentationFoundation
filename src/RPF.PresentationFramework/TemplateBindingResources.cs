// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Resources;

namespace System.Windows;

/// <summary>Supplies the template binding diagnostics.</summary>
internal static class TemplateBindingResources
{
    /// <summary>The resource manager for the diagnostic templates.</summary>
    private static readonly ResourceManager _resources = new(typeof(TemplateBindingResources));

    /// <summary>Gets a template in the current user interface culture.</summary>
    /// <param name="key">The resource identifier.</param>
    /// <returns>The localized template.</returns>
    internal static string GetString(string key) => _resources.GetString(key, CultureInfo.CurrentUICulture)!;

    /// <summary>Formats a template in the current formatting culture.</summary>
    /// <param name="key">The resource identifier.</param>
    /// <param name="args">The format arguments.</param>
    /// <returns>The formatted diagnostic.</returns>
    internal static string Format(string key, params object[] args) => string.Format(CultureInfo.CurrentCulture, GetString(key), args);
}

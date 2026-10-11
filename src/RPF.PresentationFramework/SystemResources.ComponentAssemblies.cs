// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Loads the theme assemblies that a resource dictionary source names, as the resource loader of WPF loads the assembly of a component URI.</summary>
internal static partial class SystemResources
{
    /// <summary>The part of a component URI that follows the assembly name.</summary>
    private const string ComponentMarker = ";component/";

    /// <summary>The start of the name of every theme assembly of PresentationFramework.</summary>
    private const string ThemeAssemblyPrefix = "PresentationFramework.";

    /// <summary>
    /// Loads the assembly that a source of the form /PresentationFramework.Aero;component/themes/Aero.NormalColor.xaml or
    /// pack://application:,,,/PresentationFramework.Aero;component/themes/Aero.NormalColor.xaml names, when it is a theme assembly of
    /// PresentationFramework. The provider of the assembly registers the dictionaries that sources of this kind load. No other assembly
    /// is loaded by a source.
    /// </summary>
    /// <param name="source">The source of a resource dictionary.</param>
    /// <returns>Whether the assembly was loaded and asked for its dictionaries by this call.</returns>
    internal static bool TryLoadThemeAssembly(Uri source)
    {
        var text = source.OriginalString;
        var marker = text.IndexOf(ComponentMarker, StringComparison.OrdinalIgnoreCase);
        if (marker <= 0)
        {
            return false;
        }

        var name = text[(text.LastIndexOf('/', marker - 1) + 1)..marker];
        if (!name.StartsWith(ThemeAssemblyPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        lock (ThemeDictionaryLock)
        {
            ApplyPendingRegistrations();
            return LoadAssembly(name, typeof(SystemResources).Assembly);
        }
    }
}

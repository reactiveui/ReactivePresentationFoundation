// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/SystemResources.cs.
using System.Reflection;

namespace System.Windows;

/// <content>Keeps the theme dictionary and the generic dictionary of one assembly.</content>
internal static partial class SystemResources
{
    /// <summary>
    /// The theme and generic dictionaries of one assembly. Where they are comes from the <see cref="ThemeInfoAttribute"/> of the
    /// assembly; the theme dictionaries of PresentationFramework are in the theme assembly of the current theme, such as
    /// PresentationFramework.Aero2. All members are used under the lock of the dictionaries.
    /// </summary>
    private sealed class ResourceDictionaries
    {
        /// <summary>The assembly the dictionaries belong to.</summary>
        private readonly Assembly _assembly;

        /// <summary>The simple name of the assembly.</summary>
        private readonly string _assemblyName;

        /// <summary>The theme dictionary, once loaded.</summary>
        private ResourceDictionary? _themedDictionary;

        /// <summary>The generic dictionary, once loaded.</summary>
        private ResourceDictionary? _genericDictionary;

        /// <summary>Whether the theme dictionary was loaded, or found missing.</summary>
        private bool _themedLoaded;

        /// <summary>Whether the generic dictionary was loaded, or found missing.</summary>
        private bool _genericLoaded;

        /// <summary>Whether a dictionary of this assembly is being created, which ends a lookup that the creation itself starts.</summary>
        private bool _preventReEnter;

        /// <summary>Whether the locations were read from the assembly.</summary>
        private bool _locationsLoaded;

        /// <summary>Where the theme dictionaries are.</summary>
        private ResourceDictionaryLocation _themedLocation;

        /// <summary>Where the generic dictionary is.</summary>
        private ResourceDictionaryLocation _genericLocation;

        /// <summary>Initializes a new instance of the <see cref="ResourceDictionaries"/> class.</summary>
        /// <param name="assembly">The assembly the dictionaries belong to.</param>
        internal ResourceDictionaries(Assembly assembly)
        {
            _assembly = assembly;
            _assemblyName = assembly.GetName().Name ?? string.Empty;
            if (ReferenceEquals(assembly, typeof(Documents.PresentationUIStyleResources).Assembly))
            {
                // WPF marks PresentationUI with ThemeInfo(None, SourceAssembly); the assembly cannot name the attribute, which PresentationFramework owns.
                _themedLocation = ResourceDictionaryLocation.None;
                _genericLocation = ResourceDictionaryLocation.SourceAssembly;
                _locationsLoaded = true;
                return;
            }

            if (!ReferenceEquals(assembly, typeof(SystemResources).Assembly))
            {
                return;
            }

            _assemblyName = PresentationFrameworkName;
            _genericLoaded = true;
            _genericLocation = ResourceDictionaryLocation.None;
            _themedLocation = ResourceDictionaryLocation.ExternalAssembly;
            _locationsLoaded = true;
        }

        /// <summary>Forgets the theme dictionary, which is loaded again for the current theme.</summary>
        internal void ClearThemedDictionary()
        {
            _themedLoaded = false;
            _themedDictionary = null;
        }

        /// <summary>Forgets the generic dictionary, which is loaded again with the next lookup.</summary>
        internal void ClearGenericDictionary()
        {
            if (ReferenceEquals(_assembly, typeof(SystemResources).Assembly))
            {
                return;
            }

            _genericLoaded = false;
            _genericDictionary = null;
        }

        /// <summary>Loads the theme dictionary of the current theme, or the classic one when the assembly has no dictionary for it.</summary>
        /// <returns>The dictionary, or null.</returns>
        internal ResourceDictionary? LoadThemedDictionary()
        {
            if (_themedLoaded)
            {
                return _themedDictionary;
            }

            LoadDictionaryLocations();
            if (_preventReEnter || _themedLocation == ResourceDictionaryLocation.None)
            {
                return null;
            }

            _preventReEnter = true;
            try
            {
                _themedDictionary = LoadThemedDictionaryCore();
                _themedLoaded = true;
                return _themedDictionary;
            }
            finally
            {
                _preventReEnter = false;
            }
        }

        /// <summary>Loads the generic dictionary.</summary>
        /// <returns>The dictionary, or null.</returns>
        internal ResourceDictionary? LoadGenericDictionary()
        {
            if (_genericLoaded)
            {
                return _genericDictionary;
            }

            LoadDictionaryLocations();
            if (_preventReEnter || _genericLocation == ResourceDictionaryLocation.None)
            {
                return null;
            }

            _preventReEnter = true;
            try
            {
                _genericDictionary = _genericLocation == ResourceDictionaryLocation.ExternalAssembly
                    ? LoadDictionary(ExternalAssemblyName(GenericAssemblySuffix), GenericResourceName, _assembly)
                    : LoadDictionary(_assemblyName, GenericResourceName, _assembly);
                _genericLoaded = true;
                return _genericDictionary;
            }
            finally
            {
                _preventReEnter = false;
            }
        }

        /// <summary>Loads the theme dictionary from where the assembly declares it, falling back to the classic one as WPF does.</summary>
        /// <returns>The dictionary, or null.</returns>
        private ResourceDictionary? LoadThemedDictionaryCore()
        {
            var resourceName = UxThemeWrapper.ThemedResourceName;
            var external = _themedLocation == ResourceDictionaryLocation.ExternalAssembly;
            var dictionary = external
                ? LoadDictionary(ExternalAssemblyName(UxThemeWrapper.ThemeName), resourceName, _assembly)
                : LoadDictionary(_assemblyName, resourceName, _assembly)
                    ?? LoadDictionary(ExternalAssemblyName(UxThemeWrapper.ThemeName), resourceName, _assembly);
            if (dictionary is null && UxThemeWrapper.IsActive)
            {
                dictionary = external
                    ? LoadDictionary(ExternalAssemblyName(UxThemeWrapper.ClassicThemeName), ClassicResourceName, _assembly)
                    : LoadDictionary(_assemblyName, ClassicResourceName, _assembly);
            }

            if (dictionary is not null || !ReferenceEquals(_assembly, typeof(SystemResources).Assembly))
            {
                return dictionary;
            }

            // Until every theme assembly has its dictionaries, the controls keep the look of the default theme rather than having none.
            var defaultResourceName = $"themes/{UxThemeWrapper.DefaultThemeName.ToLowerInvariant()}.{UxThemeWrapper.DefaultThemeColor.ToLowerInvariant()}";
            return LoadDictionary(ExternalAssemblyName(UxThemeWrapper.DefaultThemeName), defaultResourceName, _assembly);
        }

        /// <summary>Reads where the dictionaries of the assembly are.</summary>
        private void LoadDictionaryLocations()
        {
            if (_locationsLoaded)
            {
                return;
            }

            var locations = _assembly.GetCustomAttribute<ThemeInfoAttribute>();
            _themedLocation = locations?.ThemeDictionaryLocation ?? ResourceDictionaryLocation.None;
            _genericLocation = locations?.GenericDictionaryLocation ?? ResourceDictionaryLocation.None;
            _locationsLoaded = true;
        }

        /// <summary>Gets the name of the assembly that holds a dictionary of this assembly, such as PresentationFramework.Aero2.</summary>
        /// <param name="suffix">The theme name, classic or generic.</param>
        /// <returns>The assembly name.</returns>
        private string ExternalAssemblyName(string suffix) => $"{_assemblyName}.{suffix}";
    }
}

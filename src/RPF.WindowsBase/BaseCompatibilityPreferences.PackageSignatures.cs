// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Configuration;
using System.Runtime.Versioning;
using Microsoft.Win32;

namespace System.Windows;

/// <summary>Holds process-wide compatibility preferences for package signing.</summary>
public static partial class BaseCompatibilityPreferences
{
    /// <summary>Gets or sets whether package signature methods match their part digest methods.</summary>
    internal static bool MatchPackageSignatureMethodToPackagePartDigestMethod
    {
        get => PackageSignaturePreference.MatchDigestMethod;
        set => PackageSignaturePreference.MatchDigestMethod = value;
    }

    /// <summary>Reads the WPF package signature compatibility setting.</summary>
    internal static class PackageSignaturePreference
    {
        /// <summary>The application setting and registry value name.</summary>
        private const string SettingName = "MatchPackageSignatureMethodToPackagePartDigestMethod";

        /// <summary>The current-user registry key containing packaging settings.</summary>
        private const string RegistryPath = @"Software\Microsoft\Avalon.Packaging\";

        /// <summary>Gets or sets the preference initialized by the first signing operation.</summary>
        internal static bool MatchDigestMethod { get; set; } = Read();

        /// <summary>Reads the application setting and, on Windows, the current-user registry setting.</summary>
        /// <returns>The configured preference, or true when no valid setting exists.</returns>
        internal static bool Read() => Read(ReadAppSetting, OperatingSystem.IsWindows() ? ReadRegistry : null);

        /// <summary>Resolves the preference using independently supplied configuration readers.</summary>
        /// <param name="readAppSetting">Reads the application setting.</param>
        /// <param name="readRegistry">Reads a registry DWORD, or null when unavailable.</param>
        /// <returns>The configured preference, or true when no valid setting exists.</returns>
        internal static bool Read(Func<string?> readAppSetting, Func<int?>? readRegistry)
        {
            string? setting = null;
            try
            {
                setting = readAppSetting();
            }
            catch (ConfigurationErrorsException)
            {
                // WPF ignores invalid application configuration and tries the registry.
            }

            if (bool.TryParse(setting, out var value))
            {
                return value;
            }

            try
            {
                var registryValue = readRegistry?.Invoke();
                return registryValue is null || registryValue == 1;
            }
            catch
            {
                // WPF ignores registry access and value errors and keeps the default.
                return true;
            }
        }

        /// <summary>Reads the setting from the application configuration.</summary>
        /// <returns>The setting, if present.</returns>
        private static string? ReadAppSetting() => ConfigurationManager.AppSettings[SettingName];

        /// <summary>Reads the Windows current-user registry DWORD.</summary>
        /// <returns>The DWORD, or null when absent or of another kind.</returns>
        [SupportedOSPlatform("windows")]
        private static int? ReadRegistry()
        {
            using var key = Registry.CurrentUser.OpenSubKey(RegistryPath, RegistryKeyPermissionCheck.ReadSubTree);
            return key is not null && key.GetValueKind(SettingName) == RegistryValueKind.DWord ? (int?)key.GetValue(SettingName) : null;
        }
    }
}

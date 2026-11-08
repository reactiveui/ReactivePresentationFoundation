// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using ReflectionAssembly = System.Reflection.Assembly;

namespace System.Windows.Media;

/// <summary>Resolves the assembly identity encoded in an application component URI.</summary>
internal static class ApplicationComponentAssembly
{
    /// <summary>Parses and resolves a component assembly identity.</summary>
    /// <param name="component">The first application part segment.</param>
    /// <returns>The component assembly.</returns>
    internal static ReflectionAssembly Resolve(string component)
    {
        const int MinimumParts = 2;
        const int MaximumParts = 4;
        string[] parts = component.Split(';');
        if (parts.Length is < MinimumParts or > MaximumParts)
        {
            throw new UriFormatException("The component URI has an invalid assembly segment.");
        }

        var (version, key) = ParseQualifiers(parts);
        var requested = new AssemblyName(Uri.UnescapeDataString(parts[0])) { CultureInfo = CultureInfo.InvariantCulture };
        if (version.Length != 0)
        {
            requested.Version = new(version);
        }

        if (key.Length != 0)
        {
            requested.SetPublicKeyToken(ParseKey(key));
        }

        return FindLoaded(requested) ?? ReflectionAssembly.Load(requested);
    }

    /// <summary>Extracts optional version and public-key-token qualifiers.</summary>
    /// <param name="parts">The component segment parts.</param>
    /// <returns>The version and token text.</returns>
    private static (string Version, string Key) ParseQualifiers(string[] parts)
    {
        string version = string.Empty;
        string key = string.Empty;
        for (int index = 1; index < parts.Length - 1; index++)
        {
            string part = parts[index];
            if (part.StartsWith('v') || part.StartsWith('V'))
            {
                if (version.Length != 0)
                {
                    throw new UriFormatException("The component URI contains multiple assembly versions.");
                }

                version = part[1..];
            }
            else
            {
                if (key.Length != 0)
                {
                    throw new UriFormatException("The component URI contains multiple assembly keys.");
                }

                key = part;
            }
        }

        return (version, key);
    }

    /// <summary>Parses hexadecimal token pairs, ignoring an incomplete trailing pair as WPF does.</summary>
    /// <param name="key">The public key token text.</param>
    /// <returns>The token bytes.</returns>
    private static byte[] ParseKey(string key)
    {
        const int HexDigitsPerByte = 2;
        byte[] token = new byte[key.Length / HexDigitsPerByte];
        for (int index = 0; index < token.Length; index++)
        {
            token[index] = byte.Parse(key.AsSpan(index * HexDigitsPerByte, HexDigitsPerByte), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        }

        return token;
    }

    /// <summary>Searches loaded assemblies using WPF's identity checks.</summary>
    /// <param name="requested">The requested identity.</param>
    /// <returns>The loaded assembly, if any.</returns>
    private static ReflectionAssembly? FindLoaded(AssemblyName requested)
    {
        ReflectionAssembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
        byte[]? token = requested.GetPublicKeyToken();
        for (int index = assemblies.Length - 1; index >= 0; index--)
        {
            var candidate = assemblies[index].GetName();
            if (Matches(candidate, requested, token))
            {
                return assemblies[index];
            }
        }

        return null;
    }

    /// <summary>Checks a loaded assembly against the requested identity.</summary>
    /// <param name="candidate">The loaded assembly identity.</param>
    /// <param name="requested">The requested identity.</param>
    /// <param name="token">The optional requested public key token.</param>
    /// <returns>Whether the identities match.</returns>
    private static bool Matches(AssemblyName candidate, AssemblyName requested, byte[]? token) =>
        CultureInfo.InvariantCulture.CompareInfo.Compare(candidate.Name, requested.Name, CompareOptions.IgnoreCase) == 0 &&
        requested.Version?.Equals(candidate.Version) != false &&
        requested.CultureInfo?.Equals(candidate.CultureInfo) != false &&
        (token is null || CryptographicOperations.FixedTimeEquals(token, candidate.GetPublicKeyToken()));
}

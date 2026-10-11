// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;

namespace System.Windows.Documents.Serialization;

/// <summary>Selects the serializer metadata store appropriate to the current operating system.</summary>
internal static class SerializerCatalog
{
    /// <summary>Creates the platform's default persistent metadata store without reading registrations.</summary>
    /// <returns>The WPF machine-wide registry store on Windows, or the per-user portable store elsewhere.</returns>
    internal static ISerializerCatalog CreateDefault() => OperatingSystem.IsWindows()
        ? new RegistrySerializerCatalog(Registry.LocalMachine, RegistrySerializerCatalog.DefaultRegistryPath)
        : new PortableSerializerCatalog(PortableSerializerCatalog.DefaultPath);
}

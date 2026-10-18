// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

internal static class BaselineGuard
{
    // Read-only capture of the actual existing eight physical baseline assemblies.
    // This is a baseline identity guard; candidate hashes are sealed independently.
    private static readonly Dictionary<string, string> Expected = new(StringComparer.Ordinal)
    {
        ["PresentationFramework.dll"] = "256a6829e660e64f544c0d12f6ba2422308c4a1265fb62f16bb4ea5ac87ac018",
        ["PresentationCore.dll"] = "e5f005c5c5cb19e1121eb2b89bdbdf5c64357646354b279e9a23fec77086f9fc",
        ["WindowsBase.dll"] = "c1b4bf2d41395630904f373e0f2adc6b059a439715680a5d8f2ef783323bc606",
        ["RPF.WindowsBase.dll"] = "5964fc2c959efbd07ad6ee58ec00d01036f000a45d7579c4d190dd4d8c12778c",
        ["RPF.Core.dll"] = "d94f970fe85e4cc07ebef454dfcae56fc3fc41afe8a7f4983257f48cf7a1138c",
        ["System.Xaml.dll"] = "b20e73c0938602cfdc7bf36210f39b586994fa492ead07f1511091c1592187b2",
        ["ReactiveUI.Primitives.dll"] = "be645d1a548dcac7ddbce248ab61555499f3345f1ae7404610ec28e19215ce4f",
        ["AngleSharp.dll"] = "3b957dcbc83e406e32268f8d4ab1fe069691b11ca32823168e751a192812cfc6",
    };

    internal static void Verify(string directory)
    {
        var results = Expected.Select(pair =>
        {
            var path = Path.GetFullPath(Path.Combine(directory, pair.Key));
            var hash = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
            if (hash != pair.Value) throw new InvalidDataException("Actual baseline assembly hash mismatch: " + path);
            var identity = AssemblyName.GetAssemblyName(path);
            if (identity.Name != Path.GetFileNameWithoutExtension(pair.Key)) throw new InvalidDataException("Baseline identity mismatch: " + path);
            return new { path, sha256 = hash, identity = identity.FullName };
        }).ToArray();
        Console.WriteLine(JsonSerializer.Serialize(new { baselineAssemblyCount = results.Length, actualExistingBaseline = true, inputs = results }));
    }
}

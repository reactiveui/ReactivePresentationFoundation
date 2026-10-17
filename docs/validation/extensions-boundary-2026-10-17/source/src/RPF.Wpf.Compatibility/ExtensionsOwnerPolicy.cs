// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Compatibility;

/// <summary>Verifies the reviewed genuine Extensions owner in a Portable closure.</summary>
internal static class ExtensionsOwnerPolicy
{
    /// <summary>Checks original identity and bytes against the application's target.</summary>
    /// <param name="applicationPath">The application assembly path.</param>
    /// <param name="path">The selected application dependency.</param>
    /// <param name="requested">The caller's requested identity.</param>
    internal static void Verify(string applicationPath, string path, AssemblyName requested)
    {
        VerifyIdentity(path, requested);
        var depsPath = Path.ChangeExtension(applicationPath, ".deps.json");
        using var document = System.Text.Json.JsonDocument.Parse(File.ReadAllText(depsPath));
        var root = document.RootElement;
        var runtimeTarget = root.GetProperty("runtimeTarget").GetProperty("name").GetString()
            ?? throw new FileLoadException("The Portable application's deps runtime target is missing.", depsPath);
        var framework = runtimeTarget.Split('/')[0];
        var expected = GetExpectedHash(framework, depsPath);
        var packageAsset = $"lib/{framework.Replace(".NETCoreApp,Version=v", "net", StringComparison.Ordinal)}/System.Windows.Extensions.dll";
        var owners = CountApprovedOwners(root, runtimeTarget, packageAsset, depsPath);
        VerifyHash(path, owners, expected);
    }

    /// <summary>Checks the original owner identity and the requested identity constraints.</summary>
    /// <param name="path">The selected application dependency.</param>
    /// <param name="requested">The caller's requested Extensions identity.</param>
    private static void VerifyIdentity(string path, AssemblyName requested)
    {
        const string owner = "System.Windows.Extensions, Version=10.0.0.0, Culture=neutral, PublicKeyToken=cc7b13ffcd2ddd51";
        var actual = AssemblyName.GetAssemblyName(path);
        if (actual.FullName == owner && string.IsNullOrEmpty(requested.CultureName) &&
            (requested.Version is null || requested.Version == actual.Version) &&
            (requested.GetPublicKeyToken() is not { Length: > 0 } token ||
                System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(token, actual.GetPublicKeyToken())))
        {
            return;
        }

        throw new FileLoadException($"The Portable Extensions owner has an incompatible identity: {actual.FullName}; requested {requested.FullName}.", path);
    }

    /// <summary>Gets the reviewed genuine asset hash for the application's framework.</summary>
    /// <param name="framework">The application framework from its deps runtime target.</param>
    /// <param name="depsPath">The application deps path for diagnostics.</param>
    /// <returns>The reviewed SHA256 hash.</returns>
    private static string GetExpectedHash(string framework, string depsPath) => framework switch
    {
        ".NETCoreApp,Version=v8.0" => "234216D125B119D4B83C8FEDF76B9B766C74FC4F185BEEB0A7DE1D49DC54ACCE",
        ".NETCoreApp,Version=v9.0" => "17AFA41D3FDE99F68302FCA083D26F37C072892A93F885A5165C912A27C5DCCE",
        ".NETCoreApp,Version=v10.0" or ".NETCoreApp,Version=v11.0" => "54163AEF0B78412550C50FFE0826E53B6F39DD3CC718D1EB9D16B73C27FD75F9",
        _ => throw new FileLoadException($"The Portable application's Extensions target is unreviewed: {framework}.", depsPath),
    };

    /// <summary>Counts approved owners across both deps runtime asset groups.</summary>
    /// <param name="root">The application deps root.</param>
    /// <param name="runtimeTarget">The application runtime target name.</param>
    /// <param name="packageAsset">The required package asset path.</param>
    /// <param name="depsPath">The application deps path for diagnostics.</param>
    /// <returns>The number of approved Extensions owners.</returns>
    private static int CountApprovedOwners(System.Text.Json.JsonElement root, string runtimeTarget, string packageAsset, string depsPath)
    {
        var owners = 0;
        foreach (var library in root.GetProperty("targets").GetProperty(runtimeTarget).EnumerateObject())
        {
            foreach (var kind in new[] { "runtime", "runtimeTargets" })
            {
                owners += CountApprovedAssets(root, library, kind, packageAsset, depsPath);
            }
        }

        return owners;
    }

    /// <summary>Counts a library's runtime owners and rejects competing asset entries.</summary>
    /// <param name="root">The application deps root.</param>
    /// <param name="library">The dependency library entry.</param>
    /// <param name="kind">The runtime asset group name.</param>
    /// <param name="packageAsset">The required package asset path.</param>
    /// <param name="depsPath">The application deps path for diagnostics.</param>
    /// <returns>The number of approved Extensions assets in the group.</returns>
    private static int CountApprovedAssets(System.Text.Json.JsonElement root, System.Text.Json.JsonProperty library, string kind, string packageAsset, string depsPath)
    {
        if (!library.Value.TryGetProperty(kind, out var runtime))
        {
            return 0;
        }

        var owners = 0;
        foreach (var asset in runtime.EnumerateObject())
        {
            if (!string.Equals(Path.GetFileName(asset.Name.Replace('\\', '/')), "System.Windows.Extensions.dll", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var approved = IsApprovedAsset(root, library.Name, asset.Name, packageAsset);
            if (kind != "runtime" || !approved)
            {
                throw new FileLoadException($"The Portable deps contains a competing Extensions provider: {library.Name}/{asset.Name} [{kind}].", depsPath);
            }

            owners++;
        }

        return owners;
    }

    /// <summary>Recognizes the reviewed package path or the bounded source-reference shape.</summary>
    /// <param name="root">The application deps root.</param>
    /// <param name="library">The dependency library name.</param>
    /// <param name="asset">The runtime asset path.</param>
    /// <param name="packageAsset">The required package asset path.</param>
    /// <returns>Whether the entry has an approved owner and asset path.</returns>
    private static bool IsApprovedAsset(System.Text.Json.JsonElement root, string library, string asset, string packageAsset)
    {
        var metadata = root.GetProperty("libraries").GetProperty(library);

        // Source/project-reference builds represent a normal Private Reference
        // as a deps "reference" library rather than a NuGet RPF.System.Xaml
        // library. Its physical bytes are checked separately.
        var sourceReference = library.StartsWith("System.Windows.Extensions/", StringComparison.Ordinal) &&
            metadata.GetProperty("type").GetString() == "reference" && asset == "System.Windows.Extensions.dll";
        var packageReference = library.StartsWith("RPF.System.Xaml/", StringComparison.OrdinalIgnoreCase) &&
            metadata.GetProperty("type").GetString() == "package" && asset == packageAsset;
        return sourceReference || packageReference;
    }

    /// <summary>Requires exactly one deps owner and the reviewed genuine file bytes.</summary>
    /// <param name="path">The selected application dependency.</param>
    /// <param name="owners">The number of approved deps owners.</param>
    /// <param name="expected">The reviewed SHA256 hash.</param>
    private static void VerifyHash(string path, int owners, string expected)
    {
        using var stream = File.OpenRead(path);
        var bytes = System.Security.Cryptography.SHA256.HashData(stream);
        if (owners == 1 && System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(bytes, Convert.FromHexString(expected)))
        {
            return;
        }

        var hash = Convert.ToHexString(bytes);
        throw new FileLoadException($"The Portable Extensions owner is unapproved: deps owners={owners}, SHA256={hash}; expected SHA256={expected}.", path);
    }
}

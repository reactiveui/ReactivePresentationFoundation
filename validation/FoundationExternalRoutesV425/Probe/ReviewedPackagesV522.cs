using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;

namespace RPF.BuildTools;

public static partial class WindowsBaseMigrationGuard
{
    private sealed record ReviewedPackage(string Version, string Archive, string Nuspec);
    private static readonly Dictionary<string, ReviewedPackage> ReviewedPackages = new(StringComparer.Ordinal)
    {
        ["System.IO.Packaging"] = new("10.0.0", "3260910d35576dbcabd56a8b05f1938d4759f919a2b5e1b22c2e98bfef66b3e8", "08edcc6542e3ec44e9ea81e39aa6c145e4de8f6057a2cb34e5951e6707af9315"),
        ["System.Security.Permissions"] = new("10.0.0", "e800c54d10951a4d76b4010bed362c1f70455baa5270a5928aa06c843ed6b831", "0d4d012ad2687e1c8c8c233b324af9f2c4397efa833b27dacd2c555fa6d137a7"),
        ["System.Windows.Extensions"] = new("10.0.13", "5848e2f105227e8877f9152e012bb84f8454bc4d929b608ddad4106f03aa8de6", "b7804da4e4595b2ba9cbae5fc9ea12f3c42097f6eb3e6daf4bc8f7907463f8c4"),
        ["System.Drawing.Common"] = new("10.0.13", "9f7c7117159f1b536a508015d409303cc7d0b3276c3704d0b9b80fc57b71a082", "e2903bccb28b5e7df968003ba6f2a74bc2d14673bcb266aa60f33cfb7024261a"),
        ["Microsoft.Win32.SystemEvents"] = new("10.0.13", "7ce4cbee5f78f61f2816616937a64663fe04d7e143a51759a0953374e1d09d84", "dd4ba6f7785a84bc59741ed522c54534b5dfd602008b7292f67c4c7df8e23dee"),
        ["System.Collections.Immutable"] = new("10.0.13", "74c7c3ab2dcce3385482c7504bacfb0ba051aefaae0be7e09c1297b894f80616", "201f4259856afb27942e6f1ca87ba23ebe2e1e901d60541eba8e8431ce7a04e9"),
        ["System.Formats.Nrbf"] = new("10.0.13", "e552c3869ea2bed3780626b7b179137a7443d06357ecc898c74a9ec12ac25be6", "9c18696e8b7bb3376ea12195d975b9dfc14d95c0469f74ae1af5054b58f72a70"),
        ["System.Reflection.Metadata"] = new("10.0.13", "52fd0102ab85e3fa81a3be77cc20773199834c6c2386a60bc5b4cc685f91f6f4", "ed99a469f3893d7ce1bfe8ef113bda196ce33d4c8b10e963ce2cc61c9ce56cac"),
    };
    private static Dictionary<string, string> ValidateReviewedPackageProfile(PackagePin[] packages)
    {
        string[] legacy = ["System.IO.Packaging", "System.Security.Permissions", "System.Windows.Extensions"];
        var ids = packages.Select(x => x.Id).Order(StringComparer.Ordinal).ToArray();
        bool eight = ids.SequenceEqual(ReviewedPackages.Keys.Order(StringComparer.Ordinal));
        string[] fiveIds = [.. legacy, "System.Drawing.Common", "Microsoft.Win32.SystemEvents"];
        bool five = ids.SequenceEqual(fiveIds.Order(StringComparer.Ordinal));
        if (!eight && !five && !ids.SequenceEqual(legacy.Order(StringComparer.Ordinal)))
            throw new InvalidDataException("Exactly the reviewed legacy three, closed five, or closed eight package profile required.");
        foreach (var package in packages)
        {
            var reviewed = ReviewedPackages[package.Id];
            if (package.Version != reviewed.Version || package.SourceUrl !=
                $"https://api.nuget.org/v3-flatcontainer/{package.Id.ToLowerInvariant()}/{reviewed.Version}/{package.Id.ToLowerInvariant()}.{reviewed.Version}.nupkg")
                throw new InvalidDataException("Unreviewed package provenance declaration.");
            if (package.Archive.Sha256 != reviewed.Archive || package.Nuspec.Sha256 != reviewed.Nuspec)
                throw new InvalidDataException("Wrong reviewed five-package archive/nuspec digest.");
        }
        return packages.ToDictionary(x => x.Id, x => x.Version, StringComparer.Ordinal);
    }
    private static string PackageOwner(string name) => name switch
    {
        "System.Private.Windows.Core" or "System.Private.Windows.GdiPlus" => "System.Drawing.Common",
        _ => name,
    };
    private static void ValidateFivePackageAssets(Pins pins, List<FilePin> inputs)
    {
        // All eight roles are checked before any route walk. Archives are fixed by the closed profile.
        foreach (var package in pins.Packages)
        {
            using var archive = new ZipArchive(new MemoryStream(ReadPinned(package.Archive, inputs)), ZipArchiveMode.Read);
            var nuspecs = archive.Entries.Where(x => x.FullName == package.Id + ".nuspec").ToArray();
            if (nuspecs.Length != 1) throw new InvalidDataException("Wrong package nuspec ownership.");
            using var nuspecStream = nuspecs[0].Open();
            using var nuspecBytes = new MemoryStream();
            nuspecStream.CopyTo(nuspecBytes);
            var rawNuspec = nuspecBytes.ToArray();
            RequireExternalDigest(rawNuspec, package.Nuspec.Sha256);
            using var rawNuspecStream = new MemoryStream(rawNuspec);
            using var reader = XmlReader.Create(rawNuspecStream, new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
            });
            var xml = XDocument.Load(reader);
            var metadata = xml.Root?.Elements().SingleOrDefault(x => x.Name.LocalName == "metadata");
            if (metadata?.Elements().SingleOrDefault(x => x.Name.LocalName == "id")?.Value != package.Id ||
                metadata?.Elements().SingleOrDefault(x => x.Name.LocalName == "version")?.Value != package.Version)
                throw new InvalidDataException("Wrong reviewed nuspec identity/version.");
            foreach (var target in pins.Frameworks)
            {
                string tfm = target.Tfm == "net11.0" ? "net10.0" : target.Tfm;
                if (target.PackageAssetTfm != tfm) throw new InvalidDataException("Wrong explicit portable package asset TFM.");
                foreach (var role in new[] { target.Compiler, target.Runtime })
                {
                    string[] names = package.Id == "System.Drawing.Common"
                        ? ["System.Drawing.Common", "System.Private.Windows.Core", "System.Private.Windows.GdiPlus"] : [package.Id];
                    foreach (string name in names)
                        if (role.Count(x => x.Identity.Name == name) != 1)
                            throw new InvalidDataException("Required reviewed package asset missing/duplicated: " + name);
                    foreach (var pin in role.Where(x => names.Contains(x.Identity.Name, StringComparer.Ordinal)))
                    {
                        string entry = package.Id == "System.Windows.Extensions"
                            ? $"runtimes/win/lib/{tfm}/{pin.Identity.Name}.dll" : $"lib/{tfm}/{pin.Identity.Name}.dll";
                        if (pin.PackageId != package.Id || pin.PackageVersion != package.Version || pin.Entry != entry)
                            throw new InvalidDataException("Wrong reviewed package asset ownership/TFM.");
                        var entries = archive.Entries.Where(x => x.FullName == entry).ToArray();
                        if (entries.Length != 1) throw new InvalidDataException("Missing/duplicated reviewed archive entry.");
                        using var stream = entries[0].Open();
                        using var bytes = new MemoryStream();
                        stream.CopyTo(bytes);
                        RequireExternalDigest(bytes.ToArray(), pin.Sha256);
                        using var image = Open(pin, inputs);
                    }
                }
            }
        }
        foreach (var target in pins.Frameworks)
            foreach (var pin in target.Compiler.Concat(target.Runtime))
                if ((pin.PackageId.Length != 0 && (!ReviewedPackages.ContainsKey(pin.PackageId) || PackageOwner(pin.Identity.Name) != pin.PackageId)) ||
                    (pin.PackageId.Length == 0 && (pin.PackageVersion.Length != 0 || pin.Entry.Length != 0)))
                    throw new InvalidDataException("Unknown or mismatched package image declaration.");
    }
}

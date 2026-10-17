using System.Text.Json;

namespace RPF.BuildTools;

public static partial class WindowsBaseMigrationGuard
{
    public static void ValidateReviewedPackageControls(string manifest, string destination)
    {
        var pins = JsonSerializer.Deserialize<Pins>(File.ReadAllBytes(manifest)) ?? throw new InvalidDataException("Null manifest.");
        if (pins.Packages.Length is not (5 or 8)) throw new InvalidDataException("Five- or eight-package control fixture required.");
        _ = ValidateReviewedPackageProfile(pins.Packages);
        ValidateFivePackageAssets(pins, []);
        var legacy = pins.Packages.Where(x => x.Id is "System.IO.Packaging" or "System.Security.Permissions" or "System.Windows.Extensions").ToArray();
        _ = ValidateReviewedPackageProfile(legacy);
        List<object> results = [];
        foreach (var package in legacy)
        foreach (var mutation in new[]
        {
            package with { Archive = package.Archive with { Sha256 = new string('0', 64) } },
            package with { Nuspec = package.Nuspec with { Sha256 = new string('0', 64) } },
        }) RequireExternalFailure(results, "legacy-three-digest:" + package.Id + ":" + results.Count,
            () => ValidateReviewedPackageProfile(legacy.Select(x => x.Id == mutation.Id ? mutation : x).ToArray()),
            "Wrong reviewed five-package archive/nuspec digest.");
        foreach (var mutation in new[]
        {
            pins.Packages.Append(pins.Packages[0] with { Id = "Unknown.Package" }).ToArray(),
            pins.Packages[..4],
            pins.Packages.Select((x, i) => i == 0 ? x with { Id = "Unknown.Package" } : x).ToArray(),
            pins.Packages.Length == 8 ? pins.Packages[..6] : pins.Packages[..4],
            pins.Packages.Where(x => x.Id != "System.IO.Packaging").ToArray(),
            pins.Packages.Select((x, i) => i == 0 ? x with { Id = pins.Packages[1].Id } : x).ToArray(),
        }) RequireExternalFailure(results, "closed-profile:" + results.Count,
            () => ValidateReviewedPackageProfile(mutation), "Exactly the reviewed legacy three, closed five, or closed eight package profile required.");
        foreach (var mutation in new[]
        {
            pins.Packages[3] with { Version = "10.0.0" },
            pins.Packages[3] with { SourceUrl = "https://example.invalid/package.nupkg" },
        }) RequireExternalFailure(results, "provenance:" + results.Count,
            () => ValidateReviewedPackageProfile(pins.Packages.Select((x, i) => i == 3 ? mutation : x).ToArray()), "Unreviewed package provenance declaration.");
        foreach (var mutation in new[]
        {
            pins.Packages[3] with { Archive = pins.Packages[3].Archive with { Sha256 = new string('0', 64) } },
            pins.Packages[4] with { Nuspec = pins.Packages[4].Nuspec with { Sha256 = new string('0', 64) } },
        }) RequireExternalFailure(results, "fixed-digest:" + results.Count,
            () => ValidateReviewedPackageProfile(pins.Packages.Select(x => x.Id == mutation.Id ? mutation : x).ToArray()), "Wrong reviewed five-package archive/nuspec digest.");
        if (pins.Packages.Length == 8)
        {
            string[] additions = ["System.Collections.Immutable", "System.Formats.Nrbf", "System.Reflection.Metadata"];
            _ = ValidateReviewedPackageProfile(pins.Packages.Where(x => !additions.Contains(x.Id, StringComparer.Ordinal)).ToArray());
            foreach (string id in additions)
            {
                RequireExternalFailure(results, "eight-missing:" + id,
                    () => ValidateReviewedPackageProfile(pins.Packages.Where(x => x.Id != id).ToArray()),
                    "Exactly the reviewed legacy three, closed five, or closed eight package profile required.");
                var package = pins.Packages.Single(x => x.Id == id);
                foreach (var mutation in new[] {
                    package with { Archive = package.Archive with { Sha256 = new string('0', 64) } },
                    package with { Nuspec = package.Nuspec with { Sha256 = new string('0', 64) } },
                }) RequireExternalFailure(results, "eight-digest:" + id + ":" + results.Count,
                    () => ValidateReviewedPackageProfile(pins.Packages.Select(x => x.Id == id ? mutation : x).ToArray()),
                    "Wrong reviewed five-package archive/nuspec digest.");
                foreach (var target in pins.Frameworks)
                foreach (bool compiler in new[] { true, false })
                {
                    var changed = compiler ? target with { Compiler = target.Compiler.Where(x => x.Identity.Name != id).ToArray() }
                        : target with { Runtime = target.Runtime.Where(x => x.Identity.Name != id).ToArray() };
                    RequireExternalFailure(results, "eight-role:" + id + ":" + target.Tfm + ":" + compiler,
                        () => ValidateFivePackageAssets(pins with { Frameworks = pins.Frameworks.Select(x => x == target ? changed : x).ToArray() }, []),
                        "Required reviewed package asset missing/duplicated:");
                }
            }
        }
        var first = pins.Frameworks[0];
        var drawing = first.Compiler.Single(x => x.Identity.Name == "System.Drawing.Common");
        foreach (var mutation in new[]
        {
            first with { Compiler = first.Compiler.Where(x => x != drawing).ToArray() },
            first with { Compiler = first.Compiler.Select(x => x == drawing ? x with { PackageId = "System.Windows.Extensions" } : x).ToArray() },
            first with { Compiler = first.Compiler.Select(x => x == drawing ? x with { Entry = "lib/net7.0/System.Drawing.Common.dll" } : x).ToArray() },
            first with { PackageAssetTfm = "net7.0" },
        }) RequireExternalFailure(results, "asset-role:" + results.Count,
            () => ValidateFivePackageAssets(pins with { Frameworks = pins.Frameworks.Select((x, i) => i == 0 ? mutation : x).ToArray() }, []),
            mutation.PackageAssetTfm == "net7.0" ? "Wrong explicit portable package asset TFM." : mutation.Compiler.Length != first.Compiler.Length ? "Required reviewed package asset missing/duplicated:" : "Wrong reviewed package asset ownership/TFM.");
        WriteNew(destination, new { Schema = "rpf.foundation-reviewed-package-controls.v522", MigrationReceipt = false,
            Positive = "Closed five or eight archive/nuspec/asset provenance and legacy three catalogue archive/nuspec digests", NegativeControls = results });
    }
}

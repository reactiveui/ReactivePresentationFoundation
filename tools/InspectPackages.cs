// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#:project RPF.BuildTools/RPF.BuildTools.csproj

using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Xml.Linq;

namespace RPF.Tools;

/// <summary>Runs package inspection from the command line.</summary>
internal static class InspectPackages
{
    /// <summary>The native-asset directory segment.</summary>
    private const string NativeSegment = "native";

    /// <summary>The managed browser bridge package.</summary>
    private const string BrowserPackageId = "RPF.Browser.Servo";

    /// <summary>Canonical foundation package identity.</summary>
    private const string CanonicalFoundationId = "RPF.WindowsBase.Canonical";

    /// <summary>Legacy foundation package identity.</summary>
    private const string LegacyFoundationId = "RPF.WindowsBase";

    /// <summary>Foundation entry point package identity.</summary>
    private const string FoundationFacadeId = "RPF.WindowsBase.Facade";

    /// <summary>The package that owns the XAML assembly and its private payloads.</summary>
    private const string SystemXamlPackageId = "RPF.System.Xaml";

    /// <summary>Canonical foundation assembly name.</summary>
    private const string FoundationAssemblyName = "WindowsBase";

    /// <summary>Validates the package set supplied in the artifacts directory.</summary>
    /// <param name="args">Optional native coverage validation switches.</param>
    /// <returns>Zero when every package passes validation.</returns>
    internal static Task<int> Main(string[] args) => PackageInspectionRunner.RunAsync(args);

    /// <summary>Describes the package and native file stem expected for an adapter.</summary>
    /// <param name="PackageId">The native package identifier.</param>
    /// <param name="FileStem">The platform-neutral native filename stem.</param>
    internal readonly record struct NativePackageDefinition(string PackageId, string FileStem);

    /// <summary>Represents the identity declared by a package.</summary>
    /// <param name="Id">The package identifier.</param>
    /// <param name="Version">The package version.</param>
    internal readonly record struct PackageIdentity(string Id, string Version)
    {
        /// <summary>Reads a package identity from its metadata.</summary>
        /// <param name="metadata">Package metadata containing ID and version elements.</param>
        /// <returns>The declared package identity.</returns>
        internal static PackageIdentity Read(XElement metadata)
        {
            var ns = metadata.Name.Namespace;
            var id = metadata.Element(ns + "id")?.Value ?? throw new InvalidDataException("Package ID is missing.");
            var version = metadata.Element(ns + "version")?.Value ?? throw new InvalidDataException("Package version is missing.");
            return new(id, version);
        }
    }

    /// <summary>Coordinates validation of all NuGet packages in the output directory.</summary>
    internal static class PackageInspectionRunner
    {
        /// <summary>Enables validation of a subset of the supported native RIDs.</summary>
        private const string AllowPartialNativeOption = "--allow-partial-native";

        /// <summary>Identifies the SDK package whose payload has special validation rules.</summary>
        private const string SdkPackageId = "RPF.Sdk";

        /// <summary>Contains the package IDs required in the package output directory.</summary>
        private static readonly HashSet<string> ExpectedIds =
        [
            with(comparer: StringComparer.Ordinal),
            "RPF.Core", "RPF.Reactive", LegacyFoundationId, CanonicalFoundationId, "RPF.PresentationCore", "RPF.PresentationFramework",
            "RPF.Ribbon",
            "RPF.PresentationFramework.Aero",
            "RPF.PresentationFramework.Aero2",
            "RPF.PresentationFramework.AeroLite",
            "RPF.PresentationFramework.Classic",
            "RPF.PresentationFramework.Luna",
            "RPF.PresentationFramework.Royale",
            "RPF.PresentationUI",
            "RPF.PresentationFramework.Fluent",
            "RPF.UIAutomationTypes",
            "RPF.UIAutomationClient",
            "RPF.UIAutomationProvider",
            "RPF.ReachFramework",
            "RPF.System.Printing",
            "RPF.Input.Manipulations",
            FoundationFacadeId, SystemXamlPackageId, "RPF.Baml", "RPF.Wpf.Compatibility",
            "RPF.Rendering", "RPF.Rendering.Skia", "RPF.Native",
            "RPF.Wpf.Skia", "RPF.Platform.Input", "RPF.Gpu", "RPF.Platform", "RPF.Wayland", "RPF.Platform.Linux", "RPF.Linux.DBus",
            "RPF.Accessibility", "RPF.Linux.AtSpi", "RPF.Media", "RPF.Viewport", "RPF.Browser.Servo", SdkPackageId,
        ];

        /// <summary>Validates package identities, metadata, framework assets, and payloads.</summary>
        /// <param name="args">Optional native coverage validation switches.</param>
        /// <returns>Zero after all packages pass validation.</returns>
        internal static async Task<int> RunAsync(string[] args)
        {
            var allowPartialNative = ParseArguments(args);
            var expectedIds = new HashSet<string>(ExpectedIds, StringComparer.Ordinal);
            var files = Directory.GetFiles(Path.GetFullPath("artifacts/packages"), "*.nupkg");
            PackageCatalog.ValidateCount(files, expectedIds.Count);

            string? packageVersion = null;
            var nativeReports = new List<string>();
            foreach (var file in files)
            {
                await using var archive = await ZipFile.OpenReadAsync(file);
                var metadata = PackageMetadataReader.Read(archive);
                var identity = PackageIdentity.Read(metadata);
                PackageCatalog.ValidateIdentity(expectedIds, identity.Id, identity.Version, ref packageVersion);
                RPF.BuildTools.PackageDependencyClosure.Validate(metadata, identity.Id, identity.Version, ExpectedIds);

                PackagePayloadInspector.Validate(archive, identity.Id, identity.Version, allowPartialNative, nativeReports);
                PackageLicensingInspector.Validate(archive, metadata);
                PackageReadmeInspector.Validate(archive, metadata, identity.Id);
                FoundationPackageInspector.Validate(archive, metadata, identity.Id, identity.Version);
                ManagedFrameworkInspector.Validate(archive, identity.Id);
            }

            await Console.Out.WriteLineAsync($"All packages share version {packageVersion}; package IDs and payloads verified.");
            foreach (var report in nativeReports)
            {
                await Console.Out.WriteLineAsync(report);
            }

            return 0;
        }

        /// <summary>Checks command-line arguments and returns whether partial native coverage is allowed.</summary>
        /// <param name="args">Arguments supplied to the command-line entry point.</param>
        /// <returns><see langword="true"/> when partial native coverage is allowed.</returns>
        private static bool ParseArguments(string[] args)
        {
            if (args.Length > 1 || (args.Length == 1 && args[0] != AllowPartialNativeOption))
            {
                throw new ArgumentException("Usage: dotnet run tools/InspectPackages.cs [--allow-partial-native]");
            }

            return args.Length == 1;
        }
    }

    /// <summary>Checks package count and version consistency.</summary>
    internal static class PackageCatalog
    {
        /// <summary>Requires the package file count to match the expected ID count.</summary>
        /// <param name="files">Package files found in the output directory.</param>
        /// <param name="expectedCount">Required number of packages.</param>
        internal static void ValidateCount(string[] files, int expectedCount)
        {
            if (files.Length == expectedCount)
            {
                return;
            }

            throw new InvalidDataException($"Expected {expectedCount} packages; found {files.Length}.");
        }

        /// <summary>Rejects unexpected or duplicate IDs and enforces one version across the package set.</summary>
        /// <param name="expectedIds">IDs still required in the package set.</param>
        /// <param name="id">Package ID to validate.</param>
        /// <param name="version">Package version to validate.</param>
        /// <param name="packageVersion">Version established by the first package.</param>
        internal static void ValidateIdentity(HashSet<string> expectedIds, string id, string version, ref string? packageVersion)
        {
            if (!expectedIds.Remove(id))
            {
                throw new InvalidDataException($"Unexpected or duplicate package: {id}");
            }

            packageVersion ??= version;
            if (version == packageVersion)
            {
                return;
            }

            throw new InvalidDataException($"{id} version {version} differs from {packageVersion}.");
        }
    }

    /// <summary>Reads NuGet metadata from a package archive.</summary>
    internal static class PackageMetadataReader
    {
        /// <summary>Loads the metadata element from the package specification.</summary>
        /// <param name="archive">Package archive containing a nuspec entry.</param>
        /// <returns>The package metadata element.</returns>
        internal static XElement Read(ZipArchive archive)
        {
            foreach (var entry in archive.Entries)
            {
                if (!entry.FullName.EndsWith(".nuspec", StringComparison.Ordinal))
                {
                    continue;
                }

                using var stream = entry.Open();
                var xml = XDocument.Load(stream);
                var root = xml.Root ?? throw new InvalidDataException("Package metadata is missing.");
                return root.Element(root.Name.Namespace + "metadata") ?? throw new InvalidDataException("Package metadata is missing.");
            }

            throw new InvalidDataException("Package specification is missing.");
        }
    }

    /// <summary>Validates the license and icon embedded in a package.</summary>
    internal static class PackageLicensingInspector
    {
        /// <summary>The canonical licence file included in each package.</summary>
        private const string LicenseFileName = "LICENSE";

        /// <summary>Names the product icon included in each package.</summary>
        private const string IconName = "rpf-icon.png";

        /// <summary>Checks package license metadata, files, and product icon.</summary>
        /// <param name="archive">Package archive to inspect.</param>
        /// <param name="metadata">Package metadata element.</param>
        internal static void Validate(ZipArchive archive, XElement metadata)
        {
            var ns = metadata.Name.Namespace;
            var license = metadata.Element(ns + "license");
            if (license?.Attribute("type")?.Value != "file" || license.Value != LicenseFileName)
            {
                throw new InvalidDataException("Package must declare the embedded LICENSE file.");
            }

            ValidateIcon(archive, metadata);
            if (archive.GetEntry("LICENCE") is not null)
            {
                throw new InvalidDataException("Package contains the obsolete LICENCE file.");
            }

            var entry = archive.GetEntry(LicenseFileName) ?? throw new InvalidDataException("Package licence missing LICENSE.");
            using var stream = entry.Open();
            using var reader = new StreamReader(stream);
            if (reader.ReadToEnd() == File.ReadAllText(LicenseFileName))
            {
                return;
            }

            throw new InvalidDataException("Package licence differs from repository LICENSE.");
        }

        /// <summary>Checks that package metadata names the matching product icon.</summary>
        /// <param name="archive">Package archive to inspect.</param>
        /// <param name="metadata">Package metadata element.</param>
        private static void ValidateIcon(ZipArchive archive, XElement metadata)
        {
            var ns = metadata.Name.Namespace;
            if (metadata.Element(ns + "icon")?.Value != IconName)
            {
                throw new InvalidDataException("Package must declare the RPF product icon.");
            }

            var icon = archive.GetEntry(IconName) ?? throw new InvalidDataException("Package icon is missing.");
            using var iconStream = icon.Open();
            using var iconCopy = new MemoryStream();
            iconStream.CopyTo(iconCopy);
            if (iconCopy.ToArray().AsSpan().SequenceEqual(File.ReadAllBytes($"assets/branding/{IconName}")))
            {
                return;
            }

            throw new InvalidDataException("Package icon differs from the product asset.");
        }
    }

    /// <summary>Validates the package-specific consumer documentation.</summary>
    internal static class PackageReadmeInspector
    {
        /// <summary>Checks the declared README and its checked-in package source.</summary>
        /// <param name="archive">Package archive to inspect.</param>
        /// <param name="metadata">Package metadata element.</param>
        /// <param name="id">Package identifier matching its source directory.</param>
        internal static void Validate(ZipArchive archive, XElement metadata, string id)
        {
            const string readmeName = "README.md";
            var ns = metadata.Name.Namespace;
            if (metadata.Element(ns + "readme")?.Value != readmeName)
            {
                throw new InvalidDataException($"{id} must declare its embedded README.md.");
            }

            var entry = archive.GetEntry(readmeName) ?? throw new InvalidDataException($"{id} package README is missing.");
            using var stream = entry.Open();
            using var copy = new MemoryStream();
            stream.CopyTo(copy);
            var projectName = id switch
            {
                CanonicalFoundationId => LegacyFoundationId,
                LegacyFoundationId => "RPF.WindowsBase.LegacyShim",
                _ => id,
            };
            var source = Path.Combine("src", projectName, readmeName);
            if (copy.ToArray().AsSpan().SequenceEqual(File.ReadAllBytes(source)))
            {
                return;
            }

            throw new InvalidDataException($"{id} package README differs from {source}.");
        }
    }

    /// <summary>Checks the canonical implementation, legacy shim, and output-free entry point.</summary>
    internal static class FoundationPackageInspector
    {
        /// <summary>Reactive primitives dependency identity.</summary>
        private const string PrimitivesId = "ReactiveUI.Primitives";

        /// <summary>HTML parsing dependency identity.</summary>
        private const string AngleSharpId = "AngleSharp";

        /// <summary>Geometry dependency identity.</summary>
        private const string ClipperId = "Clipper2";

        /// <summary>Configuration dependency identity.</summary>
        private const string ConfigurationId = "System.Configuration.ConfigurationManager";

        /// <summary>Binary format reading dependency identity.</summary>
        private const string NrbfId = "System.Formats.Nrbf";

        /// <summary>Packaging dependency identity.</summary>
        private const string PackagingId = "System.IO.Packaging";

        /// <summary>Cryptographic message dependency identity.</summary>
        private const string PkcsId = "System.Security.Cryptography.Pkcs";

        /// <summary>XML cryptography dependency identity.</summary>
        private const string CryptoXmlId = "System.Security.Cryptography.Xml";

        /// <summary>The packaged runtime-registration analyzer.</summary>
        private const string RegistrationAnalyzer = "analyzers/dotnet/cs/RPF.Aot.Generators.dll";

        /// <summary>Required runtime target frameworks.</summary>
        private static readonly string[] Frameworks = ["net10.0", "net11.0"];

        /// <summary>Validates the exact foundation payloads and dependency groups.</summary>
        /// <param name="archive">Package archive.</param>
        /// <param name="metadata">Package metadata.</param>
        /// <param name="id">Package identity.</param>
        /// <param name="version">Release version.</param>
        internal static void Validate(ZipArchive archive, XElement metadata, string id, string version)
        {
            if (id is not (CanonicalFoundationId or LegacyFoundationId or FoundationFacadeId))
            {
                return;
            }

            ValidatePayload(archive, id);
            ValidateDependencies(metadata, id, version);
        }

        /// <summary>Validates the exact managed and output-free foundation assets.</summary>
        /// <param name="archive">Foundation package archive.</param>
        /// <param name="id">Foundation package ID.</param>
        private static void ValidatePayload(ZipArchive archive, string id)
        {
            var expected = new HashSet<string>(StringComparer.Ordinal);
            var facade = id == FoundationFacadeId;
            var assembly = id == CanonicalFoundationId ? FoundationAssemblyName : LegacyFoundationId;
            foreach (var framework in Frameworks)
            {
                _ = expected.Add(facade ? $"lib/{framework}/_._" : $"lib/{framework}/{assembly}.dll");
            }

            if (id == CanonicalFoundationId)
            {
                _ = expected.Add(RegistrationAnalyzer);
            }

            foreach (var entry in archive.Entries)
            {
                ValidatePayloadEntry(entry, expected, facade, id);
            }

            if (expected.Count == 0)
            {
                return;
            }

            throw new InvalidDataException($"{id} is missing required foundation assets: {string.Join(", ", expected)}.");
        }

        /// <summary>Checks a single foundation payload entry.</summary>
        /// <param name="entry">Archive entry.</param>
        /// <param name="expected">Assets still required.</param>
        /// <param name="facade">Whether the package is output-free.</param>
        /// <param name="id">Package ID.</param>
        private static void ValidatePayloadEntry(ZipArchiveEntry entry, HashSet<string> expected, bool facade, string id)
        {
            if (facade && (entry.FullName.StartsWith("lib/", StringComparison.OrdinalIgnoreCase) || entry.FullName.StartsWith("ref/", StringComparison.OrdinalIgnoreCase)))
            {
                if (expected.Remove(entry.FullName))
                {
                    return;
                }

                throw new InvalidDataException($"Unexpected or duplicate output-free foundation entry point asset: {entry.FullName}.");
            }

            if (!entry.FullName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (!expected.Remove(entry.FullName))
            {
                throw new InvalidDataException($"Unexpected or duplicate foundation DLL in {id}: {entry.FullName}.");
            }

            if (entry.FullName == RegistrationAnalyzer)
            {
                ValidateRegistrationAnalyzer(entry);
                return;
            }

            ValidateAssembly(entry, id);
        }

        /// <summary>Checks the identity of the source generator shipped with the canonical owner.</summary>
        /// <param name="entry">The analyzer DLL entry.</param>
        private static void ValidateRegistrationAnalyzer(ZipArchiveEntry entry)
        {
            using var stream = entry.Open();
            using var copy = new MemoryStream();
            stream.CopyTo(copy);
            copy.Position = 0;
            using var pe = new PEReader(copy);
            var metadata = pe.GetMetadataReader();
            if (metadata.GetString(metadata.GetAssemblyDefinition().Name) == "RPF.Aot.Generators")
            {
                return;
            }

            throw new InvalidDataException("Unexpected runtime-registration analyzer identity.");
        }

        /// <summary>Requires exact direct dependencies in every supported framework.</summary>
        /// <param name="metadata">Package metadata.</param>
        /// <param name="id">Foundation package ID.</param>
        /// <param name="version">Required common release version.</param>
        private static void ValidateDependencies(XElement metadata, string id, string version)
        {
            string[] required = id switch
            {
                CanonicalFoundationId => ["RPF.Core", SystemXamlPackageId, PrimitivesId, ConfigurationId, PackagingId, PkcsId, CryptoXmlId],
                LegacyFoundationId => [CanonicalFoundationId, "RPF.PresentationFramework", PrimitivesId, AngleSharpId, ClipperId, ConfigurationId, NrbfId, PackagingId, PkcsId, CryptoXmlId],
                _ => [LegacyFoundationId, PrimitivesId, AngleSharpId, ClipperId, ConfigurationId, NrbfId, PackagingId, PkcsId, CryptoXmlId],
            };

            var ns = metadata.Name.Namespace;
            var frameworks = new HashSet<string>(Frameworks, StringComparer.Ordinal);
            var dependencies = metadata.Element(ns + "dependencies") ?? throw new InvalidDataException($"{id} dependencies are missing.");
            foreach (var group in dependencies.Elements())
            {
                var framework = group.Attribute("targetFramework")?.Value ?? string.Empty;
                if (group.Name != ns + "group" || !frameworks.Remove(framework))
                {
                    throw new InvalidDataException($"Unexpected or duplicate {id} dependency framework: {framework}.");
                }

                ValidateDependencyGroup(group, required, ReadPinnedVersions(framework), id, version, framework);
            }

            if (frameworks.Count == 0)
            {
                return;
            }

            throw new InvalidDataException($"{id} is missing supported dependency frameworks.");
        }

        /// <summary>Reads the centrally pinned versions of packages, including the ones that differ per framework.</summary>
        /// <param name="framework">The target framework of the dependency group.</param>
        /// <returns>The pinned package versions.</returns>
        private static Dictionary<string, string> ReadPinnedVersions(string framework)
        {
            var versions = new Dictionary<string, string>(StringComparer.Ordinal);
            var choices = XDocument.Load("build/TargetFrameworkPackageVersions.targets").Root!.Element("Choose")!;
            var selected = choices.Element("When")!.Attribute("Condition")!.Value.Contains($"'{framework}'", StringComparison.Ordinal) ? choices.Element("When")! : choices.Element("Otherwise")!;
            foreach (var item in (XElement[])[.. XDocument.Load("Directory.Packages.props").Descendants("PackageVersion"), .. selected.Descendants("PackageVersion")])
            {
                // First-party packages take their version from a property, which is the release version that the caller requires.
                var pinned = item.Attribute(nameof(Version))!.Value;
                if (!pinned.StartsWith('$'))
                {
                    versions[item.Attribute("Include")!.Value] = pinned;
                }
            }

            return versions;
        }

        /// <summary>Validates dependency identities, versions, and exclusions for one framework.</summary>
        /// <param name="group">Dependency group.</param>
        /// <param name="required">Required package identities.</param>
        /// <param name="centralVersions">Centrally pinned versions.</param>
        /// <param name="id">Owning package identity.</param>
        /// <param name="version">Release version.</param>
        /// <param name="framework">Target framework.</param>
        private static void ValidateDependencyGroup(
            XElement group,
            string[] required,
            Dictionary<string, string> centralVersions,
            string id,
            string version,
            string framework)
        {
            var ns = group.Name.Namespace;
            var remaining = new HashSet<string>(required, StringComparer.Ordinal);
            foreach (var dependency in group.Elements())
            {
                var dependencyId = dependency.Attribute(nameof(id))?.Value ?? string.Empty;
                var expectedVersion = centralVersions.TryGetValue(dependencyId, out var pinned) ? pinned : version;
                if (!IsValidDependency(dependency, ns, remaining, dependencyId, expectedVersion))
                {
                    throw new InvalidDataException($"Unexpected dependency identity, version, or exclusion in {id}/{framework}.");
                }
            }

            if (remaining.Count == 0)
            {
                return;
            }

            throw new InvalidDataException($"{id}/{framework} is missing required dependencies.");
        }

        /// <summary>Checks one declared dependency against its expected identity and version.</summary>
        /// <param name="dependency">Declared dependency.</param>
        /// <param name="ns">Package metadata namespace.</param>
        /// <param name="remaining">Required dependency identities.</param>
        /// <param name="dependencyId">Declared package identity.</param>
        /// <param name="expectedVersion">Required package version.</param>
        /// <returns>Whether the dependency matches the required contract.</returns>
        private static bool IsValidDependency(XElement dependency, XNamespace ns, HashSet<string> remaining, string dependencyId, string expectedVersion) =>
            dependency.Name == ns + "dependency" && remaining.Remove(dependencyId) &&
            dependency.Attribute("version")?.Value == expectedVersion && dependency.Attribute("exclude")?.Value is null or "Build,Analyzers";

        /// <summary>Requires physical canonical definitions and the unsigned legacy forwarding identity.</summary>
        /// <param name="entry">Managed DLL payload.</param>
        /// <param name="id">Package ID.</param>
        private static void ValidateAssembly(ZipArchiveEntry entry, string id)
        {
            using var stream = entry.Open();
            using var copy = new MemoryStream();
            stream.CopyTo(copy);
            copy.Position = 0;
            using var pe = new PEReader(copy);
            var metadata = pe.GetMetadataReader();
            var definition = metadata.GetAssemblyDefinition();
            var canonical = id == CanonicalFoundationId;
            var expectedName = canonical ? FoundationAssemblyName : LegacyFoundationId;
            var expectedVersion = canonical ? new Version(10, 0, 0, 0) : new Version(0, 0, 0, 0);
            var publicKey = metadata.GetBlobBytes(definition.PublicKey);
            byte[] expectedKey = canonical ? File.ReadAllBytes("build/keys/microsoft-wpf-public.snk") : [];
            if (metadata.GetString(definition.Name) != expectedName || definition.Version != expectedVersion ||
                metadata.GetString(definition.Culture).Length != 0 || !publicKey.AsSpan().SequenceEqual(expectedKey) ||
                ((definition.Flags & System.Reflection.AssemblyFlags.PublicKey) != 0) != canonical)
            {
                throw new InvalidDataException($"Unexpected foundation assembly identity: {entry.FullName}.");
            }

            ValidateFoundationTypes(metadata, canonical, entry.FullName);
        }

        /// <summary>Checks canonical definitions or legacy forwarded types.</summary>
        /// <param name="metadata">Assembly metadata.</param>
        /// <param name="canonical">Whether definitions must be present.</param>
        /// <param name="entryName">Payload path.</param>
        private static void ValidateFoundationTypes(MetadataReader metadata, bool canonical, string entryName)
        {
            var requiredTypes = new HashSet<string>(["System.Windows.DependencyObject", "System.Windows.DependencyProperty"], StringComparer.Ordinal);
            foreach (var handle in metadata.TypeDefinitions)
            {
                var type = metadata.GetTypeDefinition(handle);
                var name = metadata.GetString(type.Name);
                if (!canonical && name != "<Module>")
                {
                    throw new InvalidDataException($"Legacy shim contains an implementation TypeDef: {name}.");
                }

                _ = requiredTypes.Remove($"{metadata.GetString(type.Namespace)}.{name}");
            }

            if (canonical ? requiredTypes.Count == 0 : metadata.ExportedTypes.Count > 0)
            {
                return;
            }

            throw new InvalidDataException($"Missing canonical foundation definitions or legacy forwarders: {entryName}.");
        }
    }

    /// <summary>Validates managed and native payloads in a package.</summary>
    internal static class PackagePayloadInspector
    {
        /// <summary>Identifies the SDK package with special payload rules.</summary>
        private const string SdkPackageId = "RPF.Sdk";

        /// <summary>Validates all payload types applicable to the package.</summary>
        /// <param name="archive">Package archive to inspect.</param>
        /// <param name="id">Package ID.</param>
        /// <param name="version">Package version.</param>
        /// <param name="allowPartialNative">Whether partial native RID coverage is accepted.</param>
        /// <param name="nativeReports">Receives native RID coverage reports.</param>
        internal static void Validate(ZipArchive archive, string id, string version, bool allowPartialNative, List<string> nativeReports)
        {
            ManagedBrowserPackageInspector.Validate(archive, id);
            var nativeDefinition = NativePackageInspector.GetDefinition(id);
            if (nativeDefinition is not null)
            {
                NativePackageInspector.ValidateAssets(archive, nativeDefinition.Value, allowPartialNative, nativeReports);
            }

            ValidateManagedAssemblies(archive, id);
            ManipulationsPackageInspector.Validate(archive, id);
            PresentationUIPackageInspector.Validate(archive, id);
            UIAutomationPackageInspector.Validate(archive, id);
            EnumOwnerPackageInspector.Validate(archive, id);
            if (id != SdkPackageId)
            {
                return;
            }

            SdkPackageInspector.Validate(archive, version);
        }

        /// <summary>Checks that managed DLL payloads have approved assembly identities.</summary>
        /// <param name="archive">Package archive to inspect.</param>
        /// <param name="packageId">Package ID owning the managed payloads.</param>
        private static void ValidateManagedAssemblies(ZipArchive archive, string packageId)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in archive.Entries)
            {
                if (!entry.FullName.StartsWith("lib/", StringComparison.Ordinal) || !entry.FullName.EndsWith(".dll", StringComparison.Ordinal))
                {
                    continue;
                }

                if (!seen.Add(entry.FullName))
                {
                    throw new InvalidDataException($"Duplicate managed payload in {packageId}: {entry.FullName}.");
                }

                ManagedAssemblyInspector.Validate(entry, packageId);
            }
        }
    }

    /// <summary>Requires the managed Servo bridge without bundling an external engine.</summary>
    internal static class ManagedBrowserPackageInspector
    {
        /// <summary>Checks managed payloads and rejects bundled native assets.</summary>
        /// <param name="archive">The package archive.</param>
        /// <param name="id">The package identity.</param>
        internal static void Validate(ZipArchive archive, string id)
        {
            if (id != BrowserPackageId)
            {
                return;
            }

            var expected = new HashSet<string>(StringComparer.Ordinal)
            {
                "lib/net10.0/RPF.Browser.Servo.dll",
                "lib/net11.0/RPF.Browser.Servo.dll",
            };
            foreach (var entry in archive.Entries)
            {
                if (entry.FullName.Split('/').Contains(NativeSegment, StringComparer.Ordinal))
                {
                    throw new InvalidDataException($"The managed browser package cannot bundle native assets: {entry.FullName}.");
                }

                if (entry.FullName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) && !expected.Remove(entry.FullName))
                {
                    throw new InvalidDataException($"Unexpected or duplicate browser DLL: {entry.FullName}.");
                }
            }

            if (expected.Count == 0)
            {
                return;
            }

            throw new InvalidDataException("The browser package must contain the managed bridge for both target frameworks.");
        }
    }

    /// <summary>Requires the two canonical managed assets of the UI Automation enum package.</summary>
    internal static class UIAutomationPackageInspector
    {
        /// <summary>Checks every DLL entry, including duplicate and misplaced assets.</summary>
        /// <param name="archive">Package archive.</param>
        /// <param name="id">Package identity.</param>
        internal static void Validate(ZipArchive archive, string id)
        {
            if (id != "RPF.UIAutomationTypes")
            {
                return;
            }

            var expected = new HashSet<string>(StringComparer.Ordinal)
            {
                "lib/net10.0/UIAutomationTypes.dll",
                "lib/net11.0/UIAutomationTypes.dll",
            };
            var satellites = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in archive.Entries)
            {
                if (entry.FullName.StartsWith("lib/", StringComparison.Ordinal) && entry.FullName.EndsWith(".resources.dll", StringComparison.Ordinal))
                {
                    if (!satellites.Add(entry.FullName))
                    {
                        throw new InvalidDataException($"Duplicate UI Automation satellite: {entry.FullName}.");
                    }

                    continue;
                }

                if (!entry.FullName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!expected.Remove(entry.FullName))
                {
                    throw new InvalidDataException($"Unexpected or duplicate UI Automation DLL entry: {entry.FullName}.");
                }
            }

            if (expected.Count == 0)
            {
                return;
            }

            throw new InvalidDataException("UI Automation package must contain exactly one canonical DLL for each of net10.0 and net11.0.");
        }
    }

    /// <summary>Requires exactly the two canonical PresentationUI assemblies.</summary>
    internal static class PresentationUIPackageInspector
    {
        /// <summary>Rejects missing, duplicate and misplaced managed payloads.</summary>
        /// <param name="archive">The package archive.</param>
        /// <param name="id">The package identity.</param>
        internal static void Validate(ZipArchive archive, string id)
        {
            if (id != "RPF.PresentationUI")
            {
                return;
            }

            var expected = new HashSet<string>(StringComparer.Ordinal)
            {
                "lib/net10.0/PresentationUI.dll",
                "lib/net11.0/PresentationUI.dll",
            };
            foreach (var entry in archive.Entries)
            {
                if (entry.FullName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) && !expected.Remove(entry.FullName))
                {
                    throw new InvalidDataException($"Unexpected or duplicate PresentationUI DLL: {entry.FullName}.");
                }
            }

            if (expected.Count == 0)
            {
                return;
            }

            throw new InvalidDataException("PresentationUI must contain exactly one canonical DLL for each target framework.");
        }
    }

    /// <summary>Requires exactly four canonical DLL assets for each newly admitted enum owner.</summary>
    internal static class EnumOwnerPackageInspector
    {
        /// <summary>Rejects missing, duplicate, misplaced, and additional owner DLL assets.</summary>
        /// <param name="archive">Package archive.</param>
        /// <param name="id">Package identity.</param>
        internal static void Validate(ZipArchive archive, string id)
        {
            if (!IsEnumOwnerPackageId(id))
            {
                return;
            }

            var owner = id["RPF.".Length..];
            var expected = new HashSet<string>(StringComparer.Ordinal)
            {
                $"lib/net10.0/{owner}.dll",
                $"lib/net11.0/{owner}.dll",
            };
            foreach (var entry in archive.Entries)
            {
                if (!entry.FullName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!expected.Remove(entry.FullName))
                {
                    throw new InvalidDataException($"Unexpected or duplicate enum owner DLL in {id}: {entry.FullName}.");
                }
            }

            if (expected.Count == 0)
            {
                return;
            }

            throw new InvalidDataException($"{id} must contain exactly one canonical DLL for each of net10.0 and net11.0.");
        }

        /// <summary>Identifies package IDs requiring the strict enum-owner policy.</summary>
        /// <param name="id">Package ID to classify.</param>
        /// <returns>Whether the package owns an admitted enum contract.</returns>
        internal static bool IsEnumOwnerPackageId(string id) =>
            id is "RPF.UIAutomationClient" or "RPF.UIAutomationProvider" or "RPF.ReachFramework" or "RPF.System.Printing" ||
            IsThemeOwnerPackageId(id);

        /// <summary>Identifies the exact admitted theme package IDs.</summary>
        /// <param name="id">Package ID to classify.</param>
        /// <returns>Whether the package owns an admitted theme contract.</returns>
        private static bool IsThemeOwnerPackageId(string id) =>
            id is "RPF.PresentationFramework.Aero" or "RPF.PresentationFramework.Aero2" or "RPF.PresentationFramework.AeroLite" or
                "RPF.PresentationFramework.Classic" or "RPF.PresentationFramework.Luna" or "RPF.PresentationFramework.Royale" or "RPF.PresentationFramework.Fluent";
    }

    /// <summary>Requires the two canonical managed assets of the BCL-only manipulations package.</summary>
    internal static class ManipulationsPackageInspector
    {
        /// <summary>Checks the complete DLL entry set, including duplicate and misplaced assets.</summary>
        /// <param name="archive">Package archive to inspect.</param>
        /// <param name="id">Package ID.</param>
        internal static void Validate(ZipArchive archive, string id)
        {
            if (id != "RPF.Input.Manipulations")
            {
                return;
            }

            var expected = new HashSet<string>(StringComparer.Ordinal)
            {
                "lib/net10.0/System.Windows.Input.Manipulations.dll",
                "lib/net11.0/System.Windows.Input.Manipulations.dll",
            };
            foreach (var entry in archive.Entries)
            {
                if (!entry.FullName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!expected.Remove(entry.FullName))
                {
                    throw new InvalidDataException($"Unexpected or duplicate manipulations DLL entry: {entry.FullName}.");
                }
            }

            if (expected.Count == 0)
            {
                return;
            }

            throw new InvalidDataException("Manipulations package must contain exactly one canonical DLL for each of net10.0 and net11.0.");
        }
    }

    /// <summary>Validates native payload paths and RID coverage.</summary>
    internal static class NativePackageInspector
    {
        /// <summary>Required RID count for complete native coverage.</summary>
        private const int RequiredRidCount = 6;

        /// <summary>Minimum RID count accepted when partial native coverage is enabled.</summary>
        private const int MinimumPartialRidCount = 1;

        /// <summary>Supported Windows, Linux, and macOS architecture identifiers.</summary>
        private static readonly string[] SupportedRids = ["win-x64", "win-arm64", "linux-x64", "linux-arm64", "osx-x64", "osx-arm64"];

        /// <summary>Returns the native adapter definition associated with a package ID.</summary>
        /// <param name="packageId">Package ID to resolve.</param>
        /// <returns>The adapter definition, or <see langword="null"/> when the package has no native adapter.</returns>
        internal static NativePackageDefinition? GetDefinition(string packageId) => packageId switch
        {
            BrowserPackageId => new NativePackageDefinition(BrowserPackageId, "rpf_servo"),
            _ => null,
        };

        /// <summary>Validates native files and reports their RID coverage.</summary>
        /// <param name="archive">Package archive to inspect.</param>
        /// <param name="definition">Adapter package definition.</param>
        /// <param name="allowPartialNative">Whether partial RID coverage is accepted.</param>
        /// <param name="nativeReports">Receives a coverage report.</param>
        internal static void ValidateAssets(ZipArchive archive, NativePackageDefinition definition, bool allowPartialNative, List<string> nativeReports)
        {
            var nativeRids = new HashSet<string>(StringComparer.Ordinal);
            var nativePaths = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in archive.Entries)
            {
                ValidateEntry(entry, definition, nativeRids, nativePaths);
            }

            ValidateCoverage(definition.PackageId, nativeRids, allowPartialNative, nativeReports);
        }

        /// <summary>Validates one native path and records its RID.</summary>
        /// <param name="entry">Archive entry to inspect.</param>
        /// <param name="definition">Adapter package definition.</param>
        /// <param name="nativeRids">RIDs encountered in the archive.</param>
        /// <param name="nativePaths">Native paths encountered in the archive.</param>
        private static void ValidateEntry(ZipArchiveEntry entry, NativePackageDefinition definition, HashSet<string> nativeRids, HashSet<string> nativePaths)
        {
            var segments = entry.FullName.Split('/');
            if (!segments.Contains(NativeSegment, StringComparer.Ordinal))
            {
                return;
            }

            if (IsNativeDirectory(entry, segments))
            {
                return;
            }

            ValidateNativeFile(entry, definition, segments, nativeRids, nativePaths);
        }

        /// <summary>Identifies a native RID directory entry.</summary>
        /// <param name="entry">Archive entry to inspect.</param>
        /// <param name="segments">Path segments from the entry name.</param>
        /// <returns><see langword="true"/> when the entry is a native RID directory.</returns>
        private static bool IsNativeDirectory(ZipArchiveEntry entry, string[] segments) => entry.FullName.EndsWith('/') && segments.Length == 4;

        /// <summary>Checks the path, RID, filename, and uniqueness of a native library.</summary>
        /// <param name="entry">Archive entry to validate.</param>
        /// <param name="definition">Adapter package definition.</param>
        /// <param name="segments">Path segments from the entry name.</param>
        /// <param name="nativeRids">RIDs encountered in the archive.</param>
        /// <param name="nativePaths">Native paths encountered in the archive.</param>
        private static void ValidateNativeFile(ZipArchiveEntry entry, NativePackageDefinition definition, string[] segments, HashSet<string> nativeRids, HashSet<string> nativePaths)
        {
            if (segments.Length != 4 || segments[0] != "runtimes" || segments[2] != NativeSegment || entry.FullName.EndsWith('/'))
            {
                throw new InvalidDataException($"Unexpected native payload path in {definition.PackageId}: {entry.FullName}.");
            }

            var rid = segments[1];
            if (!ContainsOrdinal(SupportedRids, rid))
            {
                throw new InvalidDataException($"Unsupported native RID in {definition.PackageId}: {rid}.");
            }

            var expectedName = NativeFileName(definition.FileStem, rid);
            if (segments[3] != expectedName)
            {
                throw new InvalidDataException($"Unexpected native file in {definition.PackageId} for {rid}: {segments[3]} (expected {expectedName}).");
            }

            if (nativePaths.Add(entry.FullName) && nativeRids.Add(rid))
            {
                return;
            }

            throw new InvalidDataException($"Duplicate native payload for {definition.PackageId} RID {rid}.");
        }

        /// <summary>Enforces required RID coverage and records included and missing RIDs.</summary>
        /// <param name="packageId">Package ID being checked.</param>
        /// <param name="nativeRids">RIDs found in the archive.</param>
        /// <param name="allowPartialNative">Whether partial RID coverage is accepted.</param>
        /// <param name="nativeReports">Receives a coverage report.</param>
        private static void ValidateCoverage(string packageId, HashSet<string> nativeRids, bool allowPartialNative, List<string> nativeReports)
        {
            if (packageId == BrowserPackageId && nativeRids.Count == 0)
            {
                return;
            }

            if (nativeRids.Count == 0)
            {
                throw new InvalidDataException($"{packageId} contains no supported native RID assets.");
            }

            var minimumCount = allowPartialNative ? MinimumPartialRidCount : RequiredRidCount;
            if (nativeRids.Count < minimumCount)
            {
                throw new InvalidDataException($"{packageId} requires at least {minimumCount} native RID assets.");
            }

            var included = SelectRids(nativeRids);
            var missing = SelectMissingRids(included);
            nativeReports.Add($"{packageId} native RIDs included: {string.Join(", ", included)}; missing: {(missing.Length == 0 ? "none" : string.Join(", ", missing))}.");
        }

        /// <summary>Returns present RIDs in the supported order.</summary>
        /// <param name="nativeRids">RIDs found in the archive.</param>
        /// <returns>Present RIDs ordered by <see cref="SupportedRids"/>.</returns>
        private static string[] SelectRids(HashSet<string> nativeRids)
        {
            var selected = new List<string>(nativeRids.Count);
            foreach (var rid in SupportedRids)
            {
                if (!nativeRids.Contains(rid))
                {
                    continue;
                }

                selected.Add(rid);
            }

            return selected.ToArray();
        }

        /// <summary>Returns supported RIDs absent from the package.</summary>
        /// <param name="included">RIDs present in the package.</param>
        /// <returns>Missing RIDs in supported order.</returns>
        private static string[] SelectMissingRids(string[] included)
        {
            var missing = new List<string>(SupportedRids.Length - included.Length);
            foreach (var rid in SupportedRids)
            {
                if (ContainsOrdinal(included, rid))
                {
                    continue;
                }

                missing.Add(rid);
            }

            return missing.ToArray();
        }

        /// <summary>Checks for an ordinal match in an array.</summary>
        /// <param name="values">Values to search.</param>
        /// <param name="value">Value to find.</param>
        /// <returns><see langword="true"/> when an ordinal match exists.</returns>
        private static bool ContainsOrdinal(string[] values, string value)
        {
            foreach (var candidate in values)
            {
                if (string.Equals(candidate, value, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Returns the platform-specific library filename for a RID.</summary>
        /// <param name="stem">Native library name without prefix or extension.</param>
        /// <param name="rid">Supported runtime identifier.</param>
        /// <returns>The expected native filename.</returns>
        private static string NativeFileName(string stem, string rid)
        {
            if (rid.StartsWith("win-", StringComparison.Ordinal))
            {
                return $"{stem}.dll";
            }

            var extension = rid.StartsWith("osx-", StringComparison.Ordinal) ? ".dylib" : ".so";
            return $"lib{stem}{extension}";
        }
    }

    /// <summary>Checks assembly identities in managed package assets.</summary>
    internal static class ManagedAssemblyInspector
    {
        /// <summary>The canonical WPF assembly public key.</summary>
        private const string WpfPublicKey = "0024000004800000940000000602000000240000525341310004000001000100B5FC90E7027F67871E773A8FDE8938C81DD402BA65B9201D60593E96C492651E" +
            "889CC13F1415EBB53FAC1131AE0BD333C5EE6021672D9718EA31A8AEBD0DA0072F25D87DBA6FC90FFD598ED4DA35E44C398C454307E8E33B8426143DAEC9F596836F97C8F74750E5975C64E2189F45DEF46B2A2B1247ADC3652BF5C308055DA9";

        /// <summary>ECMA public key used by canonical WPF assemblies.</summary>
        private const string EcmaPublicKey = "00000000000000000400000000000000";

        /// <summary>Rejects DLLs whose assembly identity is outside the supported first-party set.</summary>
        /// <param name="entry">Managed DLL archive entry to inspect.</param>
        /// <param name="packageId">Package ID owning the managed DLL.</param>
        internal static void Validate(ZipArchiveEntry entry, string packageId)
        {
            using var stream = entry.Open();
            using var copy = new MemoryStream();
            stream.CopyTo(copy);
            copy.Position = 0;
            using var pe = new PEReader(copy);
            var metadata = pe.GetMetadataReader();
            var assembly = metadata.GetString(metadata.GetAssemblyDefinition().Name);
            if (assembly.EndsWith(".resources", StringComparison.Ordinal))
            {
                ValidateSatellite(entry, metadata, assembly, packageId);
                return;
            }

            if (packageId == "RPF.Input.Manipulations")
            {
                ValidateManipulations(entry, metadata, assembly);
                return;
            }

            if (packageId == "RPF.Ribbon")
            {
                ValidateRibbon(entry, metadata, assembly);
                return;
            }

            if (packageId == "RPF.PresentationUI")
            {
                ValidatePresentationUI(entry, metadata, assembly);
                return;
            }

            ValidateBrowserIdentity(packageId, assembly);

            if (EnumOwnerPackageInspector.IsEnumOwnerPackageId(packageId))
            {
                ValidateEnumOwner(entry, metadata, assembly, packageId["RPF.".Length..]);
                return;
            }

            if (IsSupportedAssemblyName(assembly, packageId))
            {
                return;
            }

            if (assembly == "System.Windows.Extensions" && packageId == SystemXamlPackageId)
            {
                ValidateExtensions(entry, copy.ToArray());
                return;
            }

            throw new InvalidDataException($"Unexpected managed payload {assembly}.");
        }

        /// <summary>Requires the browser bridge to use its own assembly identity.</summary>
        /// <param name="packageId">The owning package identity.</param>
        /// <param name="assembly">The declared assembly name.</param>
        private static void ValidateBrowserIdentity(string packageId, string assembly)
        {
            if (packageId != BrowserPackageId || assembly == BrowserPackageId)
            {
                return;
            }

            throw new InvalidDataException($"Unexpected browser assembly identity: {assembly}.");
        }

        /// <summary>Checks that a resource satellite belongs to its package and culture directory.</summary>
        /// <param name="entry">The satellite entry.</param>
        /// <param name="metadata">The satellite metadata.</param>
        /// <param name="assembly">The declared assembly name.</param>
        /// <param name="packageId">The owning package.</param>
        private static void ValidateSatellite(ZipArchiveEntry entry, MetadataReader metadata, string assembly, string packageId)
        {
            var owner = packageId switch
            {
                "RPF.PresentationCore" => "PresentationCore",
                "RPF.PresentationFramework" => "PresentationFramework",
                "RPF.UIAutomationTypes" => "UIAutomationTypes",
                _ => string.Empty,
            };
            var parts = entry.FullName.Split('/');
            var definition = metadata.GetAssemblyDefinition();
            var culture = metadata.GetString(definition.Culture);
            if (ValidSatellitePath(parts, owner, assembly, culture) &&
                definition.Version == new Version(10, 0, 0, 0) &&
                Convert.ToHexString(metadata.GetBlobBytes(definition.PublicKey)) == WpfPublicKey &&
                definition.Flags == System.Reflection.AssemblyFlags.PublicKey)
            {
                return;
            }

            throw new InvalidDataException($"Unexpected satellite identity or payload path: {entry.FullName}.");
        }

        /// <summary>Checks the expected package-owner, framework and culture path.</summary>
        /// <param name="parts">Path segments.</param>
        /// <param name="owner">The expected owner assembly.</param>
        /// <param name="assembly">The satellite assembly name.</param>
        /// <param name="culture">The declared culture.</param>
        /// <returns>Whether the path matches the satellite identity.</returns>
        private static bool ValidSatellitePath(string[] parts, string owner, string assembly, string culture) =>
            owner.Length != 0 && parts.Length == 4 && parts[0] == "lib" &&
            parts[1] is "net10.0" or "net11.0" && parts[2] == culture && culture.Length != 0 &&
            assembly == $"{owner}.resources" && parts[3] == $"{assembly}.dll";

        /// <summary>Validates the reviewed genuine Extensions payload.</summary>
        /// <param name="entry">Payload archive entry.</param>
        /// <param name="payload">Assembly bytes.</param>
        private static void ValidateExtensions(ZipArchiveEntry entry, byte[] payload)
        {
            var framework = entry.FullName.Split('/')[1];
            var expected = framework switch
            {
                "net10.0" or "net11.0" => "54163AEF0B78412550C50FFE0826E53B6F39DD3CC718D1EB9D16B73C27FD75F9",
                _ => throw new InvalidDataException($"Unreviewed Extensions framework {framework}."),
            };
            var hash = SHA256.HashData(payload);
            if (entry.FullName == $"lib/{framework}/System.Windows.Extensions.dll" && CryptographicOperations.FixedTimeEquals(hash, Convert.FromHexString(expected)))
            {
                return;
            }

            throw new InvalidDataException($"Unapproved genuine Extensions payload {entry.FullName}: {Convert.ToHexString(hash)}.");
        }

        /// <summary>Identifies first-party assemblies and the permission assembly owned by the XAML package.</summary>
        /// <param name="assembly">Assembly name declared by the DLL.</param>
        /// <param name="packageId">The owning package identity.</param>
        /// <returns>Whether the assembly is supported.</returns>
        private static bool IsSupportedAssemblyName(string assembly, string packageId) =>
            assembly.StartsWith("RPF.", StringComparison.Ordinal) || assembly is "PresentationCore" or "PresentationFramework" or "PresentationUI" or
                FoundationAssemblyName or "System.Xaml" or "UIAutomationTypes" ||
            (assembly, packageId) is ("System.Security.Permissions", SystemXamlPackageId);

        /// <summary>Requires the canonical PresentationUI identity and payload path.</summary>
        /// <param name="entry">PresentationUI DLL archive entry to inspect.</param>
        /// <param name="metadata">Managed metadata read from the DLL.</param>
        /// <param name="assembly">Assembly name declared by the DLL.</param>
        private static void ValidatePresentationUI(ZipArchiveEntry entry, MetadataReader metadata, string assembly)
        {
            var definition = metadata.GetAssemblyDefinition();
            var framework = entry.FullName.Split('/')[1];
            if (assembly == "PresentationUI" && definition.Version == new Version(10, 0, 0, 0) &&
                metadata.GetString(definition.Culture).Length == 0 &&
                Convert.ToHexString(metadata.GetBlobBytes(definition.PublicKey)) == EcmaPublicKey &&
                definition.Flags == System.Reflection.AssemblyFlags.PublicKey &&
                entry.FullName == $"lib/{framework}/PresentationUI.dll")
            {
                return;
            }

            throw new InvalidDataException($"Unexpected PresentationUI assembly identity or payload path: {entry.FullName}.");
        }

        /// <summary>Requires the admitted enum owner's canonical WPF identity and payload path.</summary>
        /// <param name="entry">Managed DLL archive entry to inspect.</param>
        /// <param name="metadata">Managed metadata read from the DLL.</param>
        /// <param name="assembly">Assembly name declared by the DLL.</param>
        /// <param name="expectedAssembly">Canonical assembly name assigned to the owning package.</param>
        private static void ValidateEnumOwner(ZipArchiveEntry entry, MetadataReader metadata, string assembly, string expectedAssembly)
        {
            var definition = metadata.GetAssemblyDefinition();
            var framework = entry.FullName.Split('/')[1];
            if (assembly == expectedAssembly && definition.Version == new Version(10, 0, 0, 0) &&
                metadata.GetString(definition.Culture).Length == 0 &&
                Convert.ToHexString(metadata.GetBlobBytes(definition.PublicKey)) == WpfPublicKey &&
                definition.Flags == System.Reflection.AssemblyFlags.PublicKey &&
                entry.FullName == $"lib/{framework}/{expectedAssembly}.dll")
            {
                return;
            }

            throw new InvalidDataException($"Unexpected enum owner assembly identity or payload path: {entry.FullName}.");
        }

        /// <summary>Requires the canonical manipulations assembly identity.</summary>
        /// <param name="entry">Managed DLL archive entry to inspect.</param>
        /// <param name="metadata">Managed metadata read from the DLL.</param>
        /// <param name="assembly">Assembly name declared by the DLL.</param>
        private static void ValidateManipulations(ZipArchiveEntry entry, MetadataReader metadata, string assembly)
        {
            var definition = metadata.GetAssemblyDefinition();
            if (assembly == "System.Windows.Input.Manipulations" && definition.Version == new Version(10, 0, 0, 0) &&
                metadata.GetString(definition.Culture).Length == 0 &&
                Convert.ToHexString(metadata.GetBlobBytes(definition.PublicKey)) == EcmaPublicKey &&
                (definition.Flags & System.Reflection.AssemblyFlags.PublicKey) != 0)
            {
                return;
            }

            throw new InvalidDataException($"Unexpected manipulations assembly identity: {entry.FullName}.");
        }

        /// <summary>Requires the canonical Ribbon assembly identity and payload path.</summary>
        /// <param name="entry">Ribbon DLL archive entry to inspect.</param>
        /// <param name="metadata">Managed metadata read from the DLL.</param>
        /// <param name="assembly">Assembly name declared by the DLL.</param>
        private static void ValidateRibbon(ZipArchiveEntry entry, MetadataReader metadata, string assembly)
        {
            var definition = metadata.GetAssemblyDefinition();
            var framework = entry.FullName.Split('/')[1];
            if (assembly == "System.Windows.Controls.Ribbon" && definition.Version == new Version(10, 0, 0, 0) &&
                metadata.GetString(definition.Culture).Length == 0 &&
                Convert.ToHexString(metadata.GetBlobBytes(definition.PublicKey)) == EcmaPublicKey &&
                entry.FullName == $"lib/{framework}/System.Windows.Controls.Ribbon.dll")
            {
                return;
            }

            throw new InvalidDataException($"Unexpected Ribbon assembly identity or payload path: {entry.FullName}.");
        }
    }

    /// <summary>Validates the SDK package's tools and baked version.</summary>
    internal static class SdkPackageInspector
    {
        /// <summary>Required SDK tooling files.</summary>
        private static readonly string[] ExpectedEntries =
        [
            "Sdk/Sdk.props", "Sdk/Sdk.targets", "Sdk/DesktopNativeAssets.targets", "Sdk/WpfBootstrap.cs",
        "tools/net10.0/RPF.Xaml.Compiler.dll", "tools/net10.0/RPF.Xaml.Compiler.runtimeconfig.json",
    ];

        /// <summary>Checks required tools, absence of runtime assemblies, and the baked package version.</summary>
        /// <param name="archive">SDK package archive.</param>
        /// <param name="version">Package version declared in the nuspec.</param>
        internal static void Validate(ZipArchive archive, string version)
        {
            ValidateRequiredEntries(archive);
            ValidateNoRuntimeAssemblies(archive);
            ValidateVersion(archive, version);
        }

        /// <summary>Requires every SDK tooling file to be present.</summary>
        /// <param name="archive">SDK package archive.</param>
        private static void ValidateRequiredEntries(ZipArchive archive)
        {
            foreach (var expected in ExpectedEntries)
            {
                if (archive.GetEntry(expected) is null)
                {
                    throw new InvalidDataException($"SDK payload missing {expected}.");
                }
            }
        }

        /// <summary>Rejects SDK packages that embed runtime libraries.</summary>
        /// <param name="archive">SDK package archive.</param>
        private static void ValidateNoRuntimeAssemblies(ZipArchive archive)
        {
            foreach (var entry in archive.Entries)
            {
                if (entry.FullName.StartsWith("lib/", StringComparison.Ordinal))
                {
                    throw new InvalidDataException("SDK must delegate runtime dependencies to first-party packages.");
                }
            }
        }

        /// <summary>Requires the SDK props version to match the package version.</summary>
        /// <param name="archive">SDK package archive.</param>
        /// <param name="version">Package version declared in the nuspec.</param>
        private static void ValidateVersion(ZipArchive archive, string version)
        {
            using var props = archive.GetEntry("Sdk/Sdk.props")!.Open();
            var document = XDocument.Load(props);
            string? bakedVersion = null;
            foreach (var group in document.Root?.Elements("PropertyGroup") ?? [])
            {
                bakedVersion = group.Element("RPFVersion")?.Value ?? bakedVersion;
            }

            if (bakedVersion == version)
            {
                return;
            }

            throw new InvalidDataException($"SDK package version {version} differs from baked runtime version {bakedVersion}.");
        }
    }

    /// <summary>Checks the target frameworks represented by managed package assets.</summary>
    internal static class ManagedFrameworkInspector
    {
        /// <summary>The minimum supported macOS major version.</summary>
        private const int MinimumMacOSMajor = 12;

        /// <summary>Supported base target frameworks.</summary>
        private static readonly string[] Frameworks = ["net10.0", "net11.0"];

        /// <summary>Requires the package's managed DLL frameworks to match its supported targets.</summary>
        /// <param name="archive">Package archive to inspect.</param>
        /// <param name="id">Package ID.</param>
        internal static void Validate(ZipArchive archive, string id)
        {
            if (id == "RPF.Sdk" || id == FoundationFacadeId)
            {
                return;
            }

            var actual = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in archive.Entries)
            {
                if (!entry.FullName.StartsWith("lib/", StringComparison.Ordinal) || !entry.FullName.EndsWith(".dll", StringComparison.Ordinal))
                {
                    continue;
                }

                _ = actual.Add(entry.FullName.Split('/')[1]);
            }

            var expected = new HashSet<string>(Frameworks, StringComparer.Ordinal);
            if (id == "RPF.Reactive")
            {
                foreach (var framework in Frameworks)
                {
                    _ = expected.Add($"{framework}-windows7.0");
                }
            }

            if (id == "RPF.Platform")
            {
                ValidatePlatformFrameworks(actual, expected);
                return;
            }

            if (actual.SetEquals(expected))
            {
                return;
            }

            throw new InvalidDataException($"{id} framework assets differ: {string.Join(", ", actual)}.");
        }

        /// <summary>Accepts portable assets and an optional complete pair of versioned macOS assets.</summary>
        /// <param name="actual">The frameworks found in the package.</param>
        /// <param name="expected">The required portable frameworks.</param>
        private static void ValidatePlatformFrameworks(HashSet<string> actual, HashSet<string> expected)
        {
            var apple = new HashSet<string>(StringComparer.Ordinal);
            foreach (var framework in actual)
            {
                foreach (var baseline in Frameworks)
                {
                    var prefix = $"{baseline}-macos";
                    if (framework.StartsWith(prefix, StringComparison.Ordinal) &&
                        Version.TryParse(framework[prefix.Length..], out var version) && version.Major >= MinimumMacOSMajor)
                    {
                        if (!apple.Add(baseline))
                        {
                            throw new InvalidDataException($"Duplicate macOS framework for {baseline}.");
                        }

                        _ = expected.Add(framework);
                    }
                }
            }

            if ((apple.Count == 0 || apple.Count == Frameworks.Length) && actual.SetEquals(expected))
            {
                return;
            }

            throw new InvalidDataException($"RPF.Platform framework assets differ: {string.Join(", ", actual)}.");
        }
    }
}

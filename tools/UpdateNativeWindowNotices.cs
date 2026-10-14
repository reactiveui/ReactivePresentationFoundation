// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xml;
using System.Xml.Linq;

namespace RPF.Tools;

/// <summary>Validates and updates the repository's native window notice inventory and license text.</summary>
internal static class UpdateNativeWindowNotices
{
    /// <summary>Separates full notice blocks in the license file.</summary>
    private const string Separator = "\n======================================================================\n";

    /// <summary>SHA-256 pin for the reviewed Objective-C license text.</summary>
    private const string ObjcHash = "20712cc56fa04c36a9b960f216f8de9de7a40fd9e74bfd90dffe34de2e05df51";

    /// <summary>Base URL for reviewed objc2 release license files.</summary>
    private const string ObjcRepository = "https://raw.githubusercontent.com/madsmtm/objc2/";

    /// <summary>Repository-relative Linux target metadata path.</summary>
    private const string LinuxMetadata = "artifacts/local-linux/workspace/artifacts/browser-window-linux-runtime-metadata.json";

    /// <summary>Repository-relative macOS target metadata path.</summary>
    private const string MacMetadata = "artifacts/browser-window-macos-runtime-metadata.json";

    /// <summary>JSON property containing notice identifiers.</summary>
    private const string NoticeIdsKey = "noticeIds";

    /// <summary>JSON property containing the declared license.</summary>
    private const string LicenseKey = "license";

    /// <summary>JSON property containing source evidence records.</summary>
    private const string SourceEvidenceKey = "sourceEvidence";

    /// <summary>JSON property containing a source description.</summary>
    private const string SourceKey = "source";

    /// <summary>JSON property containing a crate name.</summary>
    private const string NameKey = "name";

    /// <summary>JSON property containing a crate version.</summary>
    private const string VersionKey = "version";

    /// <summary>JSON property containing a notice status.</summary>
    private const string StatusKey = "status";

    /// <summary>JSON property containing reviewer notes.</summary>
    private const string NotesKey = "notes";

    /// <summary>JSON property containing crate rows.</summary>
    private const string CratesKey = "crates";

    /// <summary>Prefix used for notice identifiers.</summary>
    private const string NoticePrefix = "notice-";

    /// <summary>JSON property containing a normalized text SHA-256 value.</summary>
    private const string NormalizedHashKey = "sha256NormalizedText";

    /// <summary>Reviewed Plasma protocol package directory name.</summary>
    private const string PlasmaPackage = "wayland-protocols-plasma-0.3.12";

    /// <summary>Minimum number of positional command-line arguments.</summary>
    private const int RequiredArgumentCount = 2;

    /// <summary>Number of newline characters separating a notice header from its text.</summary>
    private const int HeaderSeparatorLength = 2;

    /// <summary>Number of hash characters included in each notice identifier.</summary>
    private const int NoticeHashPrefixLength = 16;

    /// <summary>Number of audited runtime crate rows in the manifest.</summary>
    private const int AuditedCrateCount = 43;

    /// <summary>Number of newly audited Linux crate rows.</summary>
    private const int LinuxAddedCrateCount = 29;

    /// <summary>Number of newly audited macOS crate rows.</summary>
    private const int MacAddedCrateCount = 22;

    /// <summary>Number of crate rows in the preserved baseline.</summary>
    private const int BaselineCrateCount = 103;

    /// <summary>Number of full notice texts in the preserved baseline.</summary>
    private const int BaselineNoticeCount = 112;

    /// <summary>Expected number of distinct texts from the added crate rows.</summary>
    private const int AddedCrateNoticeCount = 21;

    /// <summary>Expected number of packaged Plasma protocol XML files.</summary>
    private const int PlasmaXmlCount = 30;

    /// <summary>Expected number of copyright blocks in packaged Plasma protocols.</summary>
    private const int PlasmaCopyrightCount = 29;

    /// <summary>Expected number of distinct packaged Plasma copyright blocks.</summary>
    private const int PlasmaDistinctCopyrightCount = 20;

    /// <summary>Timeout applied to upstream license requests, in seconds.</summary>
    private const int HttpTimeoutSeconds = 30;

    /// <summary>Scope statement written into the generated license preamble.</summary>
    private const string Scope =
        "Window extension: reviewed Linux/macOS normal-dependency union; inactive optional edges excluded and macro dependencies retained conservatively.\n" +
        "Apache-2.0 is retained for winit; both Apache-2.0 AND MIT texts are retained for dpi.\n" +
        "All packaged Plasma protocol copyright blocks and referenced SPDX license texts are carried conservatively; additional distribution review remains pending.\n" +
        "No macOS native assets are currently distributed. dispatch 0.2.0 declares MIT but has no resolved attributable license text.\n" +
        "Servo engine licensing is separate; the external Servo engine is not bundled by this notice inventory.";

    /// <summary>Shares connections across reviewed upstream license requests.</summary>
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(HttpTimeoutSeconds) };

    /// <summary>Formats the generated notice inventory with indentation.</summary>
    private static readonly JsonSerializerOptions InventoryJsonOptions = new() { WriteIndented = true };

    /// <summary>Runs the notice updater from the command line.</summary>
    /// <param name="arguments">Command-line arguments following the script name.</param>
    /// <returns>A task that completes after validation or application.</returns>
    private static Task Main(string[] arguments) => UpdateAsync(arguments, Console.Out);

    /// <summary>Validates notice inputs and writes updated files when apply mode is enabled.</summary>
    /// <param name="arguments">Command-line arguments following the script name.</param>
    /// <param name="output">Writer that receives validation and update status.</param>
    /// <returns>A task that completes after validation or application.</returns>
    private static async Task UpdateAsync(string[] arguments, TextWriter output)
    {
        var options = ReadOptions(arguments);

        var licensePath = Path.Combine(options.Root, "LICENSE");

        var inventoryPath = Path.Combine(options.Root, "docs", "native-clipboard-notices.json");

        var originalLicense = await File.ReadAllBytesAsync(licensePath).ConfigureAwait(false);

        var originalInventory = await File.ReadAllBytesAsync(inventoryPath).ConfigureAwait(false);

        var inventory = JsonNode.Parse(originalInventory)?.AsObject() ?? throw new InvalidDataException("Missing notice inventory.");

        var oldCrates = RequiredArray(inventory, CratesKey);

        var licenseText = Normalize(Encoding.UTF8.GetString(originalLicense).TrimStart('\uFEFF'));

        var blocks = licenseText.Split(Separator);

        var notices = ReadNotices(blocks);

        var manifest = ReadManifest();

        var baseline = ReadBaseline(oldCrates, manifest, notices);

        var linuxBytes = await File.ReadAllBytesAsync(Path.Combine(options.Root, LinuxMetadata)).ConfigureAwait(false);

        var macBytes = await File.ReadAllBytesAsync(Path.Combine(options.Root, MacMetadata)).ConfigureAwait(false);

        ValidateMetadata(linuxBytes, macBytes);

        var newRows = await CreateRowsAsync(manifest, options.Registry, options.ObjcLicense, linuxBytes, macBytes, notices).ConfigureAwait(false);

        ValidateAddedNotices(baseline, newRows);

        AddPlasmaNotices(newRows, options.Registry, notices);

        var crateRows = CombineRows(baseline, newRows);

        var mappings = BuildMappings(crateRows, notices);

        UpdateInventory(inventory, crateRows, notices.Count, linuxBytes, macBytes);

        var newLicense = BuildLicense(blocks[0], notices, mappings.AppliesTo, mappings.Sources);

        var newInventory = Encoding.UTF8.GetBytes($"{inventory.ToJsonString(InventoryJsonOptions)}\n");

        WriteStatus(output, $"Prepared {crateRows.Count} crate rows and {notices.Count} exact distinct notices; unresolved rows: 1; protocol distribution reviews pending: 1.");

        if (options.Apply)
        {
            ReplacePair(licensePath, originalLicense, newLicense, inventoryPath, originalInventory, newInventory);
            WriteStatus(output, "Applied LICENSE and docs/native-clipboard-notices.json.");
            return;
        }

        WriteStatus(output, "Validation completed without writes. Add --apply to write both files.");
    }

    /// <summary>Parses and validates the repository, registry, and optional license arguments.</summary>
    /// <param name="arguments">Command-line arguments following the script name.</param>
    /// <returns>Resolved paths and the selected apply mode.</returns>
    private static (string Root, string Registry, bool Apply, string? ObjcLicense) ReadOptions(string[] arguments)
    {
        if (arguments.Length < RequiredArgumentCount)
        {
            throw new ArgumentException(
                "Usage: dotnet run tools/UpdateNativeWindowNotices.cs -- <repository-root> <cargo-registry-source-root> [--objc-license <verified-license-file>] [--apply]");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(arguments[0]);

        ArgumentException.ThrowIfNullOrWhiteSpace(arguments[1]);

        var root = Path.GetFullPath(arguments[0]);

        var registry = Path.GetFullPath(arguments[1]);

        var apply = false;

        string? localObjcLicense = null;

        for (var index = RequiredArgumentCount; index < arguments.Length; index++)
        {
            if (arguments[index] is "--apply" && !apply)
            {
                apply = true;
                continue;
            }

            if (arguments[index] is "--objc-license" && localObjcLicense is null && index + 1 < arguments.Length)
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(arguments[index + 1]);
                index++;
                localObjcLicense = Path.GetFullPath(arguments[index]);
                continue;
            }

            throw new ArgumentException($"Unknown, duplicate, or incomplete option: {arguments[index]}");
        }

        if (!File.Exists(Path.Combine(root, "RPF.slnx")) || !Directory.Exists(registry))
        {
            throw new ArgumentException("The repository root and Cargo registry source directory must exist.");
        }

        return (root, registry, apply, localObjcLicense);
    }

    /// <summary>Reads full notice texts and verifies their identifiers against normalized hashes.</summary>
    /// <param name="blocks">License text split at the notice separator.</param>
    /// <returns>Notice identifier to exact normalized text mappings.</returns>
    private static Dictionary<string, string> ReadNotices(string[] blocks)
    {
        if (blocks.Length < 2)
        {
            throw new InvalidDataException("The existing LICENSE notice format is not recognized.");
        }

        var notices = new Dictionary<string, string>(StringComparer.Ordinal);

        for (var index = 1; index < blocks.Length; index++)
        {
            var block = blocks[index];

            var endOfId = block.IndexOf('\n');

            var endOfHeaders = block.IndexOf("\n\n", StringComparison.Ordinal);

            if (endOfId < 0 || endOfHeaders <= endOfId)
            {
                throw new InvalidDataException("Malformed existing notice block.");
            }

            var id = block[..endOfId];

            var text = Normalize(block[(endOfHeaders + HeaderSeparatorLength)..]);

            if (!string.Equals(id, NoticeId(text), StringComparison.Ordinal) || !notices.TryAdd(id, text))
            {
                throw new InvalidDataException($"Existing notice ID/hash mismatch or duplicate: {id}");
            }
        }

        return notices;
    }

    /// <summary>Returns the reviewed platform-aware crate manifest.</summary>
    /// <returns>Manifest rows containing crate name, version, platforms, and license evidence paths.</returns>
    private static List<string[]> ReadManifest()
    {
        // This manifest is the reviewed normal-dependency union, after optional-feature filtering.
        // The two macro crates are retained conservatively, as in the clipboard inventory.
        const string Manifest = """
        ahash|0.8.12|L|LICENSE-MIT
        as-raw-xcb-connection|1.0.1|L|LICENSE-MIT
        bitflags|1.3.2|M|LICENSE-MIT
        block2|0.5.1|M|@4fc083f1c6d6784577e38b0ee8dbd344481e2fd2
        calloop|0.13.0|L|LICENSE.txt
        calloop-wayland-source|0.3.0|L|LICENSE.txt
        core-foundation|0.9.4|M|LICENSE-MIT
        core-foundation-sys|0.8.7|M|LICENSE-MIT
        core-graphics|0.23.2|M|LICENSE-MIT
        core-graphics-types|0.1.3|M|LICENSE-MIT
        ctor|0.10.1|L|LICENSE-MIT
        cursor-icon|1.2.0|LM|LICENSE-MIT
        dispatch|0.2.0|M|?
        dpi|0.1.2|LM|LICENSE,LICENSE-LIBM-MIT
        errno|0.3.14|L|LICENSE-MIT
        foreign-types|0.5.0|M|LICENSE-MIT
        foreign-types-macros|0.2.4|M|LICENSE-MIT
        foreign-types-shared|0.3.1|M|LICENSE-MIT
        getrandom|0.3.4|L|LICENSE-MIT
        linux-raw-sys|0.4.15|L|LICENSE-MIT
        memmap2|0.9.11|L|LICENSE-MIT
        objc-sys|0.3.5|M|@4fc083f1c6d6784577e38b0ee8dbd344481e2fd2
        objc2|0.5.3|M|@5237cbf081d04ef75a1f6a207b4018e7c1ae7438
        objc2-app-kit|0.2.2|M|@e282618be4c3a3b9542957e0c8540e9588472ce8
        objc2-foundation|0.2.2|M|@e282618be4c3a3b9542957e0c8540e9588472ce8
        percent-encoding|2.3.2|L|LICENSE-MIT
        pin-project-lite|0.2.17|LM|LICENSE-MIT
        polling|3.11.0|L|LICENSE-MIT
        rustix|0.38.44|L|LICENSE-MIT
        slab|0.4.12|L|LICENSE
        smithay-client-toolkit|0.19.2|L|LICENSE.txt
        smol_str|0.2.2|LM|LICENSE-MIT
        softbuffer|0.4.8|LM|LICENSE-MIT
        thiserror|1.0.69|L|LICENSE-MIT
        thiserror-impl|1.0.69|L|LICENSE-MIT
        tiny-xlib|0.2.5|L|LICENSE-MIT.md
        tracing|0.1.44|LM|LICENSE
        tracing-core|0.1.36|LM|LICENSE
        wayland-csd-frame|0.3.0|L|LICENSE
        wayland-protocols-plasma|0.3.12|L|LICENSE.txt
        winit|0.30.12|LM|LICENSE
        xkbcommon-dl|0.4.2|L|LICENSE
        xkeysym|0.2.1|L|LICENSE-MIT
        """;

        var rows = new List<string[]>();

        foreach (var line in Manifest.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            rows.Add(line.Split('|'));
        }

        if (rows.Count != AuditedCrateCount)
        {
            throw new InvalidDataException("The audited manifest must contain exactly 43 crate versions.");
        }

        return rows;
    }

    /// <summary>Removes audited rows from the existing inventory and verifies its preserved baseline.</summary>
    /// <param name="oldCrates">Existing serialized crate rows.</param>
    /// <param name="manifest">Reviewed rows that will be regenerated.</param>
    /// <param name="notices">Existing notice texts keyed by identifier.</param>
    /// <returns>Unaffected baseline crate rows.</returns>
    private static List<JsonObject> ReadBaseline(JsonArray oldCrates, List<string[]> manifest, Dictionary<string, string> notices)
    {
        var ownedKeys = new HashSet<string>(StringComparer.Ordinal);

        foreach (var row in manifest)
        {
            _ = ownedKeys.Add($"{row[0]} {row[1]}");
        }

        var baseline = new List<JsonObject>();

        foreach (var node in oldCrates)
        {
            var row = node?.AsObject() ?? throw new InvalidDataException("Null crate row.");

            if (!ownedKeys.Contains(Key(row)))
            {
                baseline.Add(row);
            }
        }

        if (baseline.Count != BaselineCrateCount)
        {
            throw new InvalidDataException("Expected all 103 original clipboard crate rows.");
        }

        var baselineIds = CollectNoticeIds(baseline);

        if (baselineIds.Count != BaselineNoticeCount)
        {
            throw new InvalidDataException("The 112 original full notice texts must remain available.");
        }

        foreach (var id in baselineIds)
        {
            if (!notices.ContainsKey(id))
            {
                throw new InvalidDataException("The 112 original full notice texts must remain available.");
            }
        }

        return baseline;
    }

    /// <summary>Checks that both target metadata files match their reviewed SHA-256 pins.</summary>
    /// <param name="linuxBytes">Linux target metadata bytes.</param>
    /// <param name="macBytes">macOS target metadata bytes.</param>
    private static void ValidateMetadata(byte[] linuxBytes, byte[] macBytes)
    {
        if (HashesEqual(HashBytes(linuxBytes), "1abeba4752884eae541c515e716e21c44ccf10ed16c0234a598e51daf5379d3c") &&
            HashesEqual(HashBytes(macBytes), "3fb3dfdf06d24256357bd6389648ff6c026317f8741f736f93c60c022cf9f254"))
        {
            return;
        }

        throw new InvalidDataException("Target metadata changed from the reviewed snapshot; re-audit the manifest before updating notices.");
    }

    /// <summary>Creates inventory rows for each reviewed crate using target package metadata.</summary>
    /// <param name="manifest">Reviewed rows containing package and evidence data.</param>
    /// <param name="registry">Cargo registry source directory.</param>
    /// <param name="localObjcLicense">Optional local copy of the pinned Objective-C license text.</param>
    /// <param name="linuxBytes">Linux target metadata bytes.</param>
    /// <param name="macBytes">macOS target metadata bytes.</param>
    /// <param name="notices">Notice dictionary to receive exact license texts.</param>
    /// <returns>Generated crate rows.</returns>
    private static async Task<List<JsonObject>> CreateRowsAsync(
        List<string[]> manifest,
        string registry,
        string? localObjcLicense,
        byte[] linuxBytes,
        byte[] macBytes,
        Dictionary<string, string> notices)
    {
        var linuxPackages = Packages(linuxBytes);

        var macPackages = Packages(macBytes);

        var newRows = new List<JsonObject>();

        var upstreamTexts = new Dictionary<string, string>(StringComparer.Ordinal);

        var context = (Registry: registry, LocalObjcLicense: localObjcLicense, UpstreamTexts: upstreamTexts, Notices: notices);

        foreach (var row in manifest)
        {
            newRows.Add(await CreateRowAsync(row, context, linuxPackages, macPackages).ConfigureAwait(false));
        }

        return newRows;
    }

    /// <summary>Creates one serialized crate row and attaches its notice evidence.</summary>
    /// <param name="manifestRow">Reviewed manifest data for the crate.</param>
    /// <param name="context">License paths, validated upstream texts, and notice map.</param>
    /// <param name="linuxPackages">Linux target package index.</param>
    /// <param name="macPackages">macOS target package index.</param>
    /// <returns>The populated crate row.</returns>
    private static async Task<JsonObject> CreateRowAsync(
        string[] manifestRow,
        (string Registry, string? LocalObjcLicense, Dictionary<string, string> UpstreamTexts, Dictionary<string, string> Notices) context,
        Dictionary<string, JsonObject> linuxPackages,
        Dictionary<string, JsonObject> macPackages)
    {
        var packageName = manifestRow[0];
        var packageVersion = manifestRow[1];
        var platforms = manifestRow[2];
        var package = ResolvePackage(packageName, packageVersion, platforms, linuxPackages, macPackages);
        var declared = RequiredString(package[LicenseKey]);
        var selected = SelectedLicense(packageName);
        ValidateSelectedLicense(packageName, packageVersion, declared, selected);
        var ids = new JsonArray();
        var evidence = new JsonArray();
        var (rowStatus, rowNotes) = await AddRowEvidenceAsync(manifestRow, context, ids, evidence).ConfigureAwait(false);

        var newRow = new JsonObject
        {
            [NameKey] = packageName,
            [VersionKey] = packageVersion,
            ["declaredLicense"] = declared,
            ["selectedLicense"] = selected,
            [StatusKey] = rowStatus,
            [NoticeIdsKey] = ids,
            [SourceEvidenceKey] = evidence,
            [NotesKey] = rowNotes,
            ["auditedTargets"] = AuditedTargets(platforms),
        };

        if (packageName == "dispatch")
        {
            newRow["unresolvedEvidence"] = new JsonArray
            {
                (JsonNode)new JsonObject
                {
                    [SourceKey] = "crates.io package: dispatch-0.2.0/Cargo.toml",
                    ["licenseDeclaration"] = "MIT",
                },
                (JsonNode)new JsonObject
                {
                    [SourceKey] = "crates.io package: dispatch-0.2.0/.cargo_vcs_info.json",
                    ["releaseCommit"] = "82d6c7a5b75dc0c71c3f46f87bb6c16a476f7748",
                },
            };
        }

        return newRow;
    }

    /// <summary>Resolves a manifest package across all target platforms and checks license consistency.</summary>
    /// <param name="packageName">Crate name.</param>
    /// <param name="packageVersion">Crate version.</param>
    /// <param name="platforms">Manifest platform codes.</param>
    /// <param name="linuxPackages">Linux target package index.</param>
    /// <param name="macPackages">macOS target package index.</param>
    /// <returns>The package metadata shared by the listed platforms.</returns>
    private static JsonObject ResolvePackage(
        string packageName,
        string packageVersion,
        string platforms,
        Dictionary<string, JsonObject> linuxPackages,
        Dictionary<string, JsonObject> macPackages)
    {
        var key = $"{packageName} {packageVersion}";
        JsonObject? package = null;
        foreach (var platform in platforms)
        {
            var packages = platform == 'L' ? linuxPackages : macPackages;
            if (!packages.TryGetValue(key, out var candidate))
            {
                throw new InvalidDataException($"Audited package missing from target metadata: {key} ({platform})");
            }

            if (package is not null && !string.Equals(RequiredString(package[LicenseKey]), RequiredString(candidate[LicenseKey]), StringComparison.Ordinal))
            {
                throw new InvalidDataException($"Conflicting target license declarations: {key}");
            }

            package = candidate;
        }

        return package ?? throw new InvalidDataException("Missing target package.");
    }

    /// <summary>Returns the reviewed license expression selected for a crate.</summary>
    /// <param name="packageName">Crate name.</param>
    /// <returns>Selected license expression.</returns>
    private static string SelectedLicense(string packageName) =>
        packageName switch { "winit" => "Apache-2.0", "dpi" => "Apache-2.0 AND MIT", _ => "MIT" };

    /// <summary>Rejects changes to the reviewed winit and dpi license declarations.</summary>
    /// <param name="packageName">Crate name.</param>
    /// <param name="packageVersion">Crate version.</param>
    /// <param name="declared">License expression in target metadata.</param>
    /// <param name="selected">Reviewed license expression.</param>
    private static void ValidateSelectedLicense(string packageName, string packageVersion, string declared, string selected)
    {
        if (packageName is not ("winit" or "dpi") || string.Equals(declared, selected, StringComparison.Ordinal))
        {
            return;
        }

        throw new InvalidDataException($"Audited license declaration changed: {packageName} {packageVersion}");
    }

    /// <summary>Resolves a crate's license text and adds its source evidence.</summary>
    /// <param name="manifestRow">Reviewed manifest data for the crate.</param>
    /// <param name="context">License paths, validated upstream texts, and notice map.</param>
    /// <param name="ids">Row's notice ID array.</param>
    /// <param name="evidence">Row's source evidence array.</param>
    /// <returns>The crate's status and reviewer notes.</returns>
    private static async Task<(string Status, string Notes)> AddRowEvidenceAsync(
        string[] manifestRow,
        (string Registry, string? LocalObjcLicense, Dictionary<string, string> UpstreamTexts, Dictionary<string, string> Notices) context,
        JsonArray ids,
        JsonArray evidence)
    {
        var packageName = manifestRow[0];

        var rowNotes = packageName is "thiserror-impl" or "foreign-types-macros"
            ? "Macro dependency retained conservatively; not asserted to be linked runtime code."
            : string.Empty;
        if (manifestRow[3] == "?")
        {
            return ("unresolved-attributable-license-text", "MIT declared by packaged Cargo metadata. No attributable full license text found in the cached package or reviewed release source " +
                "(commit 82d6c7a5b75dc0c71c3f46f87bb6c16a476f7748). No copyright holder or permission text invented. " +
                "macOS distribution review remains pending; no macOS assets are currently distributed.");
        }

        if (manifestRow[3].StartsWith('@'))
        {
            var evidenceSource = $"{ObjcRepository}{manifestRow[3][1..]}/LICENSE.txt";
            var text = await ReadObjcTextAsync(evidenceSource, context.LocalObjcLicense, context.UpstreamTexts).ConfigureAwait(false);
            _ = AddText(text, evidenceSource, context.Notices, ids, evidence);
            rowNotes = "Steven Sheldon MIT text resolved from the reviewed release-commit LICENSE.txt; exact normalized SHA-256 pinned. No attribution inferred from Cargo authors.";
        }
        else
        {
            await AddPackageLicenseTextsAsync(manifestRow, context.Registry, context.Notices, ids, evidence).ConfigureAwait(false);
        }

        return ("complete", rowNotes);
    }

    /// <summary>Adds the package's declared license files to the notice map and row evidence.</summary>
    /// <param name="manifestRow">Reviewed manifest data for the crate.</param>
    /// <param name="registry">Cargo registry source directory.</param>
    /// <param name="notices">Notice text map to update.</param>
    /// <param name="ids">Row's notice ID array.</param>
    /// <param name="evidence">Row's source evidence array.</param>
    /// <returns>A task that completes after adding the license evidence.</returns>
    private static async Task AddPackageLicenseTextsAsync(
        string[] manifestRow,
        string registry,
        Dictionary<string, string> notices,
        JsonArray ids,
        JsonArray evidence)
    {
        var packageName = manifestRow[0];

        var packageVersion = manifestRow[1];

        foreach (var relative in manifestRow[3].Split(','))
        {
            var path = Path.Combine(registry, $"{packageName}-{packageVersion}", relative);
            _ = AddText(await File.ReadAllTextAsync(path).ConfigureAwait(false), $"crates.io package: {packageName}-{packageVersion}/{relative}", notices, ids, evidence);
        }
    }

    /// <summary>Loads and verifies the pinned Objective-C license text, reusing validated source text.</summary>
    /// <param name="evidenceSource">URL identifying the reviewed release license file.</param>
    /// <param name="localObjcLicense">Optional local license file path.</param>
    /// <param name="upstreamTexts">Cache of validated source texts.</param>
    /// <returns>The normalized pinned license text.</returns>
    private static async Task<string> ReadObjcTextAsync(
        string evidenceSource,
        string? localObjcLicense,
        Dictionary<string, string> upstreamTexts)
    {
        if (upstreamTexts.TryGetValue(evidenceSource, out var existingText))
        {
            return existingText;
        }

        var text = Normalize(localObjcLicense is null
            ? await Http.GetStringAsync(new Uri(evidenceSource)).ConfigureAwait(false)
            : await File.ReadAllTextAsync(localObjcLicense).ConfigureAwait(false));

        if (!HashesEqual(HashText(text), ObjcHash))
        {
            throw new InvalidDataException($"Pinned Objective-C license SHA-256 mismatch: {evidenceSource}");
        }

        if (!upstreamTexts.TryAdd(evidenceSource, text))
        {
            throw new InvalidDataException($"Duplicate Objective-C license source: {evidenceSource}");
        }

        return text;
    }

    /// <summary>Collects all notice identifiers referenced by crate rows.</summary>
    /// <param name="rows">Crate rows to inspect.</param>
    /// <returns>The distinct referenced notice identifiers.</returns>
    private static HashSet<string> CollectNoticeIds(List<JsonObject> rows)
    {
        var result = new HashSet<string>(StringComparer.Ordinal);

        foreach (var row in rows)
        {
            foreach (var id in RequiredArray(row, NoticeIdsKey))
            {
                _ = result.Add(RequiredString(id));
            }
        }

        return result;
    }

    /// <summary>Verifies that the reviewed new crate rows contribute the expected number of notices.</summary>
    /// <param name="baseline">Preserved crate rows.</param>
    /// <param name="newRows">Regenerated crate rows.</param>
    private static void ValidateAddedNotices(List<JsonObject> baseline, List<JsonObject> newRows)
    {
        var baselineIds = CollectNoticeIds(baseline);

        var crateTextIds = CollectNoticeIds(newRows);

        crateTextIds.ExceptWith(baselineIds);

        if (crateTextIds.Count == AddedCrateNoticeCount)
        {
            return;
        }

        throw new InvalidDataException("The reviewed crate license extension must contribute exactly 21 distinct full texts.");
    }

    /// <summary>Adds every packaged Plasma copyright block and referenced SPDX text to its crate row.</summary>
    /// <param name="newRows">Regenerated crate rows.</param>
    /// <param name="registry">Cargo registry source directory.</param>
    /// <param name="notices">Notice texts to receive the packaged license blocks.</param>
    private static void AddPlasmaNotices(List<JsonObject> newRows, string registry, Dictionary<string, string> notices)
    {
        var plasma = FindPlasmaRow(newRows);

        var plasmaRoot = Path.Combine(registry, PlasmaPackage);

        var xmlPaths = Directory.GetFiles(Path.Combine(plasmaRoot, "plasma-wayland-protocols", "src", "protocols"), "*.xml", SearchOption.AllDirectories);

        Array.Sort(xmlPaths, StringComparer.Ordinal);

        var xmlIds = new HashSet<string>(StringComparer.Ordinal);

        var copyrightCount = 0;

        foreach (var path in xmlPaths)
        {
            using var reader = XmlReader.Create(path, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });

            var document = XDocument.Load(reader, LoadOptions.PreserveWhitespace);

            foreach (var copyright in document.Descendants("copyright"))
            {
                copyrightCount++;
                var evidenceSource = $"crates.io package: {PlasmaPackage}/{Path.GetRelativePath(plasmaRoot, path).Replace('\\', '/')}#copyright";

                _ = xmlIds.Add(AddText(copyright.Value, evidenceSource, notices, RequiredArray(plasma, NoticeIdsKey), RequiredArray(plasma, SourceEvidenceKey)));
            }
        }

        if (xmlPaths.Length != PlasmaXmlCount || copyrightCount != PlasmaCopyrightCount || xmlIds.Count != PlasmaDistinctCopyrightCount)
        {
            throw new InvalidDataException("Plasma protocol audit changed: expected 30 XML files, 29 copyright blocks, and 20 distinct exact blocks.");
        }

        foreach (var spdx in "BSD-3-Clause|LGPL-2.1-or-later|MIT-CMU|MIT".Split('|'))
        {
            var relative = $"plasma-wayland-protocols/LICENSES/{spdx}.txt";

            _ = AddText(
                File.ReadAllText(Path.Combine(plasmaRoot, relative)),
                $"crates.io package: {PlasmaPackage}/{relative}",
                notices,
                RequiredArray(plasma, NoticeIdsKey),
                RequiredArray(plasma, SourceEvidenceKey));
        }

        plasma[StatusKey] = "notices-carried-distribution-review-pending";
        plasma[NotesKey] = "Crate MIT text, all 29 packaged XML copyright blocks (20 exact distinct texts), and all four referenced SPDX full texts are retained conservatively. " +
            "Embedded protocol terms include LGPL-2.1-or-later, MIT-CMU, BSD-3-Clause, and MIT. winit directly uses blur.xml (LGPL-2.1-or-later). " +
            "Source/distribution obligations and enabled generated-symbol coverage require additional review; carrying notices does not assert that obligations are satisfied.";
    }

    /// <summary>Finds the single Plasma crate row that receives protocol notice evidence.</summary>
    /// <param name="rows">Regenerated crate rows.</param>
    /// <returns>The Plasma crate row.</returns>
    private static JsonObject FindPlasmaRow(List<JsonObject> rows)
    {
        JsonObject? result = null;

        foreach (var row in rows)
        {
            if (RequiredString(row[NameKey]) != "wayland-protocols-plasma")
            {
                continue;
            }

            if (result is not null)
            {
                throw new InvalidDataException("Duplicate Plasma crate row.");
            }

            result = row;
        }

        return result ?? throw new InvalidDataException("Missing Plasma crate row.");
    }

    /// <summary>Clones the preserved rows, adds regenerated rows, and sorts by crate identity.</summary>
    /// <param name="baseline">Rows retained from the existing inventory.</param>
    /// <param name="newRows">Rows generated from the reviewed manifest.</param>
    /// <returns>Sorted crate rows for serialization.</returns>
    private static List<JsonObject> CombineRows(List<JsonObject> baseline, List<JsonObject> newRows)
    {
        var result = new List<JsonObject>();

        foreach (var row in baseline)
        {
            result.Add(row.DeepClone().AsObject());
        }

        result.AddRange(newRows);
        result.Sort(static (first, second) => string.CompareOrdinal(Key(first), Key(second)));
        return result;
    }

    /// <summary>Builds sorted crate and source mappings for every full notice text.</summary>
    /// <param name="crateRows">Complete crate inventory rows.</param>
    /// <param name="notices">Available notice texts keyed by identifier.</param>
    /// <returns>Mappings from notice IDs to applicable crates and evidence sources.</returns>
    private static (Dictionary<string, SortedSet<string>> AppliesTo, Dictionary<string, SortedSet<string>> Sources) BuildMappings(
        List<JsonObject> crateRows,
        Dictionary<string, string> notices)
    {
        var appliesTo = new Dictionary<string, SortedSet<string>>(StringComparer.Ordinal);

        var sources = new Dictionary<string, SortedSet<string>>(StringComparer.Ordinal);

        foreach (var crate in crateRows)
        {
            foreach (var node in RequiredArray(crate, NoticeIdsKey))
            {
                var id = RequiredString(node);

                if (!notices.ContainsKey(id))
                {
                    throw new InvalidDataException($"Referenced notice is absent: {id}");
                }

                AddMapping(appliesTo, id, Key(crate));
            }

            AddSourceMappings(crate, notices, sources);
        }

        foreach (var id in notices.Keys)
        {
            if (!appliesTo.ContainsKey(id) || !sources.ContainsKey(id))
            {
                throw new InvalidDataException("An existing or added full text would lose its crate/source mapping.");
            }
        }

        return (appliesTo, sources);
    }

    /// <summary>Validates a crate's source hashes and maps its evidence to full notice texts.</summary>
    /// <param name="crate">Crate row containing source evidence.</param>
    /// <param name="notices">Available full notice texts.</param>
    /// <param name="sources">Sorted source mappings to update.</param>
    private static void AddSourceMappings(
        JsonObject crate,
        Dictionary<string, string> notices,
        Dictionary<string, SortedSet<string>> sources)
    {
        foreach (var item in RequiredArray(crate, SourceEvidenceKey))
        {
            var sourceItem = item?.AsObject() ?? throw new InvalidDataException("Null source evidence.");

            var hash = RequiredString(sourceItem[NormalizedHashKey]);

            var id = $"{NoticePrefix}{hash[..NoticeHashPrefixLength]}";

            if (!notices.TryGetValue(id, out var text) || !HashesEqual(HashText(text), hash))
            {
                throw new InvalidDataException($"Source hash has no exact full text: {id}");
            }

            AddMapping(sources, id, RequiredString(sourceItem[SourceKey]));
        }
    }

    /// <summary>Replaces inventory rows and updates counts and reviewed metadata pins.</summary>
    /// <param name="inventory">Inventory object to update.</param>
    /// <param name="crateRows">Complete sorted crate rows.</param>
    /// <param name="noticeCount">Number of distinct notice texts.</param>
    /// <param name="linuxBytes">Reviewed Linux metadata bytes.</param>
    /// <param name="macBytes">Reviewed macOS metadata bytes.</param>
    private static void UpdateInventory(JsonObject inventory, List<JsonObject> crateRows, int noticeCount, byte[] linuxBytes, byte[] macBytes)
    {
        var serializedRows = new JsonArray();

        foreach (var row in crateRows)
        {
            serializedRows.Add((JsonNode)row);
        }

        inventory["crateCount"] = crateRows.Count;
        inventory["uniqueNoticeCount"] = noticeCount;
        inventory["unresolvedCount"] = 1;
        inventory["distributionReviewPendingCount"] = 1;
        inventory[CratesKey] = serializedRows;
        inventory["windowRuntimeAudit"] = new JsonObject
        {
            [SourceKey] = "Reviewed 2026-10-14 normal-dependency union with optional-feature activation filtering; macro dependencies retained conservatively",
            ["addedCrateCount"] = AuditedCrateCount,
            ["linuxAddedCrateCount"] = LinuxAddedCrateCount,
            ["macosAddedCrateCount"] = MacAddedCrateCount,
            ["excludedInactiveOptionalEdges"] = StringArray("smol_str -> serde", "ctor -> dtor", "flate2 -> zlib-rs"),
            ["linuxMetadata"] = LinuxMetadata,
            ["linuxMetadataSha256"] = HashBytes(linuxBytes),
            ["macosMetadata"] = MacMetadata,
            ["macosMetadataSha256"] = HashBytes(macBytes),
            ["macosAssetsCurrentlyDistributed"] = false,
            ["objcLicenseSha256NormalizedText"] = ObjcHash,
            ["plasmaProtocolPolicy"] = "All packaged protocols included conservatively; source/distribution review pending",
        };
    }

    /// <summary>Builds normalized license text with sorted identifiers, crate mappings, and source records.</summary>
    /// <param name="originalPreamble">Existing license preamble.</param>
    /// <param name="notices">Full notice texts keyed by identifier.</param>
    /// <param name="appliesTo">Sorted crate mappings for each notice.</param>
    /// <param name="sources">Sorted evidence sources for each notice.</param>
    /// <returns>UTF-8 bytes for the generated license file.</returns>
    private static byte[] BuildLicense(
        string originalPreamble,
        Dictionary<string, string> notices,
        Dictionary<string, SortedSet<string>> appliesTo,
        Dictionary<string, SortedSet<string>> sources)
    {
        var preamble = originalPreamble.Replace("Native clipboard runtime third-party notices", "Native window and clipboard runtime third-party notices", StringComparison.Ordinal)
            .Replace(
                "Notice sources resolved for all listed crate versions.",
                "Notice text for dispatch 0.2.0 remains unresolved. Plasma protocol source/distribution review remains pending.",
                StringComparison.Ordinal);

        if (!preamble.Contains(Scope, StringComparison.Ordinal))
        {
            preamble = $"{preamble}\n\n{Scope}";
        }

        var output = new StringBuilder(Normalize(preamble));

        var orderedIds = new string[notices.Count];

        notices.Keys.CopyTo(orderedIds, 0);
        Array.Sort(orderedIds, StringComparer.Ordinal);

        foreach (var id in orderedIds)
        {
            _ = output.Append(Separator).Append(id).Append("\nApplies to: ").AppendJoin(", ", appliesTo[id]).Append('\n');

            foreach (var evidenceSource in sources[id])
            {
                _ = output.Append("Source: ").Append(evidenceSource).Append('\n');
            }

            _ = output.Append('\n').Append(notices[id]);
        }

        return Encoding.UTF8.GetBytes(output.Append('\n').ToString());
    }

    /// <summary>Writes one updater status line to the configured command-line output.</summary>
    /// <param name="output">Destination text writer.</param>
    /// <param name="message">Status message to write.</param>
    private static void WriteStatus(TextWriter output, string message) => output.WriteLine(message);

    /// <summary>Normalizes line endings and removes trailing newline characters.</summary>
    /// <param name="text">Text to normalize.</param>
    /// <returns>Text with LF line endings and no trailing newline.</returns>
    private static string Normalize(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').TrimEnd('\n');

    /// <summary>Returns the lowercase SHA-256 digest of the supplied bytes.</summary>
    /// <param name="bytes">Input bytes.</param>
    /// <returns>Lowercase hexadecimal digest.</returns>
    private static string HashBytes(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    /// <summary>Hashes text after applying the notice line-ending normalization.</summary>
    /// <param name="text">Text to hash.</param>
    /// <returns>Lowercase SHA-256 digest of its normalized UTF-8 bytes.</returns>
    private static string HashText(string text) => HashBytes(Encoding.UTF8.GetBytes(Normalize(text)));

    /// <summary>Compares two hash strings without data-dependent early exit.</summary>
    /// <param name="firstHash">First hexadecimal hash.</param>
    /// <param name="secondHash">Second hexadecimal hash.</param>
    /// <returns><see langword="true"/> when the UTF-8 hash bytes match.</returns>
    private static bool HashesEqual(string firstHash, string secondHash) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(firstHash), Encoding.UTF8.GetBytes(secondHash));

    /// <summary>Creates the identifier used for a normalized notice text.</summary>
    /// <param name="text">Full notice text.</param>
    /// <returns>Notice prefix followed by the configured leading hash characters.</returns>
    private static string NoticeId(string text) => $"{NoticePrefix}{HashText(text)[..NoticeHashPrefixLength]}";

    /// <summary>Reads a required string value from a JSON node.</summary>
    /// <param name="node">Node expected to hold a string.</param>
    /// <returns>The string value.</returns>
    private static string RequiredString(JsonNode? node) => node?.GetValue<string>() ?? throw new InvalidDataException("Required JSON string is missing.");

    /// <summary>Reads a required array property from a JSON object.</summary>
    /// <param name="node">Object containing the array.</param>
    /// <param name="property">Serialized property name.</param>
    /// <returns>The required array.</returns>
    private static JsonArray RequiredArray(JsonObject node, string property) =>
        node[property]?.AsArray() ?? throw new InvalidDataException($"Required JSON array is missing: {property}");

    /// <summary>Returns the crate name and version used as its stable package key.</summary>
    /// <param name="row">Crate JSON object.</param>
    /// <returns>Name and version separated by one space.</returns>
    private static string Key(JsonObject row) => $"{RequiredString(row[NameKey])} {RequiredString(row[VersionKey])}";

    /// <summary>Creates JSON platform names from manifest platform codes.</summary>
    /// <param name="platforms">Manifest platform codes.</param>
    /// <returns>Platform names in manifest order.</returns>
    private static JsonArray AuditedTargets(string platforms)
    {
        var result = new JsonArray();

        foreach (var platform in platforms)
        {
            result.Add((JsonNode?)JsonValue.Create(platform == 'L' ? "linux" : "macos"));
        }

        return result;
    }

    /// <summary>Creates a JSON array containing the supplied strings.</summary>
    /// <param name="values">Strings to include.</param>
    /// <returns>A JSON array of string values.</returns>
    private static JsonArray StringArray(params ReadOnlySpan<string> values)
    {
        var result = new JsonArray();

        foreach (var value in values)
        {
            result.Add((JsonNode?)JsonValue.Create(value));
        }

        return result;
    }

    /// <summary>Indexes target metadata packages by crate name and version.</summary>
    /// <param name="bytes">Serialized target metadata.</param>
    /// <returns>Package rows keyed by crate name and version.</returns>
    private static Dictionary<string, JsonObject> Packages(byte[] bytes)
    {
        var metadata = JsonNode.Parse(bytes)?.AsObject() ?? throw new InvalidDataException("Missing target metadata.");

        var result = new Dictionary<string, JsonObject>(StringComparer.Ordinal);

        foreach (var node in RequiredArray(metadata, "packages"))
        {
            var row = node?.AsObject() ?? throw new InvalidDataException("Null package row.");

            result.Add(Key(row), row);
        }

        return result;
    }

    /// <summary>Adds normalized full text and its source evidence to a crate row.</summary>
    /// <param name="raw">Source license text.</param>
    /// <param name="evidenceSource">Description of the text source.</param>
    /// <param name="notices">Notice text map.</param>
    /// <param name="ids">Row's notice ID array.</param>
    /// <param name="evidence">Row's source evidence array.</param>
    /// <returns>The generated notice identifier.</returns>
    private static string AddText(string raw, string evidenceSource, Dictionary<string, string> notices, JsonArray ids, JsonArray evidence)
    {
        var text = Normalize(raw);

        ArgumentException.ThrowIfNullOrWhiteSpace(text);

        var hash = HashText(text);

        var id = $"{NoticePrefix}{hash[..NoticeHashPrefixLength]}";

        ref var existing = ref CollectionsMarshal.GetValueRefOrAddDefault(notices, id, out var exists);

        if (exists && !string.Equals(existing, text, StringComparison.Ordinal))
        {
            throw new InvalidDataException($"Notice ID hash-prefix collision: {id}");
        }

        existing = text;
        ids.Add((JsonNode?)JsonValue.Create(id));
        evidence.Add((JsonNode)new JsonObject { [SourceKey] = evidenceSource, [NormalizedHashKey] = hash });
        return id;
    }

    /// <summary>Adds a value to a sorted mapping associated with a notice identifier.</summary>
    /// <param name="mappings">Mapping table to update.</param>
    /// <param name="id">Notice identifier key.</param>
    /// <param name="value">Crate or source value to add.</param>
    private static void AddMapping(Dictionary<string, SortedSet<string>> mappings, string id, string value)
    {
        ref var values = ref CollectionsMarshal.GetValueRefOrAddDefault(mappings, id, out _);

        values ??= new(StringComparer.Ordinal);
        _ = values.Add(value);
    }

    /// <summary>Replaces both files with snapshot guards and restores the first if the second replacement fails.</summary>
    /// <param name="firstPath">Path to the license file.</param>
    /// <param name="firstOriginal">Expected original license bytes.</param>
    /// <param name="firstResult">Generated license bytes.</param>
    /// <param name="secondPath">Path to the inventory file.</param>
    /// <param name="secondOriginal">Expected original inventory bytes.</param>
    /// <param name="secondResult">Generated inventory bytes.</param>
    private static void ReplacePair(string firstPath, byte[] firstOriginal, byte[] firstResult, string secondPath, byte[] secondOriginal, byte[] secondResult)
    {
        if (firstOriginal.AsSpan().SequenceEqual(firstResult) && secondOriginal.AsSpan().SequenceEqual(secondResult))
        {
            return;
        }

        var suffix = $".notices-{Guid.NewGuid():N}";

        var firstStage = $"{firstPath}{suffix}";

        var secondStage = $"{secondPath}{suffix}";

        var rollback = $"{firstPath}{suffix}.original";

        var firstReplaced = false;

        var completed = false;

        var restored = false;

        try
        {
            File.WriteAllBytes(firstStage, firstResult);
            File.WriteAllBytes(secondStage, secondResult);
            File.WriteAllBytes(rollback, firstOriginal);
            GuardSnapshot(firstPath, firstOriginal);
            GuardSnapshot(secondPath, secondOriginal);
            File.Move(firstStage, firstPath, true);
            firstReplaced = true;
            GuardSnapshot(secondPath, secondOriginal);
            File.Move(secondStage, secondPath, true);
            completed = true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            if (firstReplaced)
            {
                GuardSnapshot(firstPath, firstResult);
                File.Move(rollback, firstPath, true);
                restored = true;
            }

            throw;
        }
        finally
        {
            File.Delete(firstStage);
            File.Delete(secondStage);

            // Preserve the original if rollback itself failed, so recovery is reviewable.
            if (!firstReplaced || completed || restored)
            {
                File.Delete(rollback);
            }
        }
    }

    /// <summary>Throws if the current file bytes differ from the gathered snapshot.</summary>
    /// <param name="path">File to compare.</param>
    /// <param name="expected">Expected bytes.</param>
    private static void GuardSnapshot(string path, byte[] expected)
    {
        if (File.ReadAllBytes(path).AsSpan().SequenceEqual(expected))
        {
            return;
        }

        throw new IOException($"File changed while gathering notices; refusing to overwrite: {path}");
    }
}

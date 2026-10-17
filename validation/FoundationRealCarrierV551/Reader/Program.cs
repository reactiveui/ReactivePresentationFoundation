// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using System.Text.Json;

namespace FoundationRealCarrier.Reader;

/// <summary>Validates declared carrier routes without executing assembly code.</summary>
internal static class Program
{
    /// <summary>The required number of command arguments.</summary>
    private const int ArgumentCount = 5;

    /// <summary>The reviewed number of exported routes.</summary>
    private const int RouteCount = 25;

    /// <summary>The public nested type visibility value.</summary>
    private const int NestedPublicVisibility = 5;

    /// <summary>The exit code for invalid command arguments.</summary>
    private const int UsageExitCode = 2;

    /// <summary>The target framework argument index.</summary>
    private const int FrameworkArgument = 2;

    /// <summary>The selected owner role argument index.</summary>
    private const int RoleArgument = 3;

    /// <summary>The carrier image argument index.</summary>
    private const int CarrierArgument = 4;

    /// <summary>The output abstraction for validation receipts.</summary>
    private static readonly TextWriter _output = Console.Out;

    /// <summary>The output abstraction for command errors.</summary>
    private static readonly TextWriter _error = Console.Error;

    /// <summary>The reusable options for indented validation receipts.</summary>
    private static readonly JsonSerializerOptions _receiptOptions = new() { WriteIndented = true };

    /// <summary>Runs the metadata validation command.</summary>
    /// <param name="args">Pins, inventory, framework, role, and carrier paths.</param>
    /// <returns>Zero on success, one on validation failure, or two for usage errors.</returns>
    private static int Main(string[] args)
    {
        if (args.Length != ArgumentCount || args[RoleArgument] is not ("Compiler" or "Runtime"))
        {
            _error.WriteLine("usage: Reader reviewed-pins.json remaining-25.tsv tfm Compiler|Runtime carrier.dll");
            return UsageExitCode;
        }

        using JsonDocument pins = JsonDocument.Parse(File.ReadAllText(args[0]));
        JsonElement root = pins.RootElement;
        List<JsonElement> selected = SelectOwners(root, args[FrameworkArgument], args[RoleArgument]);
        List<string> failures = [];
        ValidatePins(root, selected, args[1], failures);
        string[] names = ReadNames(args[1]);
        using Image canonical = new(root.GetProperty("Canonical").GetProperty(nameof(Path)).GetString()!);
        using Image carrier = new(args[CarrierArgument]);
        List<Export> actual = carrier.Exports();
        ValidateImages(canonical, carrier, names, actual, failures);
        ValidateRoutes(canonical, carrier, names, actual, selected, failures);
        WriteReceipt(args, canonical, carrier, names, actual.Count, selected, failures);
        return failures.Count == 0 ? 0 : 1;
    }

    /// <summary>Selects the single reviewed framework and its physical owners.</summary>
    /// <param name="root">The reviewed pin document.</param>
    /// <param name="tfm">The selected target framework.</param>
    /// <param name="role">The compiler or runtime owner role.</param>
    /// <returns>The selected physical owner pins.</returns>
    private static List<JsonElement> SelectOwners(JsonElement root, string tfm, string role)
    {
        JsonElement framework = default;
        int matches = 0;
        foreach (JsonElement candidate in root.GetProperty("Frameworks").EnumerateArray())
        {
            if (candidate.GetProperty("Tfm").GetString() == tfm)
            {
                framework = candidate;
                matches++;
            }
        }

        if (matches != 1)
        {
            throw new InvalidOperationException("Expected exactly one reviewed framework.");
        }

        List<JsonElement> selected = [];
        selected.AddRange(framework.GetProperty(role).EnumerateArray());

        return selected;
    }

    /// <summary>Computes a source or artifact digest.</summary>
    /// <param name="path">The physical input file.</param>
    /// <returns>The lowercase SHA256 digest.</returns>
    private static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();

    /// <summary>Compares a file digest to its reviewed value in constant time.</summary>
    /// <param name="path">The physical input file.</param>
    /// <param name="expected">The reviewed hexadecimal digest.</param>
    /// <returns>Whether the digest matches.</returns>
    private static bool DigestMatches(string path, string expected) =>
        CryptographicOperations.FixedTimeEquals(Convert.FromHexString(Hash(path)), Convert.FromHexString(expected));

    /// <summary>Validates the canonical, compiler, inventory, and owner input pins.</summary>
    /// <param name="root">The reviewed pin document.</param>
    /// <param name="selected">The selected owner pins.</param>
    /// <param name="inventory">The route inventory path.</param>
    /// <param name="failures">The validation failure collection.</param>
    private static void ValidatePins(JsonElement root, List<JsonElement> selected, string inventory, List<string> failures)
    {
        CheckPin(root.GetProperty("Canonical"), failures);
        CheckPin(root.GetProperty("Compiler"), failures);
        if (!DigestMatches(inventory, root.GetProperty("Inventory").GetProperty("Sha256").GetString()!))
        {
            failures.Add("Inventory SHA256 mismatch.");
        }

        foreach (JsonElement pin in selected)
        {
            CheckPin(pin, failures);
        }
    }

    /// <summary>Validates a physical input against its reviewed pin.</summary>
    /// <param name="pin">The reviewed physical input pin.</param>
    /// <param name="failures">The validation failure collection.</param>
    private static void CheckPin(JsonElement pin, List<string> failures)
    {
        string path = pin.GetProperty(nameof(Path)).GetString()!;
        if (DigestMatches(path, pin.GetProperty("Sha256").GetString()!))
        {
            return;
        }

        failures.Add($"Input SHA256 mismatch: {path}");
    }

    /// <summary>Reads route names from the reviewed tab-separated inventory.</summary>
    /// <param name="path">The inventory path.</param>
    /// <returns>The ordered inventory route names.</returns>
    private static string[] ReadNames(string path)
    {
        string[] lines = File.ReadAllLines(path);
        string[] names = new string[lines.Length];
        for (int index = 0; index < lines.Length; index++)
        {
            names[index] = lines[index].Split('\t')[1];
        }

        return names;
    }

    /// <summary>Validates route counts and the complete standalone identities.</summary>
    /// <param name="canonical">The canonical metadata image.</param>
    /// <param name="carrier">The carrier metadata image.</param>
    /// <param name="names">The reviewed route inventory.</param>
    /// <param name="actual">The carrier export rows.</param>
    /// <param name="failures">The validation failure collection.</param>
    private static void ValidateImages(Image canonical, Image carrier, string[] names, List<Export> actual, List<string> failures)
    {
        HashSet<string> uniqueNames = new(names, StringComparer.Ordinal);
        if (names.Length != RouteCount || uniqueNames.Count != RouteCount || actual.Count != RouteCount)
        {
            failures.Add("Expected exactly 25 distinct canonical and carrier routes.");
        }

        if (carrier.Identity != new Identity("RPF.Validation.FoundationExternalCarrier", "10.0.0.0", "neutral", "null"))
        {
            failures.Add("Wrong standalone carrier identity.");
        }

        if (canonical.Identity == new Identity("WindowsBase", "10.0.0.0", "neutral", "31bf3856ad364e35"))
        {
            return;
        }

        failures.Add("Wrong canonical identity.");
    }

    /// <summary>Checks every reviewed canonical route and its physical definition.</summary>
    /// <param name="canonical">The canonical metadata image.</param>
    /// <param name="carrier">The carrier metadata image.</param>
    /// <param name="names">The reviewed route names.</param>
    /// <param name="actual">The carrier export rows.</param>
    /// <param name="selected">The selected physical owner pins.</param>
    /// <param name="failures">The validation failure collection.</param>
    private static void ValidateRoutes(Image canonical, Image carrier, string[] names, List<Export> actual, List<JsonElement> selected, List<string> failures)
    {
        List<Export> expected = canonical.Exports();
        List<Definition> local = carrier.Definitions();
        foreach (string name in names)
        {
            List<Export> canonicalRows = FindExports(expected, name);
            List<Export> carrierRows = FindExports(actual, name);
            if (canonicalRows.Count != 1 || carrierRows.Count != 1)
            {
                failures.Add($"{name}: route multiplicity mismatch.");
                continue;
            }

            Export route = canonicalRows[0];
            if (!RoutesEqual(route, carrierRows[0]))
            {
                failures.Add($"{name}: exact declared canonical route mismatch.");
            }

            if (FindDefinitions(local, name).Count != 0)
            {
                failures.Add($"{name}: local definition forbidden.");
            }

            ValidateOwner(route, name, selected, failures);
        }
    }

    /// <summary>Finds every export row for a complete route name.</summary>
    /// <param name="rows">The export rows.</param>
    /// <param name="name">The complete route name.</param>
    /// <returns>The matching rows, preserving multiplicity.</returns>
    private static List<Export> FindExports(List<Export> rows, string name)
    {
        List<Export> matches = [];
        foreach (Export row in rows)
        {
            if (row.Name == name)
            {
                matches.Add(row);
            }
        }

        return matches;
    }

    /// <summary>Finds every local definition of a complete route name.</summary>
    /// <param name="rows">The definition rows.</param>
    /// <param name="name">The complete route name.</param>
    /// <returns>The matching definition rows.</returns>
    private static List<Definition> FindDefinitions(List<Definition> rows, string name)
    {
        List<Definition> matches = [];
        foreach (Definition row in rows)
        {
            if (row.Name == name)
            {
                matches.Add(row);
            }
        }

        return matches;
    }

    /// <summary>Compares declared export fields including flags and nested parent route.</summary>
    /// <param name="expected">The canonical route.</param>
    /// <param name="actual">The observed route.</param>
    /// <returns>Whether every declared route field matches.</returns>
    private static bool RoutesEqual(Export expected, Export actual) =>
        expected.Namespace == actual.Namespace && expected.SimpleName == actual.SimpleName &&
        expected.Attributes == actual.Attributes && expected.IsForwarder == actual.IsForwarder &&
        expected.TypeDefinitionId == actual.TypeDefinitionId && expected.ImplementationKind == actual.ImplementationKind &&
        expected.ParentName == actual.ParentName && expected.Target == actual.Target;

    /// <summary>Validates the selected owner identity, definition count, and visibility.</summary>
    /// <param name="route">The canonical route.</param>
    /// <param name="name">The complete route name.</param>
    /// <param name="selected">The selected physical owner pins.</param>
    /// <param name="failures">The validation failure collection.</param>
    private static void ValidateOwner(Export route, string name, List<JsonElement> selected, List<string> failures)
    {
        List<JsonElement> owners = [];
        foreach (JsonElement pin in selected)
        {
            if (pin.GetProperty(nameof(Identity)).GetProperty("Name").GetString() == route.Target?.Name)
            {
                owners.Add(pin);
            }
        }

        if (owners.Count != 1)
        {
            failures.Add($"{name}: expected one selected physical owner.");
            return;
        }

        using Image owner = new(owners[0].GetProperty(nameof(Path)).GetString()!);
        List<Definition> definitions = FindDefinitions(owner.Definitions(), name);
        int visibility = name.Contains('+') ? NestedPublicVisibility : 1;
        if (owner.Identity == route.Target && definitions.Count == 1 && definitions[0].Visibility == visibility)
        {
            return;
        }

        failures.Add($"{name}: owner identity/TypeDef/visibility mismatch.");
    }

    /// <summary>Collects snapshots for the three reviewed dependency owners.</summary>
    /// <param name="selected">The selected physical owner pins.</param>
    /// <param name="names">The reviewed route inventory.</param>
    /// <returns>The physical owner evidence snapshots.</returns>
    private static List<object> OwnerReceipts(List<JsonElement> selected, string[] names)
    {
        List<object> receipts = [];
        foreach (JsonElement pin in selected)
        {
            string? name = pin.GetProperty(nameof(Identity)).GetProperty("Name").GetString();
            if (name is "System.IO.Packaging" or "System.Security.Permissions" or "System.ObjectModel")
            {
                using Image owner = new(pin.GetProperty(nameof(Path)).GetString()!);
                receipts.Add(owner.Snapshot(names));
            }
        }

        return receipts;
    }

    /// <summary>Writes the declared-route receipt and its physical evidence.</summary>
    /// <param name="args">The command arguments.</param>
    /// <param name="canonical">The canonical metadata image.</param>
    /// <param name="carrier">The carrier metadata image.</param>
    /// <param name="names">The reviewed route inventory.</param>
    /// <param name="count">The carrier route count.</param>
    /// <param name="selected">The selected physical owner pins.</param>
    /// <param name="failures">The validation failure collection.</param>
    private static void WriteReceipt(string[] args, Image canonical, Image carrier, string[] names, int count, List<JsonElement> selected, List<string> failures)
    {
        object receipt = new
        {
            Schema = "rpf.foundation-real-carrier.v551",
            MigrationReceipt = false,
            Tfm = args[FrameworkArgument],
            Role = args[RoleArgument],
            RouteCount = count,
            ExactDeclaredRoutesPass = failures.Count == 0,
            ExactDependencyClosurePass = false,
            Failures = failures,
            Canonical = canonical.Snapshot(names),
            Carrier = carrier.Snapshot(names),
            SelectedOwners = OwnerReceipts(selected, names),
            ReviewedPinsSha256 = Hash(args[0]),
            RuntimeReceipt = "PENDING: separate real consumer execution required",
        };
        _output.WriteLine(JsonSerializer.Serialize(receipt, _receiptOptions));
    }
}

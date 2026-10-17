// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root.
using System.Security.Cryptography;
using System.Text.Json;
using System.Diagnostics.CodeAnalysis;

[assembly: SuppressMessage("Performance", "CA1851:Possible multiple enumerations", Justification = "The unchanged V325 synthetic control helper intentionally constructs independent definition sets from the supplied enumerable; its source is retained byte-for-byte.", Scope = "member", Target = "~M:RPF.BuildTools.WindowsBaseMigrationGuard.ControlNode(RPF.BuildTools.WindowsBaseMigrationGuard.Identity,System.Collections.Generic.IEnumerable{System.String},System.Collections.Generic.Dictionary{System.String,RPF.BuildTools.WindowsBaseMigrationGuard.Identity})")]

namespace RPF.BuildTools;

/// <summary>Read-only actual-carrier closure diagnostic; never a shipping receipt.</summary>
public static partial class WindowsBaseMigrationGuard
{
    private static readonly JsonSerializerOptions ReceiptOptions = new() { WriteIndented = true };

    private static string Digest(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    private static void WriteNew<T>(string path, T value)
    {
        using FileStream output = new(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        JsonSerializer.Serialize(output, value, ReceiptOptions);
    }

    private static string Text(JsonElement value, string key) => value.GetProperty(key).GetString()!;

    private static Identity ReadPinIdentity(JsonElement value, bool reader = false)
    {
        string culture = Text(value, "Culture");
        return new(Text(value, "Name"), Text(value, "Version"), culture == "neutral" ? string.Empty : culture,
            Text(value, reader ? "PublicKeyToken" : "Token"));
    }

    private static byte[] ReadPinned(JsonElement pin, Dictionary<string, string> inputs)
    {
        string path = Text(pin, "Path"), hash = Text(pin, "Sha256");
        if (!Path.IsPathFullyQualified(path) || hash.Length != 64)
        {
            throw new InvalidDataException("Expected absolute path and SHA256.");
        }

        byte[] bytes = File.ReadAllBytes(path);
        if (Digest(bytes) != hash || (inputs.TryGetValue(path, out string? prior) && prior != hash))
        {
            throw new InvalidDataException("Physical SHA256 mismatch: " + path);
        }

        inputs[path] = hash;
        return bytes;
    }

    private static int Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "controls")
        {
            ValidateExternalRouteControls(args[1]);
            return 0;
        }

        if (args.Length != 3)
        {
            Console.Error.WriteLine("usage: Closure reviewed-pins.json paired-carriers.json new-output.json | controls new-output.json");
            return 2;
        }

        Dictionary<string, string> inputs = new(StringComparer.Ordinal);
        byte[] pinBytes = File.ReadAllBytes(args[0]);
        inputs.Add(Path.GetFullPath(args[0]), Digest(pinBytes));
        byte[] pairBytes = File.ReadAllBytes(args[1]);
        inputs.Add(Path.GetFullPath(args[1]), Digest(pairBytes));
        using JsonDocument pins = JsonDocument.Parse(pinBytes);
        using JsonDocument pairs = JsonDocument.Parse(pairBytes);
        List<object> reports = [];
        List<string> failures = [];
        HashSet<string> roles = new(StringComparer.Ordinal);
        foreach (JsonElement pair in pairs.RootElement.GetProperty("Roles").EnumerateArray())
        {
            string tfm = Text(pair, "Tfm"), role = Text(pair, "Role"), key = tfm + "/" + role;
            List<string> errors = [];
            List<object> physical = [], edges = [], routes = [];
            try
            {
                if (!roles.Add(key) || role is not ("Compiler" or "Runtime"))
                {
                    throw new InvalidDataException("Duplicate or invalid role.");
                }

                JsonElement framework = pins.RootElement.GetProperty("Frameworks").EnumerateArray().Single(x => Text(x, "Tfm") == tfm);
                Dictionary<Identity, ExternalRouteNode> graph = [];
                List<(Image Image, JsonElement Pin)> opened = [];
                try
                {
                    foreach (JsonElement pin in framework.GetProperty(role).EnumerateArray().Append(pair.GetProperty("Carrier")))
                    {
                        Image image = new(ReadPinned(pin, inputs));
                        opened.Add((image, pin));
                        if (image.Identity != ReadPinIdentity(pin.GetProperty("Identity")))
                        {
                            throw new InvalidDataException("Pinned full identity mismatch: " + Text(pin, "Path"));
                        }

                        if (pin.TryGetProperty("Mvid", out JsonElement expectedMvid) && image.Mvid != expectedMvid.GetString())
                        {
                            throw new InvalidDataException("Pinned MVID mismatch.");
                        }

                        AddExternalNode(graph, image.Node());
                        physical.Add(new { Path = Text(pin, "Path"), Sha256 = Text(pin, "Sha256"), image.Mvid, image.Identity });
                    }

                    ValidateExternalDefinitionOwners(graph);
                    Image carrier = opened[^1].Image;
                    if (carrier.Mvid != Text(pair.GetProperty("Carrier"), "Mvid") || carrier.Exports().Length != 25)
                    {
                        throw new InvalidDataException("Carrier MVID or exported row count mismatch.");
                    }

                    JsonElement canonicalPin = pins.RootElement.GetProperty("Canonical");
                    using Image canonical = new(ReadPinned(canonicalPin, inputs));
                    if (canonical.Identity != ReadPinIdentity(canonicalPin.GetProperty("Identity")))
                    {
                        throw new InvalidDataException("Canonical full identity mismatch.");
                    }
                    using JsonDocument receipt = JsonDocument.Parse(ReadPinned(pair.GetProperty("MetadataReceipt"), inputs));
                    JsonElement joined = receipt.RootElement;
                    JsonElement actual = joined.GetProperty("Carrier");
                    if (Text(joined, "Schema") != "rpf.foundation-real-carrier.v551" ||
                        Text(joined.GetProperty("Canonical"), "Sha256") != Text(canonicalPin, "Sha256") ||
                        Text(joined.GetProperty("Canonical"), "Path") != Text(canonicalPin, "Path") ||
                        Text(joined.GetProperty("Canonical"), "Mvid") != canonical.Mvid ||
                        ReadPinIdentity(joined.GetProperty("Canonical").GetProperty("Identity"), true) != canonical.Identity ||
                        Text(joined, "Tfm") != tfm || Text(joined, "Role") != role ||
                        Text(joined, "ReviewedPinsSha256") != Digest(pinBytes) ||
                        !joined.GetProperty("ExactDeclaredRoutesPass").GetBoolean() || joined.GetProperty("RouteCount").GetInt32() != 25 ||
                        joined.GetProperty("Failures").GetArrayLength() != 0 ||
                        Text(actual, "Path") != Text(pair.GetProperty("Carrier"), "Path") ||
                        Text(actual, "Sha256") != Text(pair.GetProperty("Carrier"), "Sha256") ||
                        Text(actual, "Mvid") != carrier.Mvid || ReadPinIdentity(actual.GetProperty("Identity"), true) != carrier.Identity)
                    {
                        throw new InvalidDataException("Actual V551 metadata receipt join failed.");
                    }

                    // The canonical 25-route/three-owner contract is authenticated by the joined V551 reader receipt.
                    // This loop audits all selected nodes and the actual compiler-emitted carrier, without pruning.
                    foreach ((Image image, JsonElement pin) in opened)
                    {
                        foreach (Identity reference in image.References())
                        {
                            bool pass = graph.ContainsKey(reference);
                            Identity[] selected = graph.Keys.Where(x => x.Name == reference.Name).ToArray();
                            edges.Add(new { Source = image.Identity, SourcePath = Text(pin, "Path"), Requested = reference, Selected = selected, ExactImagePresent = pass });
                            if (!pass)
                            {
                                errors.Add("Missing exact AssemblyRef: " + image.Identity + " -> " + reference);
                            }
                        }

                        foreach (Export export in image.Exports())
                        {
                            List<Identity> hops = [];
                            try
                            {
                                Identity destination = ResolveExternalRoute(graph, image.Identity, export.Name, hops);
                                routes.Add(new { Source = image.Identity, export.Name, Destination = destination, Hops = hops, Pass = true });
                            }
                            catch (InvalidDataException exception)
                            {
                                routes.Add(new { Source = image.Identity, export.Name, Hops = hops, Pass = false, Failure = exception.Message });
                                errors.Add(exception.Message);
                            }
                        }
                    }
                }
                finally
                {
                    foreach ((Image image, _) in opened)
                    {
                        image.Dispose();
                    }
                }
            }
            catch (Exception exception) when (exception is InvalidDataException or IOException or InvalidOperationException or ArgumentException or KeyNotFoundException or BadImageFormatException or JsonException)
            {
                errors.Add(exception.Message);
            }

            reports.Add(new { Tfm = tfm, Role = role, Pass = errors.Count == 0, Status = errors.Count == 0 ? "CLEAN_METADATA_ROLE" : "HOLD", PhysicalImages = physical, AssemblyRefs = edges, ExportedRoutes = routes, Failures = errors });
            failures.AddRange(errors.Select(x => key + ": " + x));
        }

        string[] expected = ["net8.0", "net9.0", "net10.0", "net11.0"];
        foreach (string tfm in expected)
        {
            foreach (string role in new[] { "Compiler", "Runtime" })
            {
                if (!roles.Contains(tfm + "/" + role))
                {
                    failures.Add("Unprocessed required role: " + tfm + "/" + role);
                }
            }
        }

        if (roles.Count != 8)
        {
            failures.Add("Expected exactly eight distinct roles.");
        }

        foreach ((string path, string hash) in inputs)
        {
            if (Digest(File.ReadAllBytes(path)) != hash)
            {
                failures.Add("Input changed during proof: " + path);
            }
        }

        bool passAll = failures.Count == 0;
        WriteNew(args[2], new { Schema = "rpf.actual-carrier-closure.v629", MigrationReceipt = false, ShippingClaim = false, ArchiveProvenanceProved = false, RuntimeRecursiveBindingProved = false, Pass = passAll, ExactDependencyClosurePass = passAll, Status = passAll ? "METADATA_ONLY_PASS" : "HOLD", Inputs = inputs, FrameworkRoles = reports, Failures = failures });
        return passAll ? 0 : 1;
    }
}

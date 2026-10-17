// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.BuildTools;

/// <summary>Future root-run synthetic negative controls for the supplemental resolver.</summary>
public static partial class WindowsBaseMigrationGuard
{
    /// <summary>Exercises the actual routing functions using synthetic metadata models, never target IL.</summary>
    /// <param name="destination">New create-only control report; this is not actor metadata evidence.</param>
    public static void ValidateExternalRouteControls(string destination)
    {
        var canonical = new Identity(WindowsBase, "10.0.0.0", string.Empty, PresentationPublicKey);
        var external = ObjectModelIdentity(10);
        var name = ObjectModelNames[0];
        var source = ControlNode(canonical, [], ObjectModelNames.ToDictionary(n => n, _ => external, StringComparer.Ordinal));
        var leaf = ControlNode(external, ObjectModelNames, new(StringComparer.Ordinal));
        Dictionary<Identity, ExternalRouteNode> graph = [];
        AddExternalNode(graph, source);
        AddExternalNode(graph, leaf);
        RequireObjectModelRoutes(graph, canonical, external);
        foreach (var route in ObjectModelNames)
        {
            if (ResolveExternalRoute(graph, canonical, route, []) != external)
            {
                throw new InvalidDataException("Positive routing control failed.");
            }
        }

        List<object> results = [];
        foreach (var major in new[] { 8, 9, 10, 11 })
        {
            var perTarget = ObjectModelIdentity(major);
            var perTargetSource = source with { Exports = ObjectModelNames.ToDictionary(n => n, _ => perTarget, StringComparer.Ordinal) };
            var perTargetLeaf = leaf with { Identity = perTarget };
            RequireObjectModelRoutes(new() { [canonical] = perTargetSource, [perTarget] = perTargetLeaf }, canonical, perTarget);
        }
        RequireExternalFailure(results, "wrong-hash", () => RequireExternalDigest([0], ObjectModelHashes[2]), "External SHA256 mismatch");
        foreach (var wrong in new[]
        {
            external with { Name = "Wrong.Owner" },
            external with { Token = "31bf3856ad364e35" },
            external with { Version = "9.0.0.0" },
            external with { Culture = "fr-FR" },
        })
        {
            var bad = ControlNode(canonical, [], new(StringComparer.Ordinal) { [name] = wrong });
            var routeGraph = new Dictionary<Identity, ExternalRouteNode>(graph) { [canonical] = bad };
            RequireExternalFailure(results, $"wrong-full-identity:{wrong}", () => ResolveExternalRoute(routeGraph, canonical, name, []), "Missing exact route image");
        }

        RequireExternalFailure(results, "wrong-type-name", () => ResolveExternalRoute(graph, canonical, name + "`1", []), "Missing destination type");
        var missingType = new Dictionary<Identity, ExternalRouteNode>(graph) { [external] = ControlNode(external, [], new(StringComparer.Ordinal)) };
        RequireExternalFailure(results, "missing-destination-type", () => ResolveExternalRoute(missingType, canonical, name, []), "Missing destination type");
        RequireExternalFailure(results, "missing-image", () => ResolveExternalRoute(new() { [canonical] = source }, canonical, name, []), "Missing exact route image");
        var cycleLeaf = ControlNode(external, [], new(StringComparer.Ordinal) { [name] = canonical });
        RequireExternalFailure(results, "forwarder-cycle", () => ResolveExternalRoute(new() { [canonical] = source, [external] = cycleLeaf }, canonical, name, []), "ExportedType route cycle");
        RequireExternalFailure(results, "duplicate-image", () => AddExternalNode(new(graph), leaf), "Ambiguous route image");
        RequireExternalFailure(results, "ambiguous-simple-name-version", () => AddExternalNode(new(graph), leaf with { Identity = external with { Version = "9.0.0.0" } }), "Ambiguous route image");
        var localShadow = ControlNode(canonical, [name], new(StringComparer.Ordinal) { [name] = external });
        RequireExternalFailure(results, "definition-export-ambiguity", () => ResolveExternalRoute(new() { [canonical] = localShadow, [external] = leaf }, canonical, name, []), "Ambiguous definition/export");
        RequireExternalFailure(results, "duplicate-accessible-owner", () => ValidateExternalDefinitionOwners(new() { [canonical] = localShadow, [external] = leaf }), "Ambiguous accessible definition");

        // A valid full-identity route to another real node still fails the seven-name canonical owner contract.
        var foreign = external with { Name = "Wrong.Owner" };
        var foreignLeaf = leaf with { Identity = foreign };
        var foreignSource = source with { Exports = ObjectModelNames.ToDictionary(n => n, _ => foreign, StringComparer.Ordinal) };
        var wrongOwnerGraph = new Dictionary<Identity, ExternalRouteNode>(graph) { [canonical] = foreignSource, [foreign] = foreignLeaf };
        RequireExternalFailure(results, "wrong-canonical-owner", () => RequireObjectModelRoutes(wrongOwnerGraph, canonical, external), "Wrong canonical ObjectModel route");
        RequireExternalFailure(results, "missing-canonical-export", () => RequireObjectModelRoutes(new() { [canonical] = ControlNode(canonical, [], new(StringComparer.Ordinal)), [external] = leaf }, canonical, external), "Wrong canonical ObjectModel route");
        RequireExternalFailure(results, "canonical-target-missing-type", () => RequireObjectModelRoutes(missingType, canonical, external), "Wrong canonical ObjectModel route");

        // The same generic resolver used by production must inspect an unexpected foreign export too.
        var foreignExport = source with { Exports = new(source.Exports, StringComparer.Ordinal) { ["Unexpected.Foreign.Export"] = foreign } };
        RequireExternalFailure(results, "unexpected-foreign-export", () => ResolveExternalRoute(new() { [canonical] = foreignExport, [external] = leaf }, canonical, "Unexpected.Foreign.Export", []), "Missing exact route image");
        WriteNew(destination, new { Schema = "supplemental-external-route-controls-v325", Synthetic = true, PositiveNames = ObjectModelNames, NegativeControls = results });
    }

    /// <summary>Creates a clearly synthetic node for future control execution.</summary>
    private static ExternalRouteNode ControlNode(Identity identity, IEnumerable<string> definitions, Dictionary<string, Identity> exports) =>
        new(identity, new(definitions, StringComparer.Ordinal), new(definitions, StringComparer.Ordinal), exports);

    /// <summary>Requires the designated rejection instead of accepting an unrelated earlier failure.</summary>
    private static void RequireExternalFailure(List<object> results, string control, Action action, string prefix)
    {
        try
        {
            action();
        }
        catch (InvalidDataException exception) when (exception.Message.StartsWith(prefix, StringComparison.Ordinal))
        {
            results.Add(new { Control = control, ExpectedRejection = prefix, Rejection = exception.Message });
            return;
        }

        throw new InvalidDataException($"Negative control was accepted: {control}.");
    }
}

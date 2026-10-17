namespace RPF.BuildTools;

public static partial class WindowsBaseMigrationGuard
{
    public static void ValidateV425Controls(string destination)
    {
        // The full original control suite is compiled unchanged and run first.
        ValidateExternalRouteControls(destination + ".v325.json");
        var packaging = new Identity("System.IO.Packaging", "10.0.0.0", string.Empty, "b03f5f7f11d50a3a");
        var expected = new Export(11, "System.IO.Packaging.Package+PartOperation", string.Empty, "PartOperation",
            0, 0, "ExportedType", 10, 10, "System.IO.Packaging.Package", packaging);
        var relocated = expected with { Row = 2, ImplementationRow = 1, ParentRow = 1 };
        RequireRawShape(expected, relocated);
        List<object> results = [];
        foreach (var mutation in new[]
        {
            relocated with { Attributes = 0x00200000 },
            relocated with { Namespace = "System.IO.Packaging" },
            relocated with { ParentName = "System.IO.Packaging.PackUriHelper" },
            relocated with { ParentRow = null },
            relocated with { ImplementationRow = 3 },
            relocated with { ImplementationKind = "AssemblyReference" },
            relocated with { TypeDefinitionId = 1 },
            relocated with { Target = packaging with { Version = "9.0.0.0" } },
        })
            RequireExternalFailure(results, "raw-child:" + results.Count, () => RequireRawShape(expected, mutation), "Raw canonical export mismatch");
        var source = new Identity("Probe", "1.0.0.0", string.Empty, "null");
        var names = new[] { "System.IO.Packaging.Package+PartOperation", "System.IO.Packaging.PackUriHelper+ValidatedPartUri" };
        var sourceNode = ControlNode(source, [], names.ToDictionary(x => x, _ => packaging, StringComparer.Ordinal));
        var privateDefinitions = new ExternalRouteNode(packaging, new(names, StringComparer.Ordinal), new(StringComparer.Ordinal), new(StringComparer.Ordinal));
        Dictionary<Identity, ExternalRouteNode> graph = new() { [source] = sourceNode, [packaging] = privateDefinitions };
        foreach (string name in names)
        {
            if (ResolveExternalRoute(graph, source, name, []) != packaging) throw new InvalidDataException("Internal child positive failed.");
            var missing = privateDefinitions with { Definitions = new(privateDefinitions.Definitions.Where(x => x != name), StringComparer.Ordinal) };
            RequireExternalFailure(results, "missing-internal-child:" + name,
                () => ResolveExternalRoute(new() { [source] = sourceNode, [packaging] = missing }, source, name, []), "Missing destination type");
        }
        WriteNew(destination, new { Schema = "rpf.foundation-external-route-controls.v425", MigrationReceipt = false, Synthetic = true,
            V325Controls = destination + ".v325.json", Positive = "Relocated raw parent handles and internal definitions", NegativeControls = results });
    }
}

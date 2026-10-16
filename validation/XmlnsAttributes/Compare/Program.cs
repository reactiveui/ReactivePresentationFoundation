// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json;
using System.Text.Json.Nodes;

const string HashField = "sha256";

var directory = Path.GetFullPath(args[0]);

var reference = Read("reference-metadata.json");

var product = Read("product-metadata.json");

var genuine = Read("genuine-oracle.json");

var probe = Read("product-probe.json");

var genuineHash = genuine[HashField]!.GetValue<string>();

var productHash = probe[HashField]!.GetValue<string>();

_ = genuine.AsObject().Remove(HashField);

_ = probe.AsObject().Remove(HashField);

var metadataMatches = JsonNode.DeepEquals(reference, product);

var observationsMatch = JsonNode.DeepEquals(genuine, probe);

var rows = probe["rows"]!.AsArray();

var rejectedConstructors = 0;

var assemblyAssignments = 0;

foreach (var row in rows)
{
    if (row!["error"] is not null)
    {
        rejectedConstructors++;
    }
    else
    {
        assemblyAssignments += row["assigned"]!.AsArray().Count;
    }
}

var receipt = new
{
    canonicalMetadata = "WindowsDesktop.App.Ref 10.0.13",
    behaviorOracle = "WindowsDesktop managed runtime 10.0.12; COMPlus_ReadyToRun=0",
    ignoredObservationFields = new[] { HashField },
    metadataMatches,
    observationsMatch,
    constructorCases = rows.Count,
    rejectedConstructors,
    assemblyAssignments,
    genuineHash,
    productHash,
};

File.WriteAllText(Path.Combine(directory, "comparison.json"), JsonSerializer.Serialize(receipt, new JsonSerializerOptions { WriteIndented = true }));

if (!metadataMatches || !observationsMatch)
{
    throw new InvalidOperationException("Namespace attribute parity comparison failed.");
}

JsonNode Read(string name) => JsonNode.Parse(File.ReadAllText(Path.Combine(directory, name)))!;

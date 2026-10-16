// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

var actor = Path.GetFullPath(args[0]);

var execution = Path.GetFullPath(args[1]);

using var stream = File.OpenRead(actor);

using var reader = new PEReader(stream);

var metadata = reader.GetMetadataReader();

var mvid = metadata.GetGuid(metadata.GetModuleDefinition().Mvid);

var actorHash = SHA256.HashData(File.ReadAllBytes(actor));

var executionHash = SHA256.HashData(File.ReadAllBytes(execution));

if (!CryptographicOperations.FixedTimeEquals(actorHash, executionHash) || mvid == Guid.Empty)
{
    throw new InvalidOperationException("The prelaunch runtime copy must match the immutable actor and have a nonempty MVID.");
}

var receipt = new
{
    actor,
    expectedExecutionPath = execution,
    expectedMvidReadFromActor = mvid,
    actorSha256 = Convert.ToHexStringLower(actorHash),
    executionSha256BeforeCollector = Convert.ToHexStringLower(executionHash),
    extraction = "PEReader metadata inspection of the actor file before launching the contract process",
};

File.WriteAllText(args[2], JsonSerializer.Serialize(receipt, new JsonSerializerOptions { WriteIndented = true }));

WriteResult(mvid);

[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1449", Justification = "The standalone prelaunch tool exposes its MVID result to the invoking shell.")]
static void WriteResult(Guid result) => Console.WriteLine(result);

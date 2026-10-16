using System.Text.Json;
using RepeatBehaviorValueParityValidation;

if (args[0] == "--verify")
{
    ExecutionManifest.Read(args[1]).VerifyFiles();
    Console.WriteLine("PASS: original/copy DLL+PDB, caller hashes and MVIDs remain frozen.");
    return;
}
var actor = Path.GetFullPath(args[0]);
var testBin = Path.GetFullPath(args[1]);
var caller = Path.GetFullPath(args[2]);
var manifest = new ExecutionManifest(DateTime.UtcNow,
[
    FrozenFile.Capture("actor-dll", Path.Combine(actor, "PresentationCore.dll")),
    FrozenFile.Capture("actor-pdb", Path.Combine(actor, "PresentationCore.pdb")),
    FrozenFile.Capture("loaded-dll", Path.Combine(testBin, "PresentationCore.dll")),
    FrozenFile.Capture("loaded-pdb", Path.Combine(testBin, "PresentationCore.pdb")),
    FrozenFile.Capture("canonical-caller", caller),
    FrozenFile.Capture("loaded-caller", Path.Combine(testBin, "RepeatBehaviorValueParity.Genuine.dll"))
]);
manifest.VerifyFiles();
File.WriteAllText(args[3], JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }));
Console.WriteLine("PASS: prelaunch original/copy hashes and MVIDs frozen before collection.");

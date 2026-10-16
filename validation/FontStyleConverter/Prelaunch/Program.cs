using System.Text.Json;
using FontStyleConverterValidation;

if (args[0] == "--verify")
{
    var existing = ExecutionManifest.Read(args[1]);
    existing.VerifyFiles();
    Console.WriteLine("PASS: frozen actor/copy DLL+PDB and canonical caller path/SHA/MVID inputs remain identical.");
    return;
}

var repository = Path.GetFullPath(args[0]);
var actor = Path.Combine(repository, "artifacts/font-converters-composed-v6/actor");
var testBin = Path.Combine(repository, "validation/FontStyleConverter/FocusedTests/bin/Release/net10.0");
var caller = Path.Combine(repository, "validation/FontStyleConverter/Genuine/bin/Release/net10.0/FontStyleConverter.Genuine.dll");
var manifest = new ExecutionManifest(DateTime.UtcNow,
[
    FrozenFile.Capture("actor-dll", Path.Combine(actor, "PresentationCore.dll")),
    FrozenFile.Capture("actor-pdb", Path.Combine(actor, "PresentationCore.pdb")),
    FrozenFile.Capture("loaded-dll", Path.Combine(testBin, "PresentationCore.dll")),
    FrozenFile.Capture("loaded-pdb", Path.Combine(testBin, "PresentationCore.pdb")),
    FrozenFile.Capture("canonical-caller", caller),
    FrozenFile.Capture("loaded-caller", Path.Combine(testBin, "FontStyleConverter.Genuine.dll"))
]);
manifest.VerifyFiles();
if (manifest.Find("actor-dll").Sha256 != "f4ba3b31bec077c7eab1c296eb5a17b344902f6d39546a2cfe723023aad523b1" ||
    manifest.Find("actor-pdb").Sha256 != "cda94ade7a2667778f37bb9ccdb27f4676965536d8255b846a10dccf146681ab" ||
    manifest.Find("canonical-caller").Sha256 != "96ea3b9f112f78be1cf9e67523d9d53018876833b7cc98f3cbb57a035ca1f45f")
    throw new InvalidOperationException("Actor differs from root's released frozen actor.");
File.WriteAllText(args[1], JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }));
Console.WriteLine("PASS: wrote prelaunch frozen execution manifest before collector launch: " + Path.GetFullPath(args[1]));

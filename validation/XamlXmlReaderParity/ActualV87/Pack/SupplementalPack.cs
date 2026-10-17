using System.IO.Compression;
using System.Text.Json;
internal static class SupplementalPack
{
 public static void Run(string sourceRoot,string destination)
 {
  sourceRoot=Path.GetFullPath(sourceRoot); destination=Path.GetFullPath(destination);
  Guard.SupplementalSource(sourceRoot); Guard.Require(!Directory.Exists(destination),"Supplemental fixture must be new.");
  string sourceCopy=Path.Combine(destination,"source"),callers=Path.Combine(destination,"callers"); Directory.CreateDirectory(callers);
  using var pins=JsonDocument.Parse(File.ReadAllText(Path.Combine(sourceRoot,"records/pins.json")));
  foreach(string relative in pins.RootElement.GetProperty("files").EnumerateObject().Select(f=>f.Name).Append("records/pins.json"))
  {
   string target=Path.Combine(sourceCopy,relative); Directory.CreateDirectory(Path.GetDirectoryName(target)!); File.Copy(Path.Combine(sourceRoot,relative),target);
  }
  foreach(string extension in new[]{".dll",".pdb"})
  {
   using var input=new GZipStream(File.OpenRead(Path.Combine(sourceRoot,"records/frozen-caller",Guard.SupplementalName+extension+".gz")),CompressionMode.Decompress);
   using var output=File.Create(Path.Combine(callers,Guard.SupplementalName+extension)); input.CopyTo(output);
  }
  foreach(string extension in new[]{".deps.json",".runtimeconfig.json"}) File.Copy(Path.Combine(sourceRoot,"records/frozen-caller",Guard.SupplementalName+extension),Path.Combine(callers,Guard.SupplementalName+extension));
  Guard.SupplementalFixture(destination); Guard.SupplementalSource(sourceRoot);
  File.WriteAllText(Path.Combine(destination,"fixture-manifest.json"),JsonSerializer.Serialize(new{scope="Original supplemental capsule copied without mutation; independently anchored source files, original DLL/PDB/MVID and CodeView; public observations only.",originalSource=sourceRoot,pinsSha256=Guard.SupplementalPinsHash,callerSha256=Guard.SupplementalHash,callerMvid=Guard.SupplementalMvid,pdbSha256=Guard.SupplementalPdbHash,files=Guard.Inventory(new[]{destination})},Guard.Json));
 }
}

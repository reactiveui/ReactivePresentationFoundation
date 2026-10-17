using System.IO.Compression;
using System.Text.Json;
if(args is ["supplemental",var supplementalSource,var supplementalFixture]) { SupplementalPack.Run(supplementalSource,supplementalFixture); return; }
if(args.Length!=2) throw new ArgumentException("Pack XML_ROOT NEW_FIXTURE");
string root=Path.GetFullPath(args[0]), fixture=Path.GetFullPath(args[1]);
Guard.Original(root); Guard.Require(!Directory.Exists(fixture),"Fixture must be new.");
Directory.CreateDirectory(fixture);
string caller=Path.Combine(fixture,"callers"); Directory.CreateDirectory(caller);
foreach(var ext in new[]{".dll",".pdb"}) { using var gz=new GZipStream(File.OpenRead(Path.Combine(root,"records/frozen-caller",Guard.Name+ext+".gz")),CompressionMode.Decompress); using var output=File.Create(Path.Combine(caller,Guard.Name+ext)); gz.CopyTo(output); }
foreach(var ext in new[]{".deps.json",".runtimeconfig.json"}) File.Copy(Path.Combine(root,"records/frozen-caller",Guard.Name+ext),Path.Combine(caller,Guard.Name+ext));
foreach(var dir in new[]{"Inputs","Oracle"}) foreach(string source in Directory.GetFiles(Path.Combine(root,dir),"*",SearchOption.TopDirectoryOnly)) { string dest=Path.Combine(fixture,dir,Path.GetFileName(source)); Directory.CreateDirectory(Path.GetDirectoryName(dest)!); File.Copy(source,dest); }
foreach(var name in new[]{"pins.json","expected-public-observations.json","expected-public-node-streams.json","canonical-declared-rows.json","dependency-source-pins.json"}) File.Copy(Path.Combine(root,"records",name),Path.Combine(fixture,name));
Guard.Frozen(caller); Guard.Original(root);
var inventory=Guard.Inventory(new[]{fixture}); File.WriteAllText(Path.Combine(fixture,"fixture-manifest.json"),JsonSerializer.Serialize(new { originalPinsSha256=Guard.PinsHash,callerSha256=Guard.CallerHash,callerMvid=Guard.CallerMvid,pdbSha256=Guard.PdbHash,files=inventory },Guard.Json));
Console.WriteLine(JsonSerializer.Serialize(new{fixture,files=Guard.Inventory(new[]{fixture})},Guard.Json));

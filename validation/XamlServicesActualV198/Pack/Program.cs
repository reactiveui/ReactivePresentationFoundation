using System.Formats.Tar;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

if(args.Length==2&&args[0]=="verify"){Frozen.Verify(Path.GetFullPath(args[1]));Console.WriteLine("Pinned fixture verified: 151 unique cases, 87 successes, 64 expected failures, exact frozen source/DLL/PDB/CodeView.");return;}
if(args.Length==2&&args[0]=="syntax"){SyntaxCheck.Run(Path.GetFullPath(args[1]));return;}
if(args.Length!=2)throw new ArgumentException("Pack CANONICAL_PARITY_DIR FRESH_FIXTURE_DIR");
string source=Path.GetFullPath(args[0]),target=Path.GetFullPath(args[1]);
if(Directory.Exists(target))throw new InvalidOperationException("Fresh fixture required");
Directory.CreateDirectory(target);
string Hash(string p)=>Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(p)));
void Copy(string relative,string name,string expected)
{
 string path=Path.Combine(source,relative);if(Hash(path)!=expected)throw new InvalidOperationException("Frozen evidence mismatch: "+relative);
 File.Copy(path,Path.Combine(target,name));
}
Copy("records/frozen-caller/canonical-v178.tar.gz","canonical-v178.tar.gz","28d11697cc19e6d589ad30ab24245c9b2329891278e0206e214aed83c4d4fa16");
Copy("records/frozen-caller-identity.json","identity.json","921460ca3e177fa519db78ff8ee209c3be3259c6b2d310238404d397c76ac1a8");
Copy("records/genuine-final.json.gz","genuine-final.json.gz","a22e4d8aa32600a0448c8a2809d41923a90e58775c208a8edcb0026ca84f132f");
Copy("DESIGN-HANDOFF.md","DESIGN-HANDOFF.md","cb0eb5c3f0e35f65dbb6793df2f224a02be97a9b110e3b843f32a6cd062d70a1");
Directory.CreateDirectory(Path.Combine(target,"capsule"));
using(var input=File.OpenRead(Path.Combine(target,"canonical-v178.tar.gz")))using(var gzip=new GZipStream(input,CompressionMode.Decompress))TarFile.ExtractToDirectory(gzip,Path.Combine(target,"capsule"),false);
using(var input=File.OpenRead(Path.Combine(target,"genuine-final.json.gz")))using(var gzip=new GZipStream(input,CompressionMode.Decompress))using(var output=File.Create(Path.Combine(target,"expected.json")))gzip.CopyTo(output);
Directory.CreateDirectory(Path.Combine(target,"callers"));
foreach(string file in Directory.GetFiles(Path.Combine(target,"capsule/Oracle/bin/Release/net10.0")))File.Copy(file,Path.Combine(target,"callers",Path.GetFileName(file)));
var identity=JsonNode.Parse(File.ReadAllText(Path.Combine(target,"identity.json")))!;
var originals=new SortedDictionary<string,string>(StringComparer.Ordinal);
foreach(var item in identity["Files"]!.AsArray())originals.Add(item!["Path"]!.GetValue<string>(),item["Sha256"]!.GetValue<string>());
foreach(var item in identity["Documents"]!.AsArray())originals[item!["Path"]!.GetValue<string>()]=item["Recorded"]!.GetValue<string>();
foreach(var pin in originals)if(Hash(pin.Key)!=pin.Value)throw new InvalidOperationException("Original frozen source/build mismatch: "+pin.Key);
foreach(var pair in new[]{("records/genuine-final.json.gz","genuine-final.json.gz"),("records/frozen-caller-identity.json","identity.json"),("records/frozen-caller/canonical-v178.tar.gz","canonical-v178.tar.gz"),("DESIGN-HANDOFF.md","DESIGN-HANDOFF.md")})originals[Path.Combine(source,pair.Item1)]=Hash(Path.Combine(target,pair.Item2));
var snapshot=JsonNode.Parse(File.ReadAllText(Path.Combine(target,"expected.json")))!;var rows=snapshot["Rows"]!.AsArray();
string[] ids=rows.Select(r=>r!["Id"]!.GetValue<string>()).ToArray();int success=rows.Count(r=>r!["Error"] is null);
if(rows.Count!=151||snapshot["RowCount"]!.GetValue<int>()!=151||ids.Distinct(StringComparer.Ordinal).Count()!=151||success!=87)throw new InvalidOperationException("Exact canonical 151/87/64 unique count proof failed");
var options=new JsonSerializerOptions{WriteIndented=true};
File.WriteAllText(Path.Combine(target,"expected-case-ids.json"),JsonSerializer.Serialize(ids,options));
var files=Directory.GetFiles(target,"*",SearchOption.AllDirectories).Order(StringComparer.Ordinal).ToDictionary(p=>Path.GetRelativePath(target,p),Hash);
File.WriteAllText(Path.Combine(target,"manifest.json"),JsonSerializer.Serialize(new{rows=151,success=87,expectedFailure=64,originals,files},options));
Console.WriteLine("Manifest SHA256: "+Hash(Path.Combine(target,"manifest.json")));
Console.WriteLine("Expected SHA256: "+Hash(Path.Combine(target,"expected.json")));
Console.WriteLine("Case IDs SHA256: "+Hash(Path.Combine(target,"expected-case-ids.json")));
Console.WriteLine("151 unique canonical cases; 87 successes and 64 expected failures. No caller compilation.");

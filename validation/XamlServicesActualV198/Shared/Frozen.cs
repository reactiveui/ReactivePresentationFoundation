using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;

internal static class Frozen
{
 internal const string Name="XamlServicesParity.CanonicalV178";
 internal const string CallerSha="b5ede649db96e5cf301f2e9c7b5f6a78c7467e3a2e59d9a457bf0907055c2469";
 internal const string PdbSha="864e51452df482593e67f4aaa71f9327a51e812dd973a04b0b93696bdd2a4d84";
 internal const string CallerMvid="d8a55cb3-e3b9-4aec-9af8-193f5547ea8a";
 internal const string ManifestSha="f9f7c4252f53b4ce362d77774322eabc5449d138f8514db608bd7b432ddfd4d0";
 internal const string ExpectedSha="ce84d53b96296c1693c914bcb835121825cfd668d31175957a3f6d843ff092a0";
 internal const string IdsSha="57859f0ae8f4b16b9c247e7d3e2f7069f13168d4515f45737af93c34a51bdfa9";
 internal static readonly string[] Actors=["System.Xaml","WindowsBase","RPF.WindowsBase","RPF.Core"];
 internal static readonly string[] CallerFiles=[Name+".dll",Name+".pdb","System.Reflection.MetadataLoadContext.dll"];
 internal static void Verify(string fixtures)
 {
  Guard.Require(Guard.Hash(Path.Combine(fixtures,"manifest.json"))==ManifestSha,"Fixed immutable fixture manifest changed.");
  using var manifest=JsonDocument.Parse(File.ReadAllText(Path.Combine(fixtures,"manifest.json")));var m=manifest.RootElement;
  var files=m.GetProperty("files").EnumerateObject().ToArray();
  var names=Directory.GetFiles(fixtures,"*",SearchOption.AllDirectories).Select(p=>Path.GetRelativePath(fixtures,p)).Where(p=>p!="manifest.json").Order(StringComparer.Ordinal).ToArray();
  Guard.Require(names.SequenceEqual(files.Select(f=>f.Name).Order(StringComparer.Ordinal)),"Frozen recursive file set changed.");
  foreach(var f in files)Guard.Require(Guard.Hash(Path.Combine(fixtures,f.Name))==f.Value.GetString(),"Frozen fixture bytes changed: "+f.Name);
  foreach(var p in m.GetProperty("originals").EnumerateObject())Guard.Require(Guard.Hash(p.Name)==p.Value.GetString(),"Original frozen source/build/evidence pin changed: "+p.Name);
  Guard.Require(Guard.Hash(Path.Combine(fixtures,"expected.json"))==ExpectedSha&&Guard.Hash(Path.Combine(fixtures,"expected-case-ids.json"))==IdsSha,"Canonical expected bytes/IDs changed.");
  string dll=Path.Combine(fixtures,"callers",Name+".dll"),pdb=Path.ChangeExtension(dll,".pdb");
  Guard.Require(Guard.Hash(dll)==CallerSha&&Guard.Hash(pdb)==PdbSha&&Guard.Mvid(dll)==CallerMvid,"Unchanged frozen DLL/PDB/MVID required.");Guard.Pair(dll,pdb);
  using var identity=JsonDocument.Parse(File.ReadAllText(Path.Combine(fixtures,"identity.json")));var id=identity.RootElement;
  using var pe=new PEReader(File.OpenRead(dll));using var provider=MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));var md=provider.GetMetadataReader();
  var cv=pe.ReadDebugDirectory().Where(e=>e.Type==DebugDirectoryEntryType.CodeView).Select(pe.ReadCodeViewDebugDirectoryData).Single();
  var originalCv=id.GetProperty("DebugDirectory").EnumerateArray().Single(e=>e.GetProperty("Type").GetInt32()==2).GetProperty("CodeView");
  Guard.Require(cv.Guid.ToString()=="b73f0f59-a563-4c96-827a-a93fc6222a66"&&cv.Age==1&&cv.Path==originalCv.GetProperty("Path").GetString(),"Frozen full CodeView identity/path changed.");
  Guard.Require(Convert.ToHexStringLower(md.DebugMetadataHeader!.Id.AsSpan())==id.GetProperty("PdbId").GetString(),"Frozen portable PDB ID changed.");
  var checksum=pe.ReadDebugDirectory().Where(e=>e.Type==DebugDirectoryEntryType.PdbChecksum).Select(pe.ReadPdbChecksumDebugDirectoryData).Single();
  var originalChecksum=id.GetProperty("DebugDirectory").EnumerateArray().Single(e=>e.GetProperty("Type").GetInt32()==19).GetProperty("Checksum");
  Guard.Require(checksum.AlgorithmName==originalChecksum.GetProperty("AlgorithmName").GetString()&&Convert.ToHexStringLower(checksum.Checksum.AsSpan())==originalChecksum.GetProperty("Value").GetString(),"Frozen PE deterministic PDB checksum changed.");
  var docs=md.Documents.Select(h=>md.GetDocument(h)).ToArray();var recorded=id.GetProperty("Documents");
  Guard.Require(docs.Length==recorded.GetArrayLength(),"Frozen PDB source document set changed.");
  for(int i=0;i<docs.Length;i++)
  {
   var d=docs[i];string path=md.GetString(d.Name),sha=Convert.ToHexStringLower(md.GetBlobBytes(d.Hash));
   const string originalBase="/workspace/ReactivePresentationFoundation/validation/XamlServicesParity/";
   Guard.Require(path.StartsWith(originalBase,StringComparison.Ordinal),"Unexpected original PDB source path.");
   Guard.Require(md.GetGuid(d.HashAlgorithm).ToString()=="8829d00f-11b8-4213-878b-770e8597ac16"&&recorded[i].GetProperty("Path").GetString()==path&&recorded[i].GetProperty("Recorded").GetString()==sha&&Guard.Hash(path)==sha&&Guard.Hash(Path.Combine(fixtures,"capsule",path[originalBase.Length..]))==sha,"Frozen PDB/original/capsule source checksum mismatch: "+path);
  }
  using var expected=JsonDocument.Parse(File.ReadAllText(Path.Combine(fixtures,"expected.json")));ValidateRows(fixtures,expected.RootElement);
 }
 internal static string[] ExpectedIds(string fixtures)
 {
  using var ids=JsonDocument.Parse(File.ReadAllText(Path.Combine(fixtures,"expected-case-ids.json")));
  return ids.RootElement.EnumerateArray().Select(e=>e.GetString()!).ToArray();
 }
 internal static void ValidateRows(string fixtures,JsonElement root)
 {
  var rows=root.GetProperty("Rows").EnumerateArray().ToArray();var ids=rows.Select(r=>r.GetProperty("Id").GetString()!).ToArray();var expected=ExpectedIds(fixtures);
  Guard.Require(root.GetProperty("RowCount").GetInt32()==151&&rows.Length==151&&ids.Distinct(StringComparer.Ordinal).Count()==151&&expected.Length==151&&expected.Distinct(StringComparer.Ordinal).Count()==151&&ids.SequenceEqual(expected),"Exact canonical ordered ID set/unique 151-row proof failed.");
  int success=rows.Count(r=>r.GetProperty("Error").ValueKind==JsonValueKind.Null);
  Guard.Require(success==87&&rows.Length-success==64,"Canonical 87 successes/64 expected failures required.");
 }
}

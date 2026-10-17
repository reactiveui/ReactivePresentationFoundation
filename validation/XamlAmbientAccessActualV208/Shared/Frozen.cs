using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;

internal static class Frozen
{
 internal const string Name="XamlAmbientAccessParity.CanonicalV188";
 internal const string ManifestSha="c9ce1b21f0b19c61f14e49c70fd3193598f35ebe70c2dddd22c31227f734b0ec",ExpectedSha="87414c3452e5fd367563e8e23b5c3f0f21a92a5b600dce996f30dfb46906ace5",IdsSha="e3ce0eeb911baa557c4503dafa094b6987dfa6479706633a17e661f237059130";
 internal const string CallerSha="d1a4c9af7e9ad6889be8689257697fd1c529e94af38e0386b50c69c2ab352f1e",PdbSha="6cfbacffabceebab5036c0dc25e666c619c6a6d9d7599cb93390154c374af19f",CallerMvid="44121ad3-1d3e-44a5-8a59-cf761edc659b";
 internal const string ExtensionsIdentity="System.Windows.Extensions, Version=10.0.0.0, Culture=neutral, PublicKeyToken=cc7b13ffcd2ddd51",ExtensionsSha="54163aef0b78412550c50ffe0826e53b6f39dd3cc718d1eb9d16b73c27fd75f9";
 internal static readonly string[] Actors=["System.Xaml","WindowsBase","RPF.WindowsBase","RPF.Core","System.Windows.Extensions"];
 internal static readonly string[] CallerFiles=[Name+".dll",Name+".pdb"];
 internal static void Verify(string fixtures)
 {
  Guard.Require(Guard.Hash(Path.Combine(fixtures,"manifest.json"))==ManifestSha,"Immutable fixture manifest changed.");
  using var manifest=JsonDocument.Parse(File.ReadAllText(Path.Combine(fixtures,"manifest.json")));var m=manifest.RootElement;
  var files=m.GetProperty("files").EnumerateObject().ToArray();var names=Directory.GetFiles(fixtures,"*",SearchOption.AllDirectories).Select(p=>Path.GetRelativePath(fixtures,p)).Where(p=>p!="manifest.json").Order(StringComparer.Ordinal);
  Guard.Require(names.SequenceEqual(files.Select(f=>f.Name).Order(StringComparer.Ordinal)),"Frozen recursive file set changed.");
  foreach(var f in files)Guard.Require(Guard.Hash(Path.Combine(fixtures,f.Name))==f.Value.GetString(),"Frozen fixture changed: "+f.Name);
  foreach(var p in m.GetProperty("originals").EnumerateObject())Guard.Require(Guard.Hash(p.Name)==p.Value.GetString(),"Original frozen source/build/evidence changed: "+p.Name);
  foreach(var p in m.GetProperty("copies").EnumerateObject())Guard.Require(Guard.Hash(p.Name)==Guard.Hash(Path.Combine(fixtures,p.Value.GetString()!)),"Source capsule mismatch: "+p.Name);
  Guard.Require(Guard.Hash(Path.Combine(fixtures,"expected.json"))==ExpectedSha&&Guard.Hash(Path.Combine(fixtures,"expected-case-ids.json"))==IdsSha,"Fixed canonical rows/IDs changed.");
  string dll=Path.Combine(fixtures,"callers",Name+".dll"),pdb=Path.ChangeExtension(dll,".pdb");
  Guard.Require(Guard.Hash(dll)==CallerSha&&Guard.Hash(pdb)==PdbSha&&Guard.Mvid(dll)==CallerMvid,"Frozen caller DLL/PDB/MVID changed.");Guard.Pair(dll,pdb);
  using var identity=JsonDocument.Parse(File.ReadAllText(Path.Combine(fixtures,"identity.json")));var id=identity.RootElement;
  using var pe=new PEReader(File.OpenRead(dll));using var provider=MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));var md=provider.GetMetadataReader();
  var entry=pe.ReadDebugDirectory().Single(e=>e.Type==DebugDirectoryEntryType.CodeView);var cv=pe.ReadCodeViewDebugDirectoryData(entry);var original=id.GetProperty("CodeView")[0];var data=original.GetProperty("Data");
  Guard.Require(cv.Guid.ToString()==data.GetProperty("Guid").GetString()&&cv.Age==data.GetProperty("Age").GetInt32()&&cv.Path==data.GetProperty("Path").GetString()&&entry.Stamp==original.GetProperty("Stamp").GetUInt32(),"Frozen full CodeView identity changed.");
  Guard.Require(Convert.ToHexStringLower(md.DebugMetadataHeader!.Id.AsSpan())==id.GetProperty("PdbId").GetString(),"Frozen PDB ID changed.");
  var docs=md.Documents.Select(h=>md.GetDocument(h)).ToArray();var recorded=id.GetProperty("Documents");Guard.Require(docs.Length==recorded.GetArrayLength(),"Frozen document set changed.");
  for(int i=0;i<docs.Length;i++)
  {
   var d=docs[i];string path=md.GetString(d.Name),hash=Convert.ToHexStringLower(md.GetBlobBytes(d.Hash));
   Guard.Require(recorded[i].GetProperty("Path").GetString()==path&&md.GetGuid(d.HashAlgorithm).ToString()==recorded[i].GetProperty("Algorithm").GetString()&&recorded[i].GetProperty("Recorded").GetString()==hash&&Guard.Hash(path)==hash,"Frozen PDB source pin changed: "+path);
  }
  using var expected=JsonDocument.Parse(File.ReadAllText(Path.Combine(fixtures,"expected.json")));ValidateRows(fixtures,expected.RootElement);
 }
 internal static string[] ExpectedIds(string fixtures)
 {
  using var ids=JsonDocument.Parse(File.ReadAllText(Path.Combine(fixtures,"expected-case-ids.json")));return ids.RootElement.EnumerateArray().Select(e=>e.GetString()!).ToArray();
 }
 internal static void ValidateRows(string fixtures,JsonElement root)
 {
  var rows=root.GetProperty("Rows").EnumerateArray().ToArray();string[] ids=rows.Select(r=>r.GetProperty("Id").GetString()!).ToArray();var expected=ExpectedIds(fixtures);
  Guard.Require(rows.Length==41&&ids.Distinct(StringComparer.Ordinal).Count()==41&&ids.SequenceEqual(expected),"Exactly all 41 ordered unique frozen IDs required.");
  using var manifest=JsonDocument.Parse(File.ReadAllText(Path.Combine(fixtures,"manifest.json")));
  Guard.Require(rows.Count(r=>r.GetProperty("Outcome").GetString()=="return")==manifest.RootElement.GetProperty("returns").GetInt32()&&rows.Count(r=>r.GetProperty("Outcome").GetString()=="throw")==manifest.RootElement.GetProperty("throws").GetInt32(),"Canonical return/throw counts required.");
 }
}

using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.IO.Compression;
const string Root="/workspace/ReactivePresentationFoundation/validation/XamlAmbientAccessParity";
string Hash(string p)=>Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(p)));
void Save(string p,object value){using var f=new FileStream(p,FileMode.CreateNew);JsonSerializer.Serialize(f,value,new JsonSerializerOptions{WriteIndented=true});}
if(args[0]=="inspect")
{
 var refs="/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";var core="/workspace/toolchains/nuget/microsoft.netcore.app.ref/10.0.13/ref/net10.0";
 var zipPath=Root+"/records/system.windows.extensions.10.0.13.nupkg";using var zip=ZipFile.OpenRead(zipPath);var assets=new List<object>();
 foreach(var entry in zip.Entries.Where(e=>e.FullName.EndsWith(".dll")))
 {
  var output=Root+"/records/package-assets/"+entry.FullName;Directory.CreateDirectory(Path.GetDirectoryName(output)!);entry.ExtractToFile(output,true);
  using var mlc=new MetadataLoadContext(new PathAssemblyResolver(new[]{output}.Concat(Directory.GetFiles(refs,"*.dll")).Concat(Directory.GetFiles(core,"*.dll"))),"System.Runtime");var a=mlc.LoadFromAssemblyPath(output);var t=a.GetType("System.Xaml.Permissions.XamlAccessLevel",true)!;
  assets.Add(new{Entry=entry.FullName,Sha256=Hash(output),a.FullName,Type=t.FullName,PhysicalOwner=t.Assembly.FullName,PublicMethods=t.GetMethods(BindingFlags.Public|BindingFlags.Static|BindingFlags.Instance|BindingFlags.DeclaredOnly).Select(m=>m.ToString()).ToArray()});
 }
 Save(args[1],new{PackageUrl="https://api.nuget.org/v3-flatcontainer/system.windows.extensions/10.0.13/system.windows.extensions.10.0.13.nupkg",PackageSha256=Hash(zipPath),Nuspec=new StreamReader(zip.GetEntry("System.Windows.Extensions.nuspec")!.Open()).ReadToEnd(),Assets=assets,TFM="net8.0 uses lib/net8.0; net9.0 uses lib/net9.0; net10.0 and net11.0 use lib/net10.0. NuGet resolver compatibility follows normal nearest-framework selection, separately probed with isolated restore.",NoNativeGuarantee=true});return;
}
if(args[0]=="package-public")
{
 var a=Assembly.LoadFrom(args[1]);var t=a.GetType("System.Xaml.Permissions.XamlAccessLevel",true)!;var method=t.GetMethod("AssemblyAccessTo",new[]{typeof(AssemblyName)})!;
 object result;try{var input=new AssemblyName("PackageProbe, Version=1.2.3.4");var value=method.Invoke(null,new object[]{input})!;var getter=(AssemblyName)t.GetProperty("AssemblyAccessToAssemblyName")!.GetValue(value)!;result=new{Outcome="return",getter.FullName,Private=t.GetProperty("PrivateAccessToTypeName")!.GetValue(value)};}catch(TargetInvocationException e){result=new{Outcome="throw",Type=e.InnerException!.GetType().FullName,e.InnerException.Message};}
 Save(args[2],new{Assembly=a.FullName,Sha256=Hash(a.Location),Result=result});return;
}
if(args[0]=="proof")
{
 var dll=args[1];using var pe=new PEReader(File.OpenRead(dll),PEStreamOptions.PrefetchMetadata);var md=pe.GetMetadataReader();var type=md.TypeDefinitions.Select(h=>(Handle:h,Definition:md.GetTypeDefinition(h))).Single(x=>md.GetString(x.Definition.Namespace)=="System.Xaml"&&md.GetString(x.Definition.Name)=="IAmbientProvider");
 MetadataReaderProvider? provider=null;MetadataReader? pdb=null;var pdbPath=Path.ChangeExtension(dll,".pdb");if(File.Exists(pdbPath)){provider=MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdbPath));pdb=provider.GetMetadataReader();}
 using(provider){var methods=type.Definition.GetMethods().Select(h=>{var m=md.GetMethodDefinition(h);int? points=pdb is null?null:pdb.GetMethodDebugInformation(h.ToDebugInformationHandle()).GetSequencePoints().Count();return new{Name=md.GetString(m.Name),Token=MetadataTokens.GetToken(h),Attributes=m.Attributes.ToString(),Abstract=(m.Attributes&MethodAttributes.Abstract)!=0,m.RelativeVirtualAddress,SequencePoints=points};}).ToArray();if(methods.Length!=5||methods.Any(m=>!m.Abstract||m.RelativeVirtualAddress!=0||m.SequencePoints is >0))throw new InvalidDataException("Interface declaration proof failed");Save(args[2],new{AssemblyPath=dll,Sha256=Hash(dll),PdbPath=File.Exists(pdbPath)?pdbPath:null,PdbSha256=File.Exists(pdbPath)?Hash(pdbPath):null,MethodDefCount=methods.Length,Methods=methods,Conclusion="Declaration-only N/A requires actual root assembly/PDB proof again; canonical ref has no PDB. Abstract methods exist and must all have RVA=0 and zero PDB sequence points when PDB supplied."});}return;
}
if(args[0]=="verify")
{
 var left=JsonNode.Parse(File.ReadAllText(args[1]))!;var right=JsonNode.Parse(File.ReadAllText(args[2]))!;
 var rows=left["Rows"]!.AsArray();var actual=right["Rows"]!.AsArray();var ids=rows.Select(r=>r!["Id"]!.GetValue<string>()).ToArray();if(ids.Length!=ids.Distinct().Count()||actual.Select(r=>r!["Id"]!.GetValue<string>()).Distinct().Count()!=actual.Count)throw new InvalidDataException("Unique IDs");
 if(!JsonNode.DeepEquals(rows,actual))throw new InvalidDataException("Public case mismatch");Save(args[3],new{Result="PASS",Rows=rows.Count,ExpectedSha256=Hash(args[1]),ActualSha256=Hash(args[2]),Boundary="Exact retained public rows only; no global/native/security equivalence."});return;
}
if(args[0]=="engine")
{
 var original=File.ReadAllText("/workspace/ReactivePresentationFoundation/validation/XamlXmlWriterMetadata/Program.cs");var local=File.ReadAllText(Root+"/Metadata/Program.cs");
 var pieces=new[]{("Serialization","    internal static bool Accessible", "    static void Validate"),("Comparison","    static int Compare", "    static string PathOf"),("RawMetadata","internal sealed class MappingReader",(string?)null)};
 var receipts=pieces.Select(p=>{string Cut(string s){var start=s.IndexOf(p.Item2,StringComparison.Ordinal);if(start<0)throw new Exception(p.Item2);var end=p.Item3 is null?s.Length:s.IndexOf(p.Item3,start,StringComparison.Ordinal);return s[start..end];}var x=Cut(original);var y=Cut(local);if(x!=y)throw new InvalidDataException("Engine drift "+p.Item1);return new{Name=p.Item1,Bytes=System.Text.Encoding.UTF8.GetByteCount(x),Sha256=Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(x))),BitwiseEqual=true};}).ToArray();
 Save(args[1],new{Source="validation/XamlXmlWriterMetadata/Program.cs",Target="validation/XamlAmbientAccessParity/Metadata/Program.cs",Sections=receipts,Adaptations="Immutable three-type 18-row scope; physical forwarded owner validation; extract raw metadata from physical type assembly; two unsupported interface controls replaced with abstract-method attribute and null-return controls. No serializer/comparator/raw-signature engine drift."});return;
}
if(args[0]=="archive")
{
 var files=new List<object>();foreach(var path in Directory.GetFiles(Root+"/records","*.json",SearchOption.AllDirectories).Where(p=>new FileInfo(p).Length>16000).Order())
 {
  var gz=path+".gz";using(var input=File.OpenRead(path))using(var output=File.Create(gz))using(var zipped=new GZipStream(output,CompressionLevel.SmallestSize))input.CopyTo(zipped);
  files.Add(new{Path=Path.GetRelativePath(Root,path),Sha256=Hash(path),Bytes=new FileInfo(path).Length,GzipPath=Path.GetRelativePath(Root,gz),GzipSha256=Hash(gz)});File.Delete(path);
 }
 Save(args[1],new{Format="lossless-json-gzip-v188",Files=files,Restore="EvidenceV188.dll restore <archive-manifest.json> <new-output-directory>; verifies compressed and restored hashes."});return;
}
if(args[0]=="restore")
{
 if(Directory.Exists(args[2]))throw new IOException("Restore output must be new");Directory.CreateDirectory(args[2]);var manifest=JsonNode.Parse(File.ReadAllText(args[1]))!;
 foreach(var file in manifest["Files"]!.AsArray())
 {
  var gz=Path.Combine(Root,file!["GzipPath"]!.GetValue<string>());if(Hash(gz)!=file["GzipSha256"]!.GetValue<string>())throw new InvalidDataException("Compressed hash");var output=Path.Combine(args[2],file["Path"]!.GetValue<string>());Directory.CreateDirectory(Path.GetDirectoryName(output)!);using(var input=File.OpenRead(gz))using(var unzip=new GZipStream(input,CompressionMode.Decompress))using(var stream=File.Create(output))unzip.CopyTo(stream);if(Hash(output)!=file["Sha256"]!.GetValue<string>())throw new InvalidDataException("Restored hash");
 }
 Console.WriteLine("Lossless restore verified");return;
}
if(args[0]=="finalize")
{
 var guides=new[]{("IAmbientProvider.guidance.cs.txt","https://raw.githubusercontent.com/dotnet/wpf/main/src/Microsoft.DotNet.Wpf/src/System.Xaml/System/Xaml/IAmbientProvider.cs"),("XamlAccessLevel.guidance.cs.txt","https://raw.githubusercontent.com/dotnet/runtime/main/src/libraries/System.Windows.Extensions/src/System/Xaml/Permissions/XamlAccessLevel.cs")};
 Save(Root+"/records/source-guidance.json",new{License="MIT",Files=guides.Select(g=>new{g.Item1,Url=g.Item2,Sha256=Hash(Root+"/records/"+g.Item1)}),Licenses=new[]{"wpf-LICENSE.TXT","runtime-LICENSE.TXT"}.Select(f=>new{File=f,Sha256=Hash(Root+"/records/"+f)}),Use="Public source guidance only. Ambient source combines interface and value in one WPF file. Runtime AccessLevel guidance inspected; no implementation copied into System.Xaml. Exact public shape is separately canonical-metadata gated."});
 var src="/workspace/ReactivePresentationFoundation/src";var names=new[]{"IAmbientProvider","AmbientPropertyValue","XamlAccessLevel"};var inventory=names.Select(n=>new{Type=n,DeclarationFiles=Directory.GetFiles(src,"*.cs",SearchOption.AllDirectories).Where(p=>!p.Contains("/bin/")&&!p.Contains("/obj/")&&System.Text.RegularExpressions.Regex.IsMatch(File.ReadAllText(p),@"\b(class|interface|struct|record)\s+"+n+@"\b")).Order().ToArray()}).ToArray();
 if(inventory.Any(i=>i.DeclarationFiles.Length!=0))throw new InvalidDataException("Actual source absence changed; root integration may be underway");Save(Root+"/records/actual-source-absence.json",new{Root=src,Inventory=inventory,Scope="No actual source edits, product builds/tests, Git, IL/private Microsoft execution by this task."});
 var assets=JsonNode.Parse(File.ReadAllText(Root+"/PackageRestoreProbe/obj/project.assets.json"))!;Save(Root+"/records/package-resolver.json",new{AssetsSha256=Hash(Root+"/PackageRestoreProbe/obj/project.assets.json"),Targets=assets["targets"]!.AsObject().Select(t=>new{Framework=t.Key,Assets=t.Value!.AsObject().Where(a=>a.Key.StartsWith("System.Windows.Extensions/",StringComparison.Ordinal)).Select(a=>new{Package=a.Key,Compile=a.Value!["compile"]?.DeepClone(),Runtime=a.Value["runtime"]?.DeepClone(),RuntimeTargets=a.Value["runtimeTargets"]?.DeepClone()})})});
 var caller=Root+"/Oracle/bin/Release/net10.0/XamlAmbientAccessParity.CanonicalV188";Directory.CreateDirectory(Root+"/records/frozen-caller");foreach(var suffix in new[]{".dll",".pdb",".deps.json",".runtimeconfig.json"})File.Copy(caller+suffix,Root+"/records/frozen-caller/"+Path.GetFileName(caller)+suffix,false);
 Save(Root+"/records/preparation-receipt.json",new{Status="READY-preparation; HOLD-actual-product-acceptance-and-AccessLevel-boundary",CanonicalTypeCount=3,DeclaredMemberRows=18,Inventory=new[]{new{Type="System.Xaml.IAmbientProvider",Rows=5,Owner="System.Xaml",Disposition="Declaration only; abstract MethodDefs exist, RVA0 and PDB sequence points0 required in actual assembly."},new{Type="System.Xaml.AmbientPropertyValue",Rows=5,Owner="System.Xaml",Disposition="Draft executable ctor/getters; six semantic supplement assertions."},new{Type="System.Xaml.Permissions.XamlAccessLevel",Rows=8,Owner="System.Windows.Extensions",Disposition="External forwarded type, no own implementation; public official package Linux PNSE boundary held for root review."}},CanonicalSha256=Hash(Root+"/records/canonical.json"),ScopeSha256=Hash(Root+"/profiles/ambient-access.scope.json"),GenuinePublicRows=41,GenuineSha256=Hash(Root+"/records/genuine.json"),CallerDllSha256=Hash(caller+".dll"),CallerPdbSha256=Hash(caller+".pdb"),MetadataControls=8,DraftSourceMetadata="PASS isolated source fixture only, labelled XamlType/XamlMember placeholders",ActualAcceptance="HOLD; root must integrate real sources, verify physical forwarding/raw identity, compare metadata and replay unchanged caller. Root-owned whole executable file coverage >=98% where required. No global security/native parity claim."});return;
}
throw new ArgumentException("Mode");
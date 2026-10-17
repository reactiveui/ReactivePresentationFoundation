using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Text.Json;
using ChangedCodeCoverage;

if(args.Length!=4)throw new ArgumentException("Coverage ONE_UNFILTERED_COBERTURA LAUNCH_MANIFEST PRODUCT_REPO FRESH_EXTERNAL_RECEIPT");
string report=Path.GetFullPath(args[0]),manifest=Path.GetFullPath(args[1]),product=Path.GetFullPath(args[2]),receipt=Path.GetFullPath(args[3]);Guard.Require(!File.Exists(receipt),"Fresh coverage receipt required.");
using var launch=JsonDocument.Parse(File.ReadAllText(manifest));var l=launch.RootElement;string actor=l.GetProperty("actor").GetString()!,dll=Path.Combine(actor,"System.Xaml.dll"),pdb=Path.Combine(actor,"System.Xaml.pdb");Guard.Pair(dll,pdb);
foreach(var b in l.GetProperty("bindings").EnumerateArray())Guard.Require(Guard.Hash(b.GetProperty("source").GetString()!)==b.GetProperty("sha256").GetString(),"Immutable actor/fixture changed since collection.");
foreach(var p in l.GetProperty("sourceFiles").EnumerateObject())Guard.Require(Guard.Hash(p.Name)==p.Value.GetString(),"Source changed since collection: "+p.Name);
string value=Path.Combine(product,"src/RPF.System.Xaml/AmbientPropertyValue.cs"),provider=Path.Combine(product,"src/RPF.System.Xaml/IAmbientProvider.cs"),forwarder=Path.Combine(product,"src/RPF.System.Xaml/XamlAccessLevel.Forwarder.cs");
foreach(string p in new[]{value,provider,forwarder})Guard.Require(l.GetProperty("sourceFiles").TryGetProperty(p,out _),"Actual full source must be launch-pinned: "+p);
using var pe=new PEReader(File.OpenRead(dll));var md=pe.GetMetadataReader();using var symbols=MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));var debug=symbols.GetMetadataReader();
DocumentHandle Find(string path)
{
 var docs=debug.Documents.Where(h=>debug.GetString(debug.GetDocument(h).Name)==path).ToArray();Guard.Require(docs.Length==1,"Exact actual PDB executable source required: "+path);var d=debug.GetDocument(docs[0]);
 Guard.Require(debug.GetGuid(d.HashAlgorithm).ToString()=="8829d00f-11b8-4213-878b-770e8597ac16"&&Convert.ToHexStringLower(debug.GetBlobBytes(d.Hash))==Guard.Hash(path),"PDB/source checksum mismatch: "+path);return docs[0];
}
var document=Find(value);int[] executable=debug.MethodDebugInformation.SelectMany(h=>debug.GetMethodDebugInformation(h).GetSequencePoints()).Where(p=>!p.IsHidden&&p.Document==document).Select(p=>p.StartLine).Distinct().Order().ToArray();
var whole=CoverageGate.Evaluate(report,product,new Selection([new SelectedFile(value,null)]));var reported=whole.Files.Single().ExecutableLines.Select(e=>e.Number).ToHashSet();Guard.Require(executable.Length>0&&executable.All(reported.Contains),"Whole AmbientPropertyValue denominator must contain every actual PDB executable start line.");
var interfaceType=md.TypeDefinitions.Select(h=>md.GetTypeDefinition(h)).Single(t=>md.GetString(t.Namespace)=="System.Xaml"&&md.GetString(t.Name)=="IAmbientProvider");Guard.Require((interfaceType.Attributes&TypeAttributes.Interface)!=0,"IAmbientProvider must remain an interface.");
var methods=interfaceType.GetMethods().Select(h=>{var m=md.GetMethodDefinition(h);return new{name=md.GetString(m.Name),token=MetadataTokens.GetToken(h),attributes=m.Attributes.ToString(),isAbstract=(m.Attributes&MethodAttributes.Abstract)!=0,rva=m.RelativeVirtualAddress,sequencePoints=debug.GetMethodDebugInformation(h.ToDebugInformationHandle()).GetSequencePoints().Count()};}).ToArray();
Guard.Require(methods.Length==5&&methods.All(m=>m.isAbstract&&m.rva==0&&m.sequencePoints==0),"Exactly FIVE actual abstract RVA0 interface MethodDefs with zero PDB sequence points required; never zero methods.");
var exported=md.ExportedTypes.Select(h=>md.GetExportedType(h)).Where(t=>md.GetString(t.Namespace)=="System.Xaml.Permissions"&&md.GetString(t.Name)=="XamlAccessLevel").ToArray();
Guard.Require(exported.Length==1&&exported[0].IsForwarder&&exported[0].Implementation.Kind==HandleKind.AssemblyReference,"Exactly one actual AccessLevel forwarder required.");
var owner=md.GetAssemblyReference((AssemblyReferenceHandle)exported[0].Implementation);var assemblyName=new AssemblyName{Name=md.GetString(owner.Name),Version=owner.Version,CultureName=owner.Culture.IsNil?string.Empty:md.GetString(owner.Culture)};
if((owner.Flags&AssemblyFlags.PublicKey)!=0)assemblyName.SetPublicKey(md.GetBlobBytes(owner.PublicKeyOrToken));else assemblyName.SetPublicKeyToken(md.GetBlobBytes(owner.PublicKeyOrToken));
Guard.Require(assemblyName.FullName==Frozen.ExtensionsIdentity,"Actual exported type must preserve exact genuine owner.");
Guard.Require(!md.TypeDefinitions.Select(h=>md.GetTypeDefinition(h)).Any(t=>md.GetString(t.Namespace)=="System.Xaml.Permissions"&&md.GetString(t.Name)=="XamlAccessLevel"),"AccessLevel must have no new RPF implementation.");
object Declaration(string path)
{
 var docs=debug.Documents.Where(h=>debug.GetString(debug.GetDocument(h).Name)==path).ToArray();
 foreach(var d in docs){var row=debug.GetDocument(d);Guard.Require(Convert.ToHexStringLower(debug.GetBlobBytes(row.Hash))==Guard.Hash(path),"Declaration PDB checksum mismatch.");}
 var points=debug.MethodDebugInformation.SelectMany(h=>debug.GetMethodDebugInformation(h).GetSequencePoints()).Where(p=>!p.IsHidden&&docs.Contains(p.Document)).ToArray();Guard.Require(points.Length==0,"Declaration-only file unexpectedly executable: "+path);
 return new{source=path,sourceSha256=Guard.Hash(path),pdbDocumentCount=docs.Length,executableSequencePoints=points.Length,coverage="N/A declaration only; actual paired PE/PDB metadata proof"};
}
string extensions=Path.Combine(actor,"System.Windows.Extensions.dll");Guard.Require(Guard.Hash(extensions)==Frozen.ExtensionsSha&&AssemblyName.GetAssemblyName(extensions).FullName==Frozen.ExtensionsIdentity,"External full genuine Extensions owner changed.");
bool passed=whole.Passed;Guard.Save(receipt,new{passed,reportSha256=Guard.Hash(report),launchManifestSha256=Guard.Hash(manifest),actualDllSha256=Guard.Hash(dll),actualPdbSha256=Guard.Hash(pdb),actualMvid=Guard.Mvid(dll),pdbExecutableStartLines=executable,wholeAmbientPropertyValue=whole,interfaceProof=new{methodDefCount=methods.Length,methods,declaration=Declaration(provider)},forwarderProof=new{owner=assemblyName.FullName,declaration=Declaration(forwarder),externalSha256=Guard.Hash(extensions),coverage="External upstream implementation; no new RPF own executable coverage claim"},scope="Whole NEW AmbientPropertyValue.cs separately >=98% executable lines AND branches from the same unfiltered report. No exclusions. Interface and forwarder N/A are actual paired PE/PDB declaration proofs. Existing global gates remain required separately."});
Guard.Require(passed,"Whole actual AmbientPropertyValue file must meet >=98% executable line and branch coverage.");Console.WriteLine($"AmbientPropertyValue lines {whole.Lines.Covered}/{whole.Lines.Total}; branches {whole.Branches.Covered}/{whole.Branches.Total}; FIVE interface declaration methods and external forwarder proven.");

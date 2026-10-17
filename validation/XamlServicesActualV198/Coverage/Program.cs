using System.Reflection.Metadata;
using System.Security.Cryptography;
using System.Text.Json;
using ChangedCodeCoverage;

if(args.Length!=4)throw new ArgumentException("Coverage ONE_UNFILTERED_COBERTURA LAUNCH_MANIFEST PRODUCT_REPO FRESH_EXTERNAL_RECEIPT");
string report=Path.GetFullPath(args[0]),manifest=Path.GetFullPath(args[1]),product=Path.GetFullPath(args[2]),receipt=Path.GetFullPath(args[3]);
Guard.Require(!File.Exists(receipt),"Fresh coverage receipt required.");
using var launch=JsonDocument.Parse(File.ReadAllText(manifest));var l=launch.RootElement;
string actor=l.GetProperty("actor").GetString()!;
Guard.Pair(Path.Combine(actor,"System.Xaml.dll"),Path.Combine(actor,"System.Xaml.pdb"));
foreach(var b in l.GetProperty("bindings").EnumerateArray())Guard.Require(Guard.Hash(b.GetProperty("source").GetString()!)==b.GetProperty("sha256").GetString(),"Immutable actor/fixture changed since collection.");
foreach(var p in l.GetProperty("sourceFiles").EnumerateObject())Guard.Require(Guard.Hash(p.Name)==p.Value.GetString(),"Source changed since collection: "+p.Name);
string services=Path.Combine(product,"src/RPF.System.Xaml/XamlServices.cs"),writer=Path.Combine(product,"src/RPF.System.Xaml/XamlWriter.cs");
Guard.Require(l.GetProperty("sourceFiles").TryGetProperty(services,out _)&&l.GetProperty("sourceFiles").TryGetProperty(writer,out _),"Both actual source hashes must be launch-pinned.");
string[] lines=File.ReadAllLines(writer);string expected="throw new NotImplementedException(\"Missing case in Default processing of XamlNodes.\");";
int[] changed=lines.Select((text,index)=>(text,index)).Where(p=>p.text.Trim()==expected).Select(p=>p.index+1).ToArray();
Guard.Require(changed.Length==1,"Exactly one final changed unknown-node throw span required.");
var whole=CoverageGate.Evaluate(report,product,new Selection([new SelectedFile(services,null)]));
var span=CoverageGate.Evaluate(report,product,new Selection([new SelectedFile(writer,[new LineRange(changed[0],changed[0])])]));
// Read portable sequence-point/source metadata only, never method bodies. This
// prevents a silently truncated report from shrinking the whole-file denominator.
using var symbols=MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(Path.Combine(actor,"System.Xaml.pdb")));var md=symbols.GetMetadataReader();
DocumentHandle Find(string path)
{
 var docs=md.Documents.Where(h=>md.GetString(md.GetDocument(h).Name)==path).ToArray();Guard.Require(docs.Length==1,"Actual product PDB must identify the exact source path: "+path);
 var d=md.GetDocument(docs[0]);Guard.Require(md.GetGuid(d.HashAlgorithm).ToString()=="8829d00f-11b8-4213-878b-770e8597ac16"&&Convert.ToHexStringLower(md.GetBlobBytes(d.Hash))==Guard.Hash(path),"Actual product PDB/source checksum mismatch: "+path);return docs[0];
}
var document=Find(services);_=Find(writer);
int[] executable=md.MethodDebugInformation.SelectMany(h=>md.GetMethodDebugInformation(h).GetSequencePoints()).Where(p=>!p.IsHidden&&p.Document==document).Select(p=>p.StartLine).Distinct().Order().ToArray();
var reported=whole.Files.Single().ExecutableLines.Select(e=>e.Number).ToHashSet();
Guard.Require(executable.Length>0&&executable.All(reported.Contains),"Whole XamlServices file coverage must include every actual PDB executable sequence-point start line.");
Guard.Require(span.Files.Single().ExecutableLines.Length>0,"Changed existing XamlWriter throw must have an executable coverage denominator.");
bool passed=whole.Passed&&span.Passed;
Guard.Save(receipt,new{passed,reportSha256=Guard.Hash(report),launchManifestSha256=Guard.Hash(manifest),actualProductDllSha256=Guard.Hash(Path.Combine(actor,"System.Xaml.dll")),actualProductPdbSha256=Guard.Hash(Path.Combine(actor,"System.Xaml.pdb")),actualProductMvid=Guard.Mvid(Path.Combine(actor,"System.Xaml.dll")),pdbExecutableStartLines=executable,wholeXamlServices=whole,changedXamlWriterThrow=span,scope="Two separate >=98% executable line and branch gates from the same unfiltered report. Whole new XamlServices.cs and the final changed existing XamlWriter.WriteNode unknown-node throw span. No exclusions or report filtering."});
Guard.Require(passed,"Actual whole XamlServices and existing XamlWriter changed-span line/branch gates must each meet 98%.");
Console.WriteLine($"Whole XamlServices: lines {whole.Lines.Covered}/{whole.Lines.Total}, branches {whole.Branches.Covered}/{whole.Branches.Total}; changed XamlWriter throw: lines {span.Lines.Covered}/{span.Lines.Total}, branches {span.Branches.Covered}/{span.Branches.Total}; PASS");

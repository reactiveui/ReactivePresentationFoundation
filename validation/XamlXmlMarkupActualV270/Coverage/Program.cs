using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

if(args.Length!=6)throw new ArgumentException("Coverage COBERTURA ACTUAL_SX_DLL PAIRED_PDB REPO V270_HARNESS FRESH_RECEIPT");
string coverage=Path.GetFullPath(args[0]),dll=Path.GetFullPath(args[1]),pdbPath=Path.GetFullPath(args[2]),repo=Path.GetFullPath(args[3]),harness=Path.GetFullPath(args[4]),output=Path.GetFullPath(args[5]);
string diffPath=Path.Combine(harness,"records/product-xml-v288.diff");Guard.Require(Guard.Hash(diffPath)=="1156ca3a8f28d2b56609759e8e4bed05d1c1a3f6795c5b6e89112f001822112d","Independent root current V288 XML diff anchor changed.");
var sourceChecksums=MarkupGuard.PairAndSources(dll,pdbPath);using var pe=new PEReader(File.OpenRead(dll));using var symbols=MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdbPath));var md=pe.GetMetadataReader();var pdb=symbols.GetMetadataReader();
Guard.Require(md.GetString(md.GetAssemblyDefinition().Name)=="System.Xaml","Actual System.Xaml PE required.");
var changed=new Dictionary<string,HashSet<int>>(StringComparer.Ordinal);var addedPrivateHelpers=new HashSet<(string owner,string name)>();var removedPrivateHelpers=new HashSet<(string owner,string name)>();string? owner=null;int lineNumber=0;
foreach(string text in File.ReadLines(diffPath))
{
 if(text.StartsWith("+++ b/",StringComparison.Ordinal)){owner=text[6..];changed.Add(owner,[]);continue;}
 var match=CoveragePatterns.DiffHunk().Match(text);if(match.Success){lineNumber=int.Parse(match.Groups[1].Value,System.Globalization.CultureInfo.InvariantCulture);continue;}
 if(owner is null||text.StartsWith("---",StringComparison.Ordinal)||text.StartsWith("diff ",StringComparison.Ordinal)||text.StartsWith("index ",StringComparison.Ordinal)||text.StartsWith("\\",StringComparison.Ordinal))continue;
 if(text.StartsWith('+')||text.StartsWith('-'))
 {
  var declaration=CoveragePatterns.PrivateMethod().Match(text[1..]);if(declaration.Success)(text[0]=='+'?addedPrivateHelpers:removedPrivateHelpers).Add((owner,declaration.Groups[1].Value));
 }
 if(text.StartsWith('+')){changed[owner].Add(lineNumber++);}else if(!text.StartsWith('-'))lineNumber++;
}
string[] expectedOwners=["src/RPF.System.Xaml/XamlXmlWriter.Members.cs","src/RPF.System.Xaml/XamlXmlWriter.Objects.cs","src/RPF.System.Xaml/XmlObjectFrame.cs"];
Guard.Require(changed.Keys.Order().SequenceEqual(expectedOwners.Order()),"Exact three root changed XML files required.");
var sources=expectedOwners.ToDictionary(p=>p,p=>Guard.Hash(Path.Combine(repo,p)));var expectedHashes=new Dictionary<string,string>{[expectedOwners[0]]="57889ab8005649f99f9ff25614f984e6f95f220b997389c72e181ef2d750d6f8",[expectedOwners[1]]="340c657140549384b3624c54fe1c084e61cd2e0b3d3a8edee1026e0156ccbbad",[expectedOwners[2]]="664c8401ae88ea77d6179f72be0d6419bbbb5570177a960ee0621f77e09e76d5"};foreach(var pair in sources)Guard.Require(pair.Value==expectedHashes[pair.Key],"Current source differs from root pinned diff version: "+pair.Key);
var documents=pdb.Documents.ToDictionary(h=>h,h=>{var d=pdb.GetDocument(h);return Path.GetFullPath(pdb.GetString(d.Name));});
string? Owner(string path)=>expectedOwners.SingleOrDefault(p=>Path.GetFullPath(Path.Combine(repo,p))==path);
var selected=expectedOwners.ToDictionary(p=>p,_=>new HashSet<int>());var methodScopes=new List<(string owner,string name,HashSet<int> lines)>();
var helpers=new Dictionary<string,string>(StringComparer.Ordinal)
{
 ["CanBufferMember"]=expectedOwners[0],
 ["QuoteMarkupArgument"]=expectedOwners[0],
 ["GetMarkupMemberName"]=expectedOwners[0],
 ["GetPositionalMember"]=expectedOwners[0],
 ["FindConstructorArgumentMember"]=expectedOwners[0],
 ["WriteCompletedMember"]=expectedOwners[0],
 ["CommitBufferedValueObject"]=expectedOwners[0],
 ["GetObjectName"]=expectedOwners[1],
 ["CanBufferMarkupExtension"]=expectedOwners[1],
 ["WriteObjectElement"]=expectedOwners[1],
 ["CommitPendingObject"]=expectedOwners[1]
};
addedPrivateHelpers.ExceptWith(removedPrivateHelpers);Guard.Require(addedPrivateHelpers.SetEquals(helpers.Select(h=>(h.Value,h.Key))),"All eleven new private helper declarations in the pinned current Git diff must match the complete whole-method gate inventory.");
foreach(var handle in md.MethodDefinitions)
{
 var method=md.GetMethodDefinition(handle);string name=md.GetString(method.Name);var info=pdb.GetMethodDebugInformation(MetadataTokens.MethodDebugInformationHandle(MetadataTokens.GetRowNumber(handle)));var points=info.GetSequencePoints().Where(p=>!p.IsHidden).ToArray();
 var byOwner=new Dictionary<string,HashSet<int>>(StringComparer.Ordinal);
 foreach(var point in points)
 {
  var document=point.Document.IsNil?info.Document:point.Document;if(document.IsNil)continue;string? file=Owner(documents[document]);if(file is null)continue;
  Guard.Require(sourceChecksums[documents[document]]==sources[file],"Paired actual PDB owner differs from pinned root source.");
  if(changed[file].Any(n=>n>=point.StartLine&&n<=point.EndLine))selected[file].Add(point.StartLine);
  if(!byOwner.TryGetValue(file,out var lines)){lines=[];byOwner.Add(file,lines);}lines.Add(point.StartLine);
 }
 var declaringType=md.GetTypeDefinition(method.GetDeclaringType());
 if(md.GetString(declaringType.Namespace)=="System.Xaml"&&md.GetString(declaringType.Name)=="XamlXmlWriter"&&helpers.TryGetValue(name,out string? expectedOwner))
 {
  Guard.Require(method.RelativeVirtualAddress!=0&&(method.Attributes&MethodAttributes.MemberAccessMask)==MethodAttributes.Private&&byOwner.Count==1,"New helper must be a private executable actual System.Xaml.XamlXmlWriter PE method with one PDB owner: "+name);
  var entry=byOwner.Single();Guard.Require(entry.Key==expectedOwner&&entry.Value.Count>0,"New helper must have all executable PDB points in its pinned source owner: "+name);methodScopes.Add((entry.Key,name,entry.Value));selected[entry.Key].UnionWith(entry.Value);
 }
}
Guard.Require(methodScopes.Count==helpers.Count&&methodScopes.Select(s=>s.name).Order().SequenceEqual(helpers.Keys.Order()),"All eleven new whole private helpers required, with unique exact PE/PDB/type/source ownership.");
var xml=XDocument.Load(coverage);var root=xml.Root!;var classes=root.Descendants("class").ToArray();
int Number(XElement e,string key)=>int.Parse(e.Attribute(key)?.Value??throw new InvalidDataException("Missing Cobertura "+key),System.Globalization.CultureInfo.InvariantCulture);
bool Rate(int covered,int total)=>total==0||(long)covered*100>=(long)total*98;
bool IsBranch(XElement element){string? value=element.Attribute("branch")?.Value;if(value is null)return false;Guard.Require(value==value.Trim()&&bool.TryParse(value,out _),"Invalid Cobertura branch boolean: "+value);return bool.Parse(value);}
var areas=new List<object>();int aggregateLines=0,aggregateCovered=0,aggregateBranches=0,aggregateBranchesCovered=0;bool pass=true;
void Measure(string file,HashSet<int> selection,string scope,bool aggregate)
{
 bool Matches(XElement c){string path=(c.Attribute("filename")?.Value??"").Replace('\\','/');return path==file||path==Path.GetFullPath(Path.Combine(repo,file))||path.EndsWith("/"+file,StringComparison.Ordinal);}
 var fileClasses=classes.Where(Matches).ToArray();Guard.Require(fileClasses.Length>0,"Full unfiltered coverage missing exact owner: "+file);
 var lines=fileClasses.SelectMany(c=>c.Element("lines")?.Elements("line")??[]).Where(l=>selection.Contains(Number(l,"number"))).GroupBy(l=>Number(l,"number")).ToArray();
 var missing=selection.Except(lines.Select(l=>l.Key)).Order().ToArray();int total=lines.Length,covered=lines.Count(g=>g.Any(l=>Number(l,"hits")>0)),branches=0,branchesCovered=0;
 foreach(var group in lines)foreach(var element in group.Where(IsBranch))
 {
  string counts=element.Attribute("condition-coverage")?.Value??"";var match=CoveragePatterns.BranchCounts().Match(counts);Guard.Require(match.Success,"Exact Cobertura branch counts required.");int hit=int.Parse(match.Groups[1].Value,System.Globalization.CultureInfo.InvariantCulture),count=int.Parse(match.Groups[2].Value,System.Globalization.CultureInfo.InvariantCulture);Guard.Require(count>0&&hit>=0&&hit<=count,"Invalid branch count range.");branches+=count;branchesCovered+=hit;
 }
 bool accepted=selection.Count>0&&total>0&&missing.Length==0&&Rate(covered,total)&&Rate(branchesCovered,branches);pass&=accepted;
 if(aggregate){aggregateLines+=total;aggregateCovered+=covered;aggregateBranches+=branches;aggregateBranchesCovered+=branchesCovered;}
 areas.Add(new{file,scope,pass=accepted,total,covered,branches,branchesCovered,pdbExecutableStartLines=selection.Order().ToArray(),missing,uncovered=lines.Where(g=>!g.Any(l=>Number(l,"hits")>0)).Select(g=>g.Key).ToArray()});
}
foreach(string file in expectedOwners)Measure(file,selected[file],"all changed executable diff spans plus whole new helpers in this file",true);
foreach(var scope in methodScopes)Measure(scope.owner,scope.lines,"whole new private helper "+scope.name,false);
bool aggregatePass=aggregateLines>0&&aggregateBranches>0&&Rate(aggregateCovered,aggregateLines)&&Rate(aggregateBranchesCovered,aggregateBranches);pass&=aggregatePass;
Guard.Save(output,new{pass,policy="One complete unfiltered report retained unchanged. >=98% lines AND branches over union of all changed executable Git diff spans and all whole new private helpers; aggregate, every changed file, and each new helper enforced. Strict Cobertura bool parsing, every reported branch site summed, paired PE/PDB/source ownership and executable completeness required. Raw whole-collection root counts are context only.",coverage,coverageSha256=Guard.Hash(coverage),dll,dllSha256=Guard.Hash(dll),pdbPath,pdbSha256=Guard.Hash(pdbPath),mvid=md.GetGuid(md.GetModuleDefinition().Mvid),diffPath,diffSha256=Guard.Hash(diffPath),sources,actualWholeSxSourceClosure=sourceChecksums,global=new{pass=aggregatePass,lines=aggregateLines,coveredLines=aggregateCovered,branches=aggregateBranches,coveredBranches=aggregateBranchesCovered},entireCollectionContext=new{enforced=false,lines=Number(root,"lines-valid"),coveredLines=Number(root,"lines-covered"),branches=Number(root,"branches-valid"),coveredBranches=Number(root,"branches-covered")},areas});
Guard.Require(pass,"Changed XML98% line AND branch coverage gate failed; raw report and full receipt retained.");Console.WriteLine("PASS changed XML aggregate/per-file and all whole new helper line+branch98% gates.");

internal static partial class CoveragePatterns
{
 [GeneratedRegex(@"^@@ -\d+(?:,\d+)? \+(\d+)(?:,\d+)? @@")]
 internal static partial Regex DiffHunk();

 [GeneratedRegex(@"\((\d+)/(\d+)\)$")]
 internal static partial Regex BranchCounts();

 [GeneratedRegex(@"^\s*private\s+(?:(?:static|async|unsafe|extern|partial|new)\s+)*[A-Za-z_][\w.<>,?\[\]]*\s+([A-Za-z_]\w*)\s*\(")]
 internal static partial Regex PrivateMethod();
}

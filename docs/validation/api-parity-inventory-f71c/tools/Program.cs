using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
static string Hash(string p) { using var f=File.OpenRead(p); return Convert.ToHexStringLower(SHA256.HashData(f)); }
static object Guard(string p) => new { path=Path.GetFullPath(p),sha256=Hash(p),bytes=new FileInfo(p).Length };
static JsonObject Obj(object x)=>JsonSerializer.SerializeToNode(x)!.AsObject();
if(args[0]=="prepare") {
 var root=args[1];var products=args[2];var output=args[3];
 var old=JsonNode.Parse(File.ReadAllText(Path.Combine(root,"artifacts/api-parity-current-inventory/inputs.json")))!.AsObject();
 var files=Directory.GetFiles(products).Order(StringComparer.Ordinal).ToArray(); if(files.Length!=18)throw new Exception("Expected18");
 old["candidate"]=new JsonArray(files.Where(p=>p.EndsWith(".dll",StringComparison.Ordinal)).Select(p=>(JsonNode)Obj(new{role="rpf",requireReferenceAssembly=false,file=Guard(p)})).ToArray());
 old["evidence"]=new JsonArray(files.Where(p=>!p.EndsWith(".dll",StringComparison.Ordinal)).Select(p=>(JsonNode)Obj(Guard(p))).Append(Obj(Guard(Path.Combine(root,"docs/wpf-control-compatibility.json")))).ToArray());
 old["snapshotProducts"]=new JsonArray(files.Select(p=>(JsonNode)Obj(Guard(p))).ToArray());old["baseline"]="Published f71c0be1 public metadata snapshot, current nonvirtual15 plus additive SX trio; type/member presence only";
 File.WriteAllText(output,old.ToJsonString(new JsonSerializerOptions{WriteIndented=true}));return;
}
if(args[0]=="analyze") {
 var output=args[1];var old=args[2];
 static List<JsonObject> Rows(string p)=>File.ReadLines(p).Select(l=>JsonNode.Parse(l)!.AsObject()).ToList();
 static string S(JsonNode x,string k)=>x[k]!.GetValue<string>();
 static bool B(JsonNode x,string k)=>x[k]!.GetValue<bool>();
 static int I(JsonNode x,string k)=>x[k]!.GetValue<int>();
 static string Key(JsonNode m)=>$"{S(m,"kind")}|{S(m,"name")}|{B(m,"static")}|{S(m,"type")}|{string.Join(';',m["parameters"]!.AsArray().Select(p=>S(p!,"type")))}|{m["genericParameters"]!.AsArray().Count}";
 static void Write(string p,object x)=>File.WriteAllText(p,JsonSerializer.Serialize(x,new JsonSerializerOptions{WriteIndented=true}));
 var reference=Rows(Path.Combine(output,"audit/reference-declarations.jsonl"));var candidate=Rows(Path.Combine(output,"audit/candidate-declarations.jsonl")).ToDictionary(x=>S(x,"fullName"));
 var comparisons=Rows(Path.Combine(output,"audit/type-comparisons.jsonl"));var previous=Rows(Path.Combine(old,"audit/type-comparisons.jsonl"));
 var queue=JsonNode.Parse(File.ReadAllText(Path.Combine(output,"worklist-candidate.json")))!["workItems"]!.AsArray();
 var sealing=new List<object>();var slots=new List<object>();var shapes=new List<object>();
 foreach(var r in reference){if(!candidate.TryGetValue(S(r,"fullName"),out var c))continue;
  if(B(r,"sealed")!=B(c,"sealed"))sealing.Add(new{type=S(r,"fullName"),assembly=S(r,"assembly"),referenceSealed=B(r,"sealed"),candidateSealed=B(c,"sealed"),referenceBase=S(r,"baseType"),candidateBase=S(c,"baseType")});
  if(B(r,"abstract")!=B(c,"abstract") || S(r,"baseType")!=S(c,"baseType"))shapes.Add(new{type=S(r,"fullName"),referenceAbstract=B(r,"abstract"),candidateAbstract=B(c,"abstract"),referenceBase=S(r,"baseType"),candidateBase=S(c,"baseType")});
  var cm=c["members"]!.AsArray().Where(m=>S(m!,"kind")=="method").GroupBy(m=>Key(m!)).ToDictionary(g=>g.Key,g=>g.ToArray());
  foreach(var m in r["members"]!.AsArray().Where(m=>S(m!,"kind")=="method")){
   if(!cm.TryGetValue(Key(m!),out var found))continue;
   static string Slot(JsonNode m)=>string.Join(',',S(m,"metadataFlags").Split(',',StringSplitOptions.TrimEntries).Where(f=>f is "Virtual" or "Final" or "NewSlot" or "VtableLayoutMask" or "Abstract"));
   if(found.All(c=>Slot(c!)!=Slot(m!)))slots.Add(new{type=S(r,"fullName"),assembly=S(r,"assembly"),signature=Key(m!),referenceFlags=S(m!,"metadataFlags"),candidateFlags=found.Select(c=>S(c!,"metadataFlags")).ToArray(),excludedByTaskScope=S(r,"fullName").Contains("WebBrowser")});
  }
 }
 var present=comparisons.Where(c=>!B(c,"missingType")).ToArray();var oldPresent=previous.Where(c=>!B(c,"missingType")).ToArray();
 var added=present.Where(c=>!oldPresent.Any(o=>S(o,"type")==S(c,"type")&&S(o,"assembly")==S(c,"assembly"))).Select(c=>new{type=S(c,"type"),assembly=S(c,"assembly")}).ToArray();
 var eligible=queue.Where(n=>n!["unresolvedPrerequisites"]!.AsArray().Count==0).ToArray();
 var foundationNames=new[]{"System.Windows.Threading.DispatcherObject","System.Windows.DependencyObject","System.Windows.Freezable","System.Windows.Media.Visual","System.Windows.UIElement","System.Windows.FrameworkElement","System.Windows.FrameworkContentElement","System.Windows.Markup.ValueSerializer","System.Windows.Threading.Dispatcher","System.Windows.Threading.DispatcherOperation","System.Windows.PropertyMetadata","System.Windows.UIPropertyMetadata","System.Windows.FrameworkPropertyMetadata","System.Windows.FrameworkTemplate","System.Windows.IInputElement","System.Windows.ContentElement","System.Windows.Media.Animation.Animatable","System.Windows.Media.Animation.AnimationTimeline","System.Windows.Media.Animation.Timeline","System.Windows.Media.Animation.Clock","System.Windows.Media.ContainerVisual","System.Windows.Input.InputEventArgs","System.Windows.Input.KeyboardEventArgs","System.Windows.Data.CollectionView","System.Windows.Controls.UIElementCollection","System.Windows.Data.RelativeSource","System.Windows.Data.BindingBase"};
 Write(Path.Combine(output,"sealing-differences.json"),sealing);Write(Path.Combine(output,"virtual-slot-differences.json"),slots);Write(Path.Combine(output,"base-abstract-differences.json"),shapes);
 Write(Path.Combine(output,"foundation-queue.json"),queue.Where(n=>foundationNames.Contains(S(n!,"type"))).ToArray());
 Write(Path.Combine(output,"eligible-missing-priorities.json"),eligible.Where(n=>S(n!,"declarationState")=="absent").Take(30).ToArray());
 Write(Path.Combine(output,"selected-foundation-gaps.json"),Rows(Path.Combine(output,"audit/member-gaps.jsonl")).Where(r=>foundationNames.Contains(S(r,"type"))).Select(r=>new{type=S(r,"type"),missing=r["missingSdkSignatures"]!.AsArray().Select(m=>new{kind=S(m!,"kind"),name=S(m!,"name"),signature=S(m!,"signature")}).ToArray(),differences=r["sameSdkSignatureDeclarationDifferences"]}));
 Write(Path.Combine(output,"summary-current.json"),new{scope="Declared public/protected metadata only; member/accessor rows coexist. Exact row excludes custom attributes and recursive NRT. No runtime certification.",referenceTypes=comparisons.Count,presentTypes=present.Length,missingTypes=comparisons.Count-present.Length,previousPresent=oldPresent.Length,added,referenceRows=reference.Sum(r=>r["members"]!.AsArray().Count),candidateRows=candidate.Values.Sum(r=>r["members"]!.AsArray().Count),presentReferenceRows=present.Sum(c=>I(c,"referenceDeclarationRows")),presentMissingSdkRows=present.Sum(c=>I(c,"missingSdkSignatureRows")),presentMissingExactRows=present.Sum(c=>I(c,"missingExactDeclarationRows")),previousPresentMissingSdkRows=oldPresent.Sum(c=>I(c,"missingSdkSignatureRows")),previousPresentMissingExactRows=oldPresent.Sum(c=>I(c,"missingExactDeclarationRows")),allMissingSdkRows=comparisons.Sum(c=>I(c,"missingSdkSignatureRows")),allMissingExactRows=comparisons.Sum(c=>I(c,"missingExactDeclarationRows")),allMissingSdkRowsBefore=previous.Sum(c=>I(c,"missingSdkSignatureRows")),allMissingExactRowsBefore=previous.Sum(c=>I(c,"missingExactDeclarationRows")),ownerMismatch=present.Count(c=>!B(c,"assemblyOwnerMatchesOrForwarded")),presentWithZeroDeclaredDebtAndMatchingShape=present.Count(c=>I(c,"missingExactDeclarationRows")==0&&B(c,"typeShapeMatches")&&B(c,"baseMatches")&&B(c,"interfacesMatch")&&B(c,"assemblyOwnerMatchesOrForwarded")),sealingDifferences=sealing.Count,slotDifferences=slots.Count,baseAbstractDifferences=shapes.Count});return;
}
if(args[0]=="report") {
 var output=args[1];
 foreach(var name in new[]{"foundation-queue.json","eligible-missing-priorities.json"}) {
  Console.WriteLine(name);
  foreach(var n in JsonNode.Parse(File.ReadAllText(Path.Combine(output,name)))!.AsArray().Take(20))Console.WriteLine($"rank {n!["rank"]}: {n["type"]}; fanout {n["transitiveDependentTypes"]}; missing SDK/exact {n["declaredSdkSignatureDebtRows"]}/{n["declaredExactContractDebtRows"]}; deps {n["unresolvedPrerequisites"]}");
 }
 foreach(var n in JsonNode.Parse(File.ReadAllText(Path.Combine(output,"selected-foundation-gaps.json")))!.AsArray()) {
  Console.WriteLine($"{n!["type"]}: missing {string.Join(",",n["missing"]!.AsArray().Select(m=>m!["name"]!.GetValue<string>()))}; differences {string.Join(",",n["differences"]!.AsArray().Select(m=>m!["reference"]!["name"]!.GetValue<string>()))}");
 }
 return;
}
if(args[0]=="guards") {
 var output=args[1];var root=args[2];
 var guards=new[]{("producers",541),("tests",303),("attribute",3),("products",18),("tools",8)};
 var records=new List<object>();
 foreach(var (name,count) in guards){var path=Path.Combine(output,name+"-final.txt");var lines=File.ReadAllLines(path);if(lines.Length!=count||lines.Any(l=>!l.EndsWith(": OK",StringComparison.Ordinal)))throw new Exception("Guard count or success mismatch "+name);records.Add(new{name,count,allPass=true,receipt=Guard(path)});}
 var current=JsonNode.Parse(File.ReadAllText(Path.Combine(output,"inputs-expanded.json")))!;var old=JsonNode.Parse(File.ReadAllText(Path.Combine(root,"artifacts/api-parity-current-inventory/inputs.json")))!;
 if(!JsonNode.DeepEquals(current["reference"],old["reference"])||current["reference"]!.AsArray().Count!=22||current["candidate"]!.AsArray().Count!=6||current["snapshotProducts"]!.AsArray().Count!=18)throw new Exception("Scope identity mismatch");
 File.WriteAllText(Path.Combine(output,"guard-summary.json"),JsonSerializer.Serialize(new{executionHead=File.ReadAllText(Path.Combine(output,"execution-head.txt")).Trim(),productFiles=18,producerInputs=542,currentTestSources=303,additionalFixtureInputs=2,referenceAssemblies=22,candidateAssemblies=6,pinnedReferenceSetIdentical=true,guards=records,inputs=Guard(Path.Combine(output,"inputs-expanded.json")),fullOutputs=Guard(Path.Combine(output,"full-output-identities.sha256")),scannerExecution=Guard(Path.Combine(output,"audit/execution.json")),helper=Guard(Path.Combine(output,"bin/Release/net10.0/Status.dll")),productBuilds=0,behaviorCertification=false},new JsonSerializerOptions{WriteIndented=true}));return;
}
throw new ArgumentException("prepare ROOT PRODUCTS NEW_MANIFEST | analyze OUTPUT HISTORICAL_OUTPUT | report OUTPUT | guards OUTPUT ROOT");

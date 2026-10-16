using System.Text.Json;
using System.Text.Json.Nodes;


internal static class Program
{
private static int Main(string[] args)
{
if(args is not [var beforePath,var afterPath,var output])throw new ArgumentException("Use BEFORE_JSON AFTER_JSON NEW_OUTPUT.");
var before=JsonNode.Parse(File.ReadAllText(beforePath))!;
var after=JsonNode.Parse(File.ReadAllText(afterPath))!;
var differences=new List<string>();var rawDeltas=new List<object>();var counts=new Dictionary<string,int>{{"publicTypes",0},{"publicNrtPositions",0},{"existingPrivateNrtPositions",0}};
foreach(var contract in before["contracts"]!.AsArray())
{
 var name=contract!["name"]!.GetValue<string>();var old=contract["candidate"]!;
 var current=after["contracts"]!.AsArray().Single(c=>c!["name"]!.GetValue<string>()==name)!["candidate"]!;
 counts["publicTypes"]++;
 var oldModel=Normalize(old,name);var newModel=Normalize(current,name);
 if(!JsonNode.DeepEquals(oldModel,newModel))differences.Add(name+": public/protected CLR/slot/default/semantic-attribute/recursive-NRT/interface-row change");
 CollectRaw(old,current,name,rawDeltas);
 counts["publicNrtPositions"]+=CountNrt(old);
}
foreach(var type in before["privateTypes"]!.AsArray())
{
 var name=type!["FullName"]!.GetValue<string>();var current=after["privateTypes"]!.AsArray().Single(t=>t!["FullName"]!.GetValue<string>()==name)!;
 CollectRaw(type,current,name+" [own declared private-inclusive]",rawDeltas);
 foreach(var kind in new[]{"fields","properties"})foreach(var item in type[kind]!.AsArray())
 {
  var match=current[kind]!.AsArray().Single(i=>i!["Name"]!.GetValue<string>()==item!["Name"]!.GetValue<string>())!;
  CompareNrt(item!["nullable"],match["nullable"],name+"::"+item["Name"],counts,differences);
 }
 foreach(var kind in new[]{"methods","constructors"})foreach(var method in type[kind]!.AsArray())
 {
  var match=MatchMethod(method!,current[kind]!.AsArray(),name,kind);
  if(match is null){differences.Add(name+"::"+Key(method!)+": existing private-inclusive method unpaired");continue;}
  if(kind=="methods")CompareNrt(method!["returns"]!["nullable"],match["returns"]!["nullable"],name+"::"+Key(method!)+":return",counts,differences);
  var parameters=method!["parameters"]!.AsArray();var actual=match["parameters"]!.AsArray();
  var shift=name=="System.Windows.DependencyObject" && method["Name"]?.GetValue<string>()=="CommitExpressionBase";
  for(var i=0;i<parameters.Count;i++)CompareNrt(parameters[i]!["nullable"],actual[i+(shift && i>=2?1:0)]!["nullable"],name+"::"+Key(method)+":param"+i,counts,differences);
 }
}
if(File.Exists(output))throw new IOException("Require new output.");
File.WriteAllText(output,JsonSerializer.Serialize(new{passed=differences.Count==0,scope="Six existing declared public/protected contract surfaces compare CLR shape/defaults/semantic attributes and recursive effective NRT plus interface closure rows. Raw NullableContext/NullableAttribute deltas remain explicitly listed, not raw-equivalence claims. Own six-root private-inclusive fields/properties/method-return/parameter NRT is compared separately; known internal owner-parameter changes are paired. This is not a runtime GetInterfaceMap probe or all-assembly private-NRT claim. Type NullableAttribute (base/interface annotation flags) remains in the semantic type shape; only type default NullableContext is separate. No Microsoft bodies are read.",counts,differences,rawAttributeDeltas=rawDeltas},new JsonSerializerOptions{WriteIndented=true})+"\n");
return differences.Count==0?0:1;

}
private static void CompareNrt(JsonNode? left,JsonNode? right,string name,Dictionary<string,int> counts,List<string> differences)
{
 counts["existingPrivateNrtPositions"]++;
 if(!JsonNode.DeepEquals(left,right))differences.Add(name+":effective recursive NRT");
}
private static JsonNode Normalize(JsonNode node,string location)
{
 var clone=node.DeepClone();Walk(clone,location);return clone;
}
private static void Walk(JsonNode? node,string location)
{
 if(node is JsonObject obj)
 {
  if(obj["attributes"] is JsonArray attrs)
  {
   var isType=obj.ContainsKey("FullName");
   foreach(var attr in attrs.ToArray())
   {
    var type=JsonNode.Parse(attr!.GetValue<string>())!["type"]!.GetValue<string>();
    if(type=="System.Runtime.CompilerServices.NullableContextAttribute" || !isType && type=="System.Runtime.CompilerServices.NullableAttribute")attrs.Remove(attr);
   }
  }
  foreach(var pair in obj.ToArray())Walk(pair.Value,location+"/"+pair.Key);
  foreach(var kind in new[]{"methods","constructors","fields","events","properties"})if(obj[kind] is JsonArray many)
  {
   var sorted=many.Select(i=>i!.DeepClone()).OrderBy(Key,StringComparer.Ordinal).ToArray();many.Clear();foreach(var item in sorted)many.Add(item);
  }
 }
 else if(node is JsonArray array)foreach(var item in array)Walk(item,location);
}
private static void CollectRaw(JsonNode old,JsonNode current,string name,List<object> rawDeltas)
{
 if(old["attributes"] is JsonArray attrs && current["attributes"] is JsonArray next && !JsonNode.DeepEquals(attrs,next))rawDeltas.Add(new{symbol=name,before=attrs.DeepClone(),after=next.DeepClone()});
 foreach(var kind in new[]{"methods","constructors","fields","events","properties"})if(old[kind] is JsonArray items && current[kind] is JsonArray actual)
 foreach(var item in items)
 {
  var match=kind is "methods" or "constructors"?MatchMethod(item!,actual,old["FullName"]?.GetValue<string>()??"",kind):actual.SingleOrDefault(n=>Key(n!)==Key(item!));
  if(match is not null)CollectRaw(item!,match,name+"/"+kind+":"+Key(item!),rawDeltas);
 }
 if(old["returns"] is {} result && current["returns"] is {} other)CollectRaw(result,other,name+":return",rawDeltas);
 if(old["parameters"] is JsonArray parameters && current["parameters"] is JsonArray actualParams)
 foreach(var parameter in parameters)
 {
  var match=actualParams.SingleOrDefault(p=>p!["Name"]?.GetValue<string>()==parameter!["Name"]?.GetValue<string>());
  if(match is not null)CollectRaw(parameter!,match,name+":param"+parameter!["Position"],rawDeltas);
 }
}
private static int CountNrt(JsonNode? node)=>node is JsonObject obj?obj.Sum(p=>(p.Key=="nullable"?1:0)+CountNrt(p.Value)):node is JsonArray many?many.Sum(CountNrt):0;
private static string Key(JsonNode node)=>(node["Name"]?.GetValue<string>()??".ctor")+"("+string.Join(',',node["parameters"]?.AsArray().Select(p=>p!["type"]!.GetValue<string>())??[])+")";
private static JsonNode? MatchMethod(JsonNode method,JsonArray candidates,string owner,string kind)
{
 var exact=candidates.SingleOrDefault(m=>Key(m!)==Key(method));if(exact is not null)return exact;
 var name=method["Name"]?.GetValue<string>()??".ctor";
 if(owner=="System.Windows.DependencyObject" && name=="CommitExpressionBase")return candidates.SingleOrDefault(m=>m!["Name"]?.GetValue<string>()==name);
 if(owner=="System.Windows.Data.BindingExpressionBase" && kind=="constructors" || owner=="System.Windows.Data.BindingBase" && name is "ResolveTargetValue" or "GetFallbackValue")
 return candidates.SingleOrDefault(m=>(m!["Name"]?.GetValue<string>()??".ctor")==name && m["parameters"]!.AsArray().Count==method["parameters"]!.AsArray().Count);
 return null;
}
}

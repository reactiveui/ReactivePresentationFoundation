using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Mono.Cecil;
using Mono.Cecil.Cil;

internal static class Program
{
private const string Owner = "System.Windows.ResourceDictionary";
private static int Main(string[] args)
{
if(args.Length!=3 || args.Take(2).Any(p=>p.Contains("microsoft.windowsdesktop.app.ref",StringComparison.Ordinal))) throw new ArgumentException("Supply two own PF implementations and the pinned public reference.");
using var before=AssemblyDefinition.ReadAssembly(args[0]);
using var after=AssemblyDefinition.ReadAssembly(args[1]);
using var reference=AssemblyDefinition.ReadAssembly(args[2]);
if(before.CustomAttributes.Any(a=>a.AttributeType.Name=="ReferenceAssemblyAttribute") || after.CustomAttributes.Any(a=>a.AttributeType.Name=="ReferenceAssemblyAttribute") || !reference.CustomAttributes.Any(a=>a.AttributeType.Name=="ReferenceAssemblyAttribute")) throw new InvalidDataException("Own implementations and public reference metadata required.");
var oldTypes=before.MainModule.GetTypes().ToDictionary(t=>t.FullName);
var newTypes=after.MainModule.GetTypes().ToDictionary(t=>t.FullName);
var differences=new List<string>();
var counts=new Dictionary<string,int>{{"types",0},{"methods",0},{"bodies",0},{"fields",0},{"properties",0},{"events",0}};
bool Equal(object? x,object? y)=>JsonSerializer.Serialize(x)==JsonSerializer.Serialize(y);
void Check(bool valid,string message){if(!valid)differences.Add(message);}
bool Owned(string name)=>new[]{Owner,Owner+"Collection",Owner+"State",Owner+"ChangedEventArgs"}.Any(prefix=>name==prefix || name.StartsWith(prefix+"/",StringComparison.Ordinal));
var unownedBefore=oldTypes.Where(p=>!Owned(p.Key)).ToArray();
Check(unownedBefore.Select(p=>p.Key).Order().SequenceEqual(newTypes.Keys.Where(k=>!Owned(k)).Order()),"unrelated type inventory");
foreach(var pair in unownedBefore)
{
 if(!newTypes.TryGetValue(pair.Key,out var current)){differences.Add(pair.Key+":missing");continue;}
 var old=pair.Value;counts["types"]++;
 Check(Equal(TypeShape(old),TypeShape(current)),pair.Key+":type");
 Check(Equal(old.Fields.Select(FieldShape),current.Fields.Select(FieldShape)),pair.Key+":fields");
 Check(Equal(old.Properties.Select(PropertyShape),current.Properties.Select(PropertyShape)),pair.Key+":properties");
 Check(Equal(old.Events.Select(EventShape),current.Events.Select(EventShape)),pair.Key+":events");
 Check(old.Methods.Count==current.Methods.Count,pair.Key+":methodcount");
 counts["fields"]+=old.Fields.Count;counts["properties"]+=old.Properties.Count;counts["events"]+=old.Events.Count;
 foreach(var method in old.Methods)
 {
  var match=current.Methods.SingleOrDefault(m=>m.FullName==method.FullName);
  Check(match is not null,method.FullName+":missing");if(match is null)continue;
  counts["methods"]++;Check(Equal(MethodShape(method),MethodShape(match)),method.FullName+":shape");
  if(method.HasBody){counts["bodies"]++;Check(match.HasBody && Equal(Body(method.Body),Body(match.Body)),method.FullName+":IL");}
 }
}
var owner=newTypes[Owner];var expected=reference.MainModule.GetType(Owner);
var names=new[]{"BeginInit","EndInit","FindName","RegisterName","UnregisterName"};
foreach(var name in names)
{
 var expectedMethod=expected.Methods.Single(m=>m.Name==name);var actualMethod=owner.Methods.Single(m=>m.Name==name);
 Check(SemanticMethod(expectedMethod)==SemanticMethod(actualMethod),name+":canonical shape except explicit nullable carriers");
}
var selected=names.Select(name=>new{ name, expected=MethodShape(expected.Methods.Single(m=>m.Name==name)),actual=MethodShape(owner.Methods.Single(m=>m.Name==name))}).ToArray();
var canonicalAttrs=expected.CustomAttributes.Where(a=>a.AttributeType.Name is "AmbientAttribute" or "LocalizabilityAttribute" or "UsableDuringInitializationAttribute").Select(a=>a.AttributeType.FullName+":"+Convert.ToHexStringLower(a.GetBlob())).ToArray();
var actualAttrs=owner.CustomAttributes.Where(a=>a.AttributeType.Name is "AmbientAttribute" or "LocalizabilityAttribute" or "UsableDuringInitializationAttribute").Select(a=>a.AttributeType.FullName+":"+Convert.ToHexStringLower(a.GetBlob())).ToArray();
Check(canonicalAttrs.Order().SequenceEqual(actualAttrs.Order()),"three semantic class attributes");
Check(!owner.IsSealed && !owner.IsAbstract && owner.IsPublic,"ResourceDictionary remains public/open/concrete");
Check(owner.Interfaces.Any(i=>i.InterfaceType.FullName=="System.ComponentModel.ISupportInitialize") && owner.Interfaces.Any(i=>i.InterfaceType.FullName=="System.Windows.Markup.INameScope"),"two canonical interfaces");
Check(oldTypes[Owner].Fields.Count==owner.Fields.Count,"RD field count");
Console.WriteLine(JsonSerializer.Serialize(new{passed=differences.Count==0,before=Hash(args[0]),after=Hash(args[1]),reference=Hash(args[2]),scope="Every unrelated PF type and member, including symbolic IL/offsets/locals/exception regions, is identical. Four owned RD types and their nested compiler types are explicitly excluded from that unrelated-body check; changed bodies/state/args remain source-reviewed. Microsoft reference declarations only; no Microsoft bodies read. Assembly attributes/PDB/MVID are outside projection.",counts,differences,selected,canonicalAttrs,actualAttrs,ownerBefore=TypeShape(oldTypes[Owner]),ownerAfter=TypeShape(owner),ownerFieldsBefore=oldTypes[Owner].Fields.Select(FieldShape),ownerFieldsAfter=owner.Fields.Select(FieldShape),ownedTypes=newTypes.Where(p=>Owned(p.Key)).Select(p=>new{p.Key,shape=TypeShape(p.Value),fields=p.Value.Fields.Select(FieldShape),methods=p.Value.Methods.Select(MethodShape)})},new JsonSerializerOptions{WriteIndented=true}));
return differences.Count==0?0:1;
}
static string SemanticMethod(MethodDefinition method)
{
 var node=System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(MethodShape(method)))!;
 void Strip(System.Text.Json.Nodes.JsonNode? current)
 {
  if(current is System.Text.Json.Nodes.JsonObject obj) foreach(var property in obj.ToArray())
  {
   if(property.Key=="Attrs" && property.Value is System.Text.Json.Nodes.JsonArray attributes)
   {
    foreach(var attribute in attributes.ToArray()) if(attribute!.GetValue<string>().StartsWith("System.Runtime.CompilerServices.Nullable",StringComparison.Ordinal)) attributes.Remove(attribute);
   }
   else Strip(property.Value);
  }
  else if(current is System.Text.Json.Nodes.JsonArray array) foreach(var item in array) Strip(item);
 }
 Strip(node);return node.ToJsonString();
}
static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
static string[] Attrs(IEnumerable<CustomAttribute> attrs) => attrs.Select(a => a.AttributeType.FullName + ":" + Convert.ToHexStringLower(a.GetBlob())).ToArray();
static object TypeShape(TypeDefinition t) => new { Name = Normalize(t.FullName), Flags = t.Attributes.ToString(), Base = t.BaseType?.FullName, Attrs = Attrs(t.CustomAttributes), Interfaces = t.Interfaces.Select(i => i.InterfaceType.FullName), Generics = t.GenericParameters.Select(Generic) };
static object Generic(GenericParameter p) => new { p.Name, Flags = p.Attributes.ToString(), Constraints = p.Constraints.Select(c => c.ConstraintType.FullName), Attrs = Attrs(p.CustomAttributes) };
static object FieldShape(FieldDefinition f) => new { Name = Normalize(f.FullName), Type = f.FieldType.FullName, Flags = f.Attributes.ToString(), f.HasConstant, Constant = f.HasConstant ? Convert.ToString(f.Constant, CultureInfo.InvariantCulture) : null, Initial = Convert.ToHexStringLower(f.InitialValue), Attrs = Attrs(f.CustomAttributes) };
static object PropertyShape(PropertyDefinition p) => new { p.Name, Type = p.PropertyType.FullName, Flags = p.Attributes.ToString(), Getter = p.GetMethod?.FullName, Setter = p.SetMethod?.FullName, Attrs = Attrs(p.CustomAttributes), Parameters = p.Parameters.Select(Parameter) };
static object EventShape(EventDefinition e) => new { e.Name, Type = e.EventType.FullName, Flags = e.Attributes.ToString(), Add = e.AddMethod?.FullName, Remove = e.RemoveMethod?.FullName, Attrs = Attrs(e.CustomAttributes) };
static object Parameter(ParameterDefinition p) => new { p.Name, p.Index, RowPresent = p.MetadataToken.RID != 0, Type = p.ParameterType.FullName, ValueType = p.ParameterType.IsValueType, Flags = p.Attributes.ToString(), p.HasConstant, Constant = p.HasConstant ? Convert.ToString(p.Constant, CultureInfo.InvariantCulture) : null, Attrs = Attrs(p.CustomAttributes) };
static object MethodShape(MethodDefinition m) => new { Name = Normalize(m.FullName), Flags = m.Attributes.ToString(), CallingConvention = m.CallingConvention.ToString(), m.HasThis, m.ExplicitThis, Impl = m.ImplAttributes.ToString(), Attrs = Attrs(m.CustomAttributes), Returns = m.ReturnType.FullName, ReturnValueType = m.ReturnType.IsValueType, ReturnFlags = m.MethodReturnType.Attributes.ToString(), ReturnRowPresent = m.MethodReturnType.MetadataToken.RID != 0, ReturnHasConstant = m.MethodReturnType.HasConstant, ReturnAttrs = Attrs(m.MethodReturnType.CustomAttributes), ReturnConstant = m.MethodReturnType.HasConstant ? Convert.ToString(m.MethodReturnType.Constant, CultureInfo.InvariantCulture) : null, Parameters = m.Parameters.Select(Parameter), Generics = m.GenericParameters.Select(Generic) };
static object Body(MethodBody b) => new { b.InitLocals, b.MaxStackSize, Locals = b.Variables.Select(v => new { v.Index, Type = Normalize(v.VariableType.FullName) }), Instructions = b.Instructions.Select(i => new { i.Offset, Op = i.OpCode.Code.ToString(), Operand = Symbol(i.Operand) }), Exceptions = b.ExceptionHandlers.Select(e => new { Type = e.HandlerType.ToString(), Catch = e.CatchType?.FullName, TryStart = e.TryStart?.Offset, TryEnd = e.TryEnd?.Offset, HandlerStart = e.HandlerStart?.Offset, HandlerEnd = e.HandlerEnd?.Offset, FilterStart = e.FilterStart?.Offset }) };
static string Normalize(string value) { foreach (var pair in CompilerSymbols.Pairs) value = value.Replace(pair.Key, pair.Value, StringComparison.Ordinal); return value; }
static string? Symbol(object? value) => value switch { null => null, Instruction i => "offset:" + i.Offset, Instruction[] a => "offsets:" + string.Join(',', a.Select(i => i.Offset)), VariableDefinition v => "local:" + v.Index + ":" + Normalize(v.VariableType.FullName), ParameterDefinition p => "parameter:" + p.Index + ":" + p.ParameterType.FullName, MemberReference m => Normalize(m.FullName), CallSite c => c.ToString(), _ => Convert.ToString(value, CultureInfo.InvariantCulture) };
static class CompilerSymbols
{
    internal static readonly KeyValuePair<string, string>[] Pairs = [];
}

}

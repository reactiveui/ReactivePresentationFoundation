using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Mono.Cecil;
using Mono.Cecil.Cil;

internal static class Program
{
private static readonly Dictionary<string,string[]> ChangedBodies = new()
{
 ["System.Windows.Data.BindingExpression"] = [".ctor","Refresh","TransferSourceChange"],
 ["System.Windows.Data.BindingValueObserver"] = [".ctor","Observe","PublishChange"],
 ["System.Windows.Data.BindingOperations"] = ["SetBinding"],
};
private static readonly HashSet<string> Owners = [..ChangedBodies.Keys];
private static int Main(string[] args)
{
if(args is ["--negative-receiver",var input,var output,var expectedHash])return MakeNegative(input,output,expectedHash);
if(args.Length!=3 || args.Take(2).Any(p=>p.Contains("microsoft.windowsdesktop.app.ref",StringComparison.Ordinal))) throw new ArgumentException("Supply two OWN implementation DLLs and a NEW output JSON.");
using var before=AssemblyDefinition.ReadAssembly(args[0]);
using var after=AssemblyDefinition.ReadAssembly(args[1]);
if(before.CustomAttributes.Any(a=>a.AttributeType.Name=="ReferenceAssemblyAttribute") || after.CustomAttributes.Any(a=>a.AttributeType.Name=="ReferenceAssemblyAttribute")) throw new InvalidDataException("No reference assemblies or Microsoft bodies accepted.");
var allowedTypes = new[] { "System.Windows.Data.BindingValueObserver/NonvisualSourceSubscription", "System.Windows.Data.BindingValueObserver/NonvisualSourceSubscription/QueuedSourceChange" };
var oldTypes=before.MainModule.GetTypes().ToDictionary(t=>Normalize(t.FullName));
var newTypes=after.MainModule.GetTypes().ToDictionary(t=>Normalize(t.FullName));
var differences=new List<string>();var expectedBodyChanges=new List<string>();var rawChanges=new List<object>();var added=new List<string>();
var counts=new Dictionary<string,int>{{"types",0},{"methods",0},{"bodies",0},{"fields",0},{"properties",0},{"events",0}};
bool Equal(object? x,object? y)=>JsonSerializer.Serialize(x)==JsonSerializer.Serialize(y);
void Check(bool valid,string message){if(!valid)differences.Add(message);}
Check(oldTypes.Keys.Order().SequenceEqual(newTypes.Keys.Except(allowedTypes).Order()),"complete type inventory");
foreach(var pair in oldTypes)
{
 if(!newTypes.TryGetValue(pair.Key,out var current)){differences.Add(pair.Key+":missing");continue;}
 var old=pair.Value;counts["types"]++;
 Check(Equal(TypeShape(old),TypeShape(current)),pair.Key+":type");
 foreach(var field in old.Fields)
 {
  counts["fields"]++;var match=current.Fields.SingleOrDefault(f=>f.Name==field.Name);
  var changed=match is null || !Equal(FieldShape(field),FieldShape(match));
  if(changed) rawChanges.Add(new{kind="field",before=FieldShape(field),after=match is null?null:FieldShape(match)});
  Check(!changed,field.FullName+":field");
 }
 foreach(var field in current.Fields.Where(f=>!old.Fields.Any(o=>o.Name==f.Name)))
 {
  added.Add(field.FullName);
  Check(pair.Key=="System.Windows.Data.BindingValueObserver" && field.Name=="_observeNonvisualSource" && field.FieldType.FullName=="System.Boolean" && field.IsPrivate && field.IsInitOnly && !field.IsStatic,field.FullName+":unexpected field");
 }
 foreach(var property in old.Properties)
 {
  counts["properties"]++;var match=current.Properties.SingleOrDefault(p=>p.FullName==property.FullName);
  Check(match is not null && Equal(PropertyShape(property),PropertyShape(match)),property.FullName+":property");
 }
 foreach(var property in current.Properties.Where(p=>!old.Properties.Any(o=>o.FullName==p.FullName)))
 {added.Add(property.FullName);Check(Owners.Contains(pair.Key) && !(property.GetMethod?.IsPublic??false) && !(property.SetMethod?.IsPublic??false),property.FullName+":unexpected public property");}
 counts["events"]+=old.Events.Count;
 Check(Equal(old.Events.Select(EventShape),current.Events.Select(EventShape)),pair.Key+":events");
 var matched=new HashSet<MethodDefinition>();
 foreach(var method in old.Methods)
 {
  var match=current.Methods.SingleOrDefault(m=>Normalize(m.FullName)==Normalize(method.FullName));
  var signatureChange=false;
  if(match is null && Owners.Contains(pair.Key))
  {
   var candidates=current.Methods.Where(m=>m.Name==method.Name && m.Name==".ctor" && m.Parameters.Count==method.Parameters.Count+1 && (pair.Key is "System.Windows.Data.BindingExpression" or "System.Windows.Data.BindingValueObserver")).ToArray();
   if(candidates.Length==1){match=candidates[0];signatureChange=true;rawChanges.Add(new{kind="signature",before=MethodShape(method),after=MethodShape(match)});}
  }
  Check(match is not null,method.FullName+":missing");if(match is null)continue;matched.Add(match);counts["methods"]++;
  Check(!signatureChange ? Equal(MethodShape(method),MethodShape(match)) : ExpectedSignatureChange(method,match),method.FullName+":shape");
  if(!method.HasBody)continue;counts["bodies"]++;
  var same=match.HasBody && Equal(Body(method.Body),Body(match.Body));
  if(!same)
  {
   rawChanges.Add(new{kind="body",before=method.FullName,after=match.FullName});
   if(ChangedBodies.TryGetValue(pair.Key,out var names) && names.Contains(method.Name))expectedBodyChanges.Add(method.FullName);else differences.Add(method.FullName+":IL");
  }
 }
 foreach(var method in current.Methods.Where(m=>!matched.Contains(m)))
 {added.Add(method.FullName);Check(Owners.Contains(pair.Key) && !method.IsPublic && !method.IsFamily && !method.IsFamilyOrAssembly,method.FullName+":unexpected method");}
}
if(newTypes.ContainsKey("System.Windows.DependencyObject"))Check(!newTypes["System.Windows.DependencyObject"].Fields.ExceptBy(oldTypes["System.Windows.DependencyObject"].Fields.Select(f=>f.Name),f=>f.Name).Any(),"no DependencyObject fields");
if(File.Exists(args[2]))throw new IOException("Output must be new.");
var queued=newTypes[allowedTypes[1]];
Check(queued.Fields.Count==1 && queued.Fields[0].Name=="_receiver" && queued.Fields[0].FieldType.FullName=="System.WeakReference`1<System.Windows.Data.BindingValueObserver/NonvisualSourceSubscription>" && queued.Fields[0].IsPrivate && queued.Fields[0].IsInitOnly && !queued.Fields[0].IsStatic,"queued thunk has exactly one private readonly weak receiver field");
var unexpectedBodies=differences.Where(d=>d.EndsWith(":IL",StringComparison.Ordinal)||d.EndsWith(":missing",StringComparison.Ordinal)||d=="complete type inventory").ToArray();
File.WriteAllText(args[2],JsonSerializer.Serialize(new{passed=differences.Count==0,bodyContinuityPassed=unexpectedBodies.Length==0,unexpectedBodies,before=Hash(args[0]),after=Hash(args[1]),scope="All existing own type/member/field/property/event raw metadata and symbolic IL including offsets, locals and exception regions. Only the exact source-owned seven method/constructor bodies may differ; two internal constructors append the recorded mode/bool only. ONE private readonly observer bool and two reviewed relay types are admitted. Exact existing observer closure37_0-to38_0 full-family pairing only, proven independently from raw snapshots; no nullable attribute stripping or broad ordinal erasure. Assembly attrs/PDB/MVID outside projection; no Microsoft implementation bodies.",counts,differences,expectedBodyChanges,rawChanges,added,addedTypes=newTypes.Keys.Except(oldTypes.Keys).ToArray(),missingTypes=oldTypes.Keys.Except(newTypes.Keys).ToArray(),newTypeDetails=allowedTypes.Select(name=>TypeDump(newTypes[name])),ownedBefore=oldTypes.Values.Where(t=>Owners.Contains(t.FullName) || t.FullName.StartsWith("System.Windows.Data.BindingValueObserver/<>c__DisplayClass",StringComparison.Ordinal)).Select(TypeDump),ownedAfter=newTypes.Values.Where(t=>Owners.Contains(t.FullName) || t.FullName.StartsWith("System.Windows.Data.BindingValueObserver/<>c__DisplayClass",StringComparison.Ordinal)).Select(TypeDump)},new JsonSerializerOptions{WriteIndented=true})+"\n");
return differences.Count==0?0:1;
}
static int MakeNegative(string input,string output,string expectedHash)
{
 if(File.Exists(output) || File.Exists(output+".mutation.json") || input.Contains("microsoft.windowsdesktop.app.ref",StringComparison.Ordinal) || Hash(input)!=expectedHash)throw new InvalidDataException("Require exact guarded own candidate and NEW copy paths.");
 using var own=AssemblyDefinition.ReadAssembly(input);
 if(own.CustomAttributes.Any(a=>a.AttributeType.Name=="ReferenceAssemblyAttribute"))throw new InvalidDataException("No public-reference body reads or mutation.");
 var queued=own.MainModule.GetTypes().Single(t=>t.FullName=="System.Windows.Data.BindingValueObserver/NonvisualSourceSubscription/QueuedSourceChange");
 var field=queued.Fields.Single(f=>f.Name=="_receiver" && f.IsInitOnly && f.IsPrivate && !f.IsStatic);
 var oldShape=JsonSerializer.Serialize(TypeDump(queued));
 var beforeBodies=JsonSerializer.Serialize(own.MainModule.GetTypes().SelectMany(t=>t.Methods).Where(m=>m.HasBody).Select(m=>new{m.FullName,body=Body(m.Body)}));
 var original=File.ReadAllBytes(input);
 var image=(byte[])original.Clone();
 using(var stream=File.OpenRead(input))
 using(var pe=new System.Reflection.PortableExecutable.PEReader(stream))
 {
  var metadata=System.Reflection.Metadata.PEReaderExtensions.GetMetadataReader(pe);
  var fieldTable=System.Reflection.Metadata.Ecma335.MetadataReaderExtensions.GetTableMetadataOffset(metadata,System.Reflection.Metadata.Ecma335.TableIndex.Field);
  var rowSize=System.Reflection.Metadata.Ecma335.MetadataReaderExtensions.GetTableRowSize(metadata,System.Reflection.Metadata.Ecma335.TableIndex.Field);
  var offset=checked(pe.PEHeaders.MetadataStartOffset+fieldTable+((int)field.MetadataToken.RID-1)*rowSize);
  var flags=System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(image.AsSpan(offset,2));
  if(flags!=(ushort)field.Attributes)throw new InvalidDataException("The exact own Field row must match Cecil before a copy is written.");
  System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(image.AsSpan(offset,2),(ushort)(flags & ~(ushort)Mono.Cecil.FieldAttributes.InitOnly));
 }
 using(var destination=new FileStream(output,FileMode.CreateNew,FileAccess.Write))destination.Write(image);
 using var copy=AssemblyDefinition.ReadAssembly(output);
 var afterBodies=JsonSerializer.Serialize(copy.MainModule.GetTypes().SelectMany(t=>t.Methods).Where(m=>m.HasBody).Select(m=>new{m.FullName,body=Body(m.Body)}));
 var changed=copy.MainModule.GetTypes().Single(t=>t.FullName==queued.FullName).Fields.Single(f=>f.Name=="_receiver");
 var byteDifferences=Enumerable.Range(0,image.Length).Count(index=>image[index]!=original[index]);
 var passed=byteDifferences==1 && beforeBodies==afterBodies && !changed.IsInitOnly && changed.IsPrivate && !changed.IsStatic && Hash(input)==expectedHash;
 File.WriteAllText(output+".mutation.json",JsonSerializer.Serialize(new{passed,input,inputHash=Hash(input),output,outputHash=Hash(output),field=field.FullName,beforeInitOnly=true,afterInitOnly=changed.IsInitOnly,byteDifferences,allBodiesEqual=beforeBodies==afterBodies,bodyCount=copy.MainModule.GetTypes().SelectMany(t=>t.Methods).Count(m=>m.HasBody),beforeBodyHash=Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(beforeBodies))),afterBodyHash=Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(afterBodies))),beforeQueuedType=JsonSerializer.Deserialize<JsonElement>(oldShape),afterQueuedType=TypeDump(changed.DeclaringType)},new JsonSerializerOptions{WriteIndented=true})+"\n");
 return passed?0:1;
}
static bool ExpectedSignatureChange(MethodDefinition before,MethodDefinition after)
{
 if(before.IsPublic || before.IsFamily || before.IsFamilyOrAssembly || after.IsPublic || after.IsFamily || after.IsFamilyOrAssembly || before.Name!=".ctor" || after.Parameters.Count!=before.Parameters.Count+1)return false;
 var owner=before.DeclaringType.FullName;
 var last=after.Parameters[^1];
 if(owner=="System.Windows.Data.BindingExpression") { if(last.Name!="mode" || last.ParameterType.FullName!="System.Windows.Data.BindingMode")return false; }
 else if(owner=="System.Windows.Data.BindingValueObserver") { if(last.Name!="observeSource" || last.ParameterType.FullName!="System.Boolean")return false; }
 else return false;
 var changed=System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(MethodShape(before)))!.AsObject();
 var expected=System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(MethodShape(after)))!.AsObject();
 changed["Name"]=expected["Name"]!.DeepClone();
 changed["Parameters"]!.AsArray().Add(expected["Parameters"]![after.Parameters.Count-1]!.DeepClone());
 return changed.ToJsonString()==expected.ToJsonString();
}
static object TypeDump(TypeDefinition t) => new { shape=TypeShape(t),fields=t.Fields.Select(FieldShape),properties=t.Properties.Select(PropertyShape),methods=t.Methods.Select(m=>new { shape=MethodShape(m),body=m.HasBody?Body(m.Body):null,overrides=m.Overrides.Select(o=>o.FullName) }) };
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
static string Normalize(string value) => value.Replace("System.Windows.Data.BindingValueObserver/<>c__DisplayClass37_0", "System.Windows.Data.BindingValueObserver/<>c__DisplayClass38_0", StringComparison.Ordinal);
static string? Symbol(object? value) => value switch { null => null, Instruction i => "offset:" + i.Offset, Instruction[] a => "offsets:" + string.Join(',', a.Select(i => i.Offset)), VariableDefinition v => "local:" + v.Index + ":" + Normalize(v.VariableType.FullName), ParameterDefinition p => "parameter:" + p.Index + ":" + p.ParameterType.FullName, MemberReference m => Normalize(m.FullName), CallSite c => c.ToString(), _ => Convert.ToString(value, CultureInfo.InvariantCulture) };
}

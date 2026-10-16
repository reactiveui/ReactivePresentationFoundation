using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Mono.Cecil;
using Mono.Cecil.Cil;

internal static class Program
{
private static readonly Dictionary<string,string[]> ChangedBodies = new()
{
 ["System.Windows.DependencyObject"] = ["HasLocalExpression","InvalidateExpressionValueRequest","CanPublishValue","ValidateExpressionValue","SetLocalValue","ClearLocalValue","ResolveValue","TryGetTemplateHigherValue","CommitExpressionBase","PublishEqualEffectiveValue","CommitAndNotifyEffectiveValue","FinishExpressionPublication","UpdateEffectiveValue"],
 ["System.Windows.Data.BindingExpressionBase"] = [".ctor"],
 ["System.Windows.Data.BindingBase"] = ["ResolveTargetValue","GetFallbackValue"],
 ["System.Windows.Data.BindingExpression"] = ["Refresh","UpdateSource","Dispose","InitializeTargetObservers","TryAcquireTargetSubscription","TransferTargetValue","TransferCurrentTargetValue","PublishTargetValue"],
 ["System.Windows.Data.BindingValueObserver"] = [".ctor","DisposeCore","Observe","ResolveSource","RefreshNameScopes","ResolveRelativeSource","CaptureRelativeSourceRevision"],
 ["System.Windows.Data.BindingOperations"] = ["SetBinding","GetBindingExpression","ClearBinding","GetTarget"],
};
private static readonly HashSet<string> Owners = [..ChangedBodies.Keys,"System.Windows.Expression"];
private static int Main(string[] args)
{
if(args.Length!=3 || args.Take(2).Any(p=>p.Contains("microsoft.windowsdesktop.app.ref",StringComparison.Ordinal))) throw new ArgumentException("Supply two OWN implementation DLLs and a NEW output JSON.");
using var before=AssemblyDefinition.ReadAssembly(args[0]);
using var after=AssemblyDefinition.ReadAssembly(args[1]);
if(before.CustomAttributes.Any(a=>a.AttributeType.Name=="ReferenceAssemblyAttribute") || after.CustomAttributes.Any(a=>a.AttributeType.Name=="ReferenceAssemblyAttribute")) throw new InvalidDataException("No reference assemblies or Microsoft bodies accepted.");
var oldTypes=before.MainModule.GetTypes().ToDictionary(t=>Normalize(t.FullName));
var newTypes=after.MainModule.GetTypes().ToDictionary(t=>Normalize(t.FullName));
var differences=new List<string>();var expectedBodyChanges=new List<string>();var rawChanges=new List<object>();var added=new List<string>();
var counts=new Dictionary<string,int>{{"types",0},{"methods",0},{"bodies",0},{"fields",0},{"properties",0},{"events",0}};
bool Equal(object? x,object? y)=>JsonSerializer.Serialize(x)==JsonSerializer.Serialize(y);
void Check(bool valid,string message){if(!valid)differences.Add(message);}
Check(oldTypes.Keys.Order().SequenceEqual(newTypes.Keys.Order()),"complete type inventory");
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
  Check(!changed || (pair.Key=="System.Windows.Data.BindingValueObserver" && field.Name=="_target" && match is not null && field.FieldType.FullName=="System.Windows.FrameworkElement" && match.FieldType.FullName=="System.Windows.DependencyObject" && field.Attributes==match.Attributes && Equal(Attrs(field.CustomAttributes),Attrs(match.CustomAttributes))),field.FullName+":field");
 }
 foreach(var field in current.Fields.Where(f=>!old.Fields.Any(o=>o.Name==f.Name)))
 {
  added.Add(field.FullName);
  Check(pair.Key=="System.Windows.Data.BindingExpression" && (field.Name=="_localBaseValue" && field.FieldType.FullName=="System.Object" || field.Name=="_hasAcceptedLocalBase" && field.FieldType.FullName=="System.Boolean") && field.IsPrivate && !field.IsStatic,field.FullName+":unexpected field");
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
   var candidates=current.Methods.Where(m=>m.Name==method.Name && (m.Parameters.Count==method.Parameters.Count || pair.Key=="System.Windows.DependencyObject" && m.Name=="CommitExpressionBase")).ToArray();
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
var unexpectedBodies=differences.Where(d=>d.EndsWith(":IL",StringComparison.Ordinal)||d.EndsWith(":missing",StringComparison.Ordinal)||d=="complete type inventory").ToArray();
File.WriteAllText(args[2],JsonSerializer.Serialize(new{passed=differences.Count==0,bodyContinuityPassed=unexpectedBodies.Length==0,unexpectedBodies,before=Hash(args[0]),after=Hash(args[1]),scope="All pre-existing own type/member/field/property/event metadata and symbolic IL including offsets/locals/exception regions. Explicit existing source-owned method-body allowlist; intentional internal/private signature deltas and observer target-field type delta recorded raw. Exact approved observer33_0-to37_0 family and BindingExpressionBase constructor callee pairs only; raw compiler carriers remain differences, qualified separately. No Microsoft bodies; assembly attrs/PDB/MVID outside projection. New members limited to admitted owners; source guards and peer bind exact new declarations. bodyContinuityPassed does not assert raw metadata equivalence.",counts,differences,expectedBodyChanges,rawChanges,added,addedTypes=newTypes.Keys.Except(oldTypes.Keys).ToArray(),missingTypes=oldTypes.Keys.Except(newTypes.Keys).ToArray(),ownedBefore=oldTypes.Values.Where(t=>Owners.Contains(t.FullName) || t.FullName.StartsWith("System.Windows.Data.BindingValueObserver/<>c__DisplayClass",StringComparison.Ordinal)).Select(TypeDump),ownedAfter=newTypes.Values.Where(t=>Owners.Contains(t.FullName) || t.FullName.StartsWith("System.Windows.Data.BindingValueObserver/<>c__DisplayClass",StringComparison.Ordinal)).Select(TypeDump)},new JsonSerializerOptions{WriteIndented=true})+"\n");
return unexpectedBodies.Length==0?0:1;
}
static bool ExpectedSignatureChange(MethodDefinition before,MethodDefinition after)
{
 if(before.IsPublic || before.IsFamily || before.IsFamilyOrAssembly || after.IsPublic || after.IsFamily || after.IsFamilyOrAssembly)return false;
 var key=before.DeclaringType.FullName+"::"+before.Name;
 var changed=System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(MethodShape(before)))!.AsObject();
 var expected=System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(MethodShape(after)))!.AsObject();
 changed["Name"]=expected["Name"]!.DeepClone();
 var parameters=changed["Parameters"]!.AsArray();
 if(key=="System.Windows.DependencyObject::CommitExpressionBase")
 {
  if(after.Parameters.Count!=before.Parameters.Count+1 || after.Parameters[2].Name!="expression" || after.Parameters[2].ParameterType.FullName!="System.Windows.Expression")return false;
  for(var i=2;i<parameters.Count;i++)parameters[i]!["Index"]=i+1;
  parameters.Insert(2,expected["Parameters"]![2]!.DeepClone());
 }
 else if(key=="System.Windows.Data.BindingOperations::GetTarget")
 {
  if(before.ReturnType.FullName!="System.Windows.FrameworkElement" || after.ReturnType.FullName!="System.Windows.DependencyObject")return false;
  changed["Returns"]="System.Windows.DependencyObject";
 }
 else
 {
  var position=key switch{"System.Windows.Data.BindingExpressionBase::.ctor"=>0,"System.Windows.Data.BindingBase::ResolveTargetValue"=>4,"System.Windows.Data.BindingBase::GetFallbackValue"=>1,_=>-1};
  if(position<0 || before.Parameters.Count!=after.Parameters.Count || before.Parameters[position].ParameterType.FullName!="System.Windows.FrameworkElement" || after.Parameters[position].ParameterType.FullName!="System.Windows.DependencyObject")return false;
  parameters[position]!["Type"]="System.Windows.DependencyObject";
 }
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
static string Normalize(string value) => value.Replace("System.Windows.FrameworkElement System.Windows.Data.BindingValueObserver::_target", "System.Windows.DependencyObject System.Windows.Data.BindingValueObserver::_target", StringComparison.Ordinal)
 .Replace("System.Windows.Data.BindingValueObserver/<>c__DisplayClass33_0", "System.Windows.Data.BindingValueObserver/<>c__DisplayClass37_0", StringComparison.Ordinal)
 .Replace("System.Void System.Windows.Data.BindingExpressionBase::.ctor(System.Windows.FrameworkElement,System.Windows.DependencyProperty,System.Windows.Data.BindingBase)", "System.Void System.Windows.Data.BindingExpressionBase::.ctor(System.Windows.DependencyObject,System.Windows.DependencyProperty,System.Windows.Data.BindingBase)", StringComparison.Ordinal);
static string? Symbol(object? value) => value switch { null => null, Instruction i => "offset:" + i.Offset, Instruction[] a => "offsets:" + string.Join(',', a.Select(i => i.Offset)), VariableDefinition v => "local:" + v.Index + ":" + Normalize(v.VariableType.FullName), ParameterDefinition p => "parameter:" + p.Index + ":" + p.ParameterType.FullName, MemberReference m => Normalize(m.FullName), CallSite c => c.ToString(), _ => Convert.ToString(value, CultureInfo.InvariantCulture) };
}

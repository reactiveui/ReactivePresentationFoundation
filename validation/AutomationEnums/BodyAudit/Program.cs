using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static AuditShapes;
if(args is not [var beforePath,var afterPath]) throw new ArgumentException("Supply two own PresentationCore implementations.");
using var before=AssemblyDefinition.ReadAssembly(beforePath);
using var after=AssemblyDefinition.ReadAssembly(afterPath);
if(before.Name.Name!="PresentationCore" || before.Name.FullName!=after.Name.FullName || new[]{before,after}.Any(a=>a.CustomAttributes.Any(c=>c.AttributeType.Name=="ReferenceAssemblyAttribute"))) throw new InvalidDataException("Own same-identity implementations required; no reference bodies read.");
var oldTypes=before.MainModule.GetTypes().ToDictionary(t=>t.FullName);
var newTypes=after.MainModule.GetTypes().ToDictionary(t=>t.FullName);
var expectedAdded=new[]{"System.Windows.Automation.AutomationHeadingLevel","System.Windows.Automation.AutomationLiveSetting","System.Windows.Automation.Peers.AutomationControlType","System.Windows.Automation.Peers.AutomationEvents","System.Windows.Automation.Peers.AutomationOrientation","System.Windows.Automation.Peers.PatternInterface"};
var allowedChanges=Array.Empty<string>();
var bodyChanges=new List<object>();
var changedNames=new List<string>();
var failures=new List<string>();
var counts=new Dictionary<string,int>{{"types",0},{"methods",0},{"bodies",0},{"fields",0},{"properties",0},{"events",0}};
bool Equal(object? x,object? y)=>JsonSerializer.Serialize(x)==JsonSerializer.Serialize(y);
void Check(bool value,string message){if(!value)failures.Add(message);}
var assemblyReferencesBefore=before.MainModule.AssemblyReferences.Select(AssemblyReference).ToArray();
var assemblyReferencesAfter=after.MainModule.AssemblyReferences.Select(AssemblyReference).ToArray();
var moduleReferencesBefore=before.MainModule.ModuleReferences.Select(m=>m.Name).ToArray();
var moduleReferencesAfter=after.MainModule.ModuleReferences.Select(m=>m.Name).ToArray();
Check(Equal(assemblyReferencesBefore,assemblyReferencesAfter),"Exact ordered assembly references unchanged");
Check(Equal(moduleReferencesBefore,moduleReferencesAfter),"Exact ordered module references unchanged");
Check(newTypes.Keys.Except(oldTypes.Keys).Order().SequenceEqual(expectedAdded.Order()),"Exactly the six new canonical automation enum types");
Check(!oldTypes.Keys.Except(newTypes.Keys).Any(),"No removed old types");
foreach(var (name,old) in oldTypes)
{
 if(!newTypes.TryGetValue(name,out var current)){failures.Add(name+":missing");continue;}
 counts["types"]++;counts["fields"]+=old.Fields.Count;counts["properties"]+=old.Properties.Count;counts["events"]+=old.Events.Count;
 Check(Equal(TypeShape(old),TypeShape(current)),name+":type");
 Check(Equal(old.Fields.Select(FieldShape),current.Fields.Select(FieldShape)),name+":fields");
 Check(Equal(old.Properties.Select(PropertyShape),current.Properties.Select(PropertyShape)),name+":properties");
 Check(Equal(old.Events.Select(EventShape),current.Events.Select(EventShape)),name+":events");
 Check(old.Methods.Count==current.Methods.Count,name+":method-count");
 foreach(var method in old.Methods)
 {
  var target=current.Methods.SingleOrDefault(m=>m.FullName==method.FullName);
  Check(target is not null,method.FullName+":missing");if(target is null)continue;
  counts["methods"]++;Check(Equal(MethodShape(method),MethodShape(target)),method.FullName+":metadata");
  if(method.HasBody)counts["bodies"]++;
  var unchanged=method.HasBody==target.HasBody && (!method.HasBody || Equal(Body(method.Body),Body(target.Body)));
  if(!unchanged)
  {
   changedNames.Add(method.FullName);
   bodyChanges.Add(new{method=method.FullName,before=method.HasBody?Body(method.Body):null,after=target.HasBody?Body(target.Body):null});
  }
  Check(unchanged || allowedChanges.Contains(method.FullName),method.FullName+":symbolic-IL");
 }
}
Check(changedNames.Order().SequenceEqual(allowedChanges.Order()),"No existing symbolic bodies changed");
Console.WriteLine(JsonSerializer.Serialize(new{passed=failures.Count==0,failures,counts,before=Hash(beforePath),after=Hash(afterPath),assemblyReferencesBefore,assemblyReferencesAfter,moduleReferencesBefore,moduleReferencesAfter,bodyChanges,added=expectedAdded.Where(newTypes.ContainsKey).Select(n=>new{type=TypeShape(newTypes[n]),fields=newTypes[n].Fields.Select(FieldShape),methods=newTypes[n].Methods.Select(MethodShape)}),qualification="Every old own PC type/member/field metadata projection compared without mappings or attribute exclusions. Exact ordered assembly/module references and recursively scope-qualified types/member signatures are retained, including generic arguments/parameters, modifiers, arrays, byref/pointer/pinned/sentinel/function-pointer types. Custom attribute identities/constructors and raw argument blobs retain scope; old locals/EH/decoded symbolic instructions are compared. Floating-point operands/constants retain their exact bits. Only six canonical enums are added; no old type is waived. New enum metadata is separately compared against public reference declarations. This is the explicit metadata/body projection shown by the tool, not a claim about every CLI table. Assembly-level build transport, PE tokens/offset layout, MVID/PDB are not raw-byte equality. No Microsoft implementation/reference bodies read."},new JsonSerializerOptions{WriteIndented=true}));
return failures.Count==0?0:1;
internal static class AuditShapes
{
    internal static string Hash(string p)=>Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(p)));
    internal static string[] Attrs(IEnumerable<CustomAttribute> xs)=>xs.Select(a=>TypeSignature(a.AttributeType)+":ctor="+MethodSignature(a.Constructor)+":blob="+Convert.ToHexStringLower(a.GetBlob())).ToArray();
    internal static object AssemblyReference(AssemblyNameReference a)=>new{a.FullName,flags=a.Attributes.ToString(),hashAlgorithm=a.HashAlgorithm.ToString(),hash=a.Hash is null?null:Convert.ToHexStringLower(a.Hash),publicKey=Convert.ToHexStringLower(a.PublicKey),publicKeyToken=Convert.ToHexStringLower(a.PublicKeyToken)};
    internal static object TypeShape(TypeDefinition t)=>new{t.FullName,scope=Scope(t.Scope),flags=t.Attributes.ToString(),t.ClassSize,t.PackingSize,baseType=t.BaseType is null?null:TypeSignature(t.BaseType),attributes=Attrs(t.CustomAttributes),interfaces=t.Interfaces.Select(i=>new{type=TypeSignature(i.InterfaceType),attributes=Attrs(i.CustomAttributes)}),generics=t.GenericParameters.Select(Generic)};
    internal static object Generic(GenericParameter p)=>new{p.Name,p.Position,kind=p.Type.ToString(),flags=p.Attributes.ToString(),constraints=p.Constraints.Select(c=>new{type=TypeSignature(c.ConstraintType),attributes=Attrs(c.CustomAttributes)}),attributes=Attrs(p.CustomAttributes)};
    internal static object FieldShape(FieldDefinition f)=>new{f.FullName,signature=FieldSignature(f),flags=f.Attributes.ToString(),type=TypeSignature(f.FieldType),f.Offset,f.HasConstant,constant=f.HasConstant?Constant(f.Constant):null,initial=Convert.ToHexStringLower(f.InitialValue),attributes=Attrs(f.CustomAttributes)};
    internal static object Parameter(ParameterDefinition p)=>new{p.Name,p.Index,rowPresent=p.MetadataToken.RID!=0,type=TypeSignature(p.ParameterType),flags=p.Attributes.ToString(),p.HasConstant,constant=p.HasConstant?Constant(p.Constant):null,attributes=Attrs(p.CustomAttributes)};
    internal static object MethodShape(MethodDefinition m)=>new{m.FullName,signature=MethodSignature(m),flags=m.Attributes.ToString(),impl=m.ImplAttributes.ToString(),callingConvention=m.CallingConvention.ToString(),m.HasThis,m.ExplicitThis,attributes=Attrs(m.CustomAttributes),overrides=m.Overrides.Select(o=>MethodSignature(o)),returns=TypeSignature(m.ReturnType),returnFlags=m.MethodReturnType.Attributes.ToString(),returnAttributes=Attrs(m.MethodReturnType.CustomAttributes),returnRow=m.MethodReturnType.MetadataToken.RID!=0,m.MethodReturnType.HasConstant,returnConstant=m.MethodReturnType.HasConstant?Constant(m.MethodReturnType.Constant):null,parameters=m.Parameters.Select(Parameter),generics=m.GenericParameters.Select(Generic)};
    internal static object PropertyShape(PropertyDefinition p)=>new{p.Name,flags=p.Attributes.ToString(),type=TypeSignature(p.PropertyType),getter=p.GetMethod is null?null:MethodSignature(p.GetMethod),setter=p.SetMethod is null?null:MethodSignature(p.SetMethod),attributes=Attrs(p.CustomAttributes),parameters=p.Parameters.Select(Parameter)};
    internal static object EventShape(EventDefinition e)=>new{e.Name,flags=e.Attributes.ToString(),type=TypeSignature(e.EventType),add=e.AddMethod is null?null:MethodSignature(e.AddMethod),remove=e.RemoveMethod is null?null:MethodSignature(e.RemoveMethod),attributes=Attrs(e.CustomAttributes)};
    internal static object Body(MethodBody b)=>new{b.InitLocals,b.MaxStackSize,locals=b.Variables.Select(v=>new{v.Index,type=TypeSignature(v.VariableType)}),instructions=b.Instructions.Select(i=>new{i.Offset,op=i.OpCode.Code.ToString(),operand=Symbol(i.Operand)}),exceptions=b.ExceptionHandlers.Select(e=>new{type=e.HandlerType.ToString(),catchType=e.CatchType is null?null:TypeSignature(e.CatchType),tryStart=e.TryStart?.Offset,tryEnd=e.TryEnd?.Offset,handlerStart=e.HandlerStart?.Offset,handlerEnd=e.HandlerEnd?.Offset,filterStart=e.FilterStart?.Offset})};
    internal static string Scope(IMetadataScope? scope)=>scope switch
{
 AssemblyNameReference a=>"assembly:"+JsonSerializer.Serialize(AssemblyReference(a)),
 ModuleDefinition m=>"module:"+JsonSerializer.Serialize(new{assembly=m.Assembly?.Name.FullName,m.Name}),
 ModuleReference m=>"module-reference:"+m.Name,
 null=>"no-scope",
 _=>throw new InvalidDataException("Unhandled metadata scope "+scope.GetType().FullName),
};
    internal static string TypeSignature(TypeReference t,bool parameterOwners=true)=>t switch
{
 GenericParameter p=>"generic-parameter:"+p.Type+":"+p.Position+(parameterOwners?":owner="+GenericOwner(p.Owner):string.Empty),
 GenericInstanceType g=>"generic-instance:"+JsonSerializer.Serialize(new{element=TypeSignature(g.ElementType,parameterOwners),arguments=g.GenericArguments.Select(a=>TypeSignature(a,parameterOwners))}),
 ArrayType a=>"array:"+JsonSerializer.Serialize(new{element=TypeSignature(a.ElementType,parameterOwners),a.Rank,a.IsVector,dimensions=a.Dimensions.Select(d=>new{d.LowerBound,d.UpperBound})}),
 ByReferenceType b=>"byref:"+TypeSignature(b.ElementType,parameterOwners),
 PointerType p=>"pointer:"+TypeSignature(p.ElementType,parameterOwners),
 PinnedType p=>"pinned:"+TypeSignature(p.ElementType,parameterOwners),
 SentinelType s=>"sentinel:"+TypeSignature(s.ElementType,parameterOwners),
 RequiredModifierType m=>"required-modifier:"+JsonSerializer.Serialize(new{modifier=TypeSignature(m.ModifierType,parameterOwners),element=TypeSignature(m.ElementType,parameterOwners)}),
 OptionalModifierType m=>"optional-modifier:"+JsonSerializer.Serialize(new{modifier=TypeSignature(m.ModifierType,parameterOwners),element=TypeSignature(m.ElementType,parameterOwners)}),
 FunctionPointerType f=>"function-pointer:"+JsonSerializer.Serialize(new{callingConvention=f.CallingConvention.ToString(),f.HasThis,f.ExplicitThis,returns=TypeSignature(f.ReturnType,parameterOwners),parameters=f.Parameters.Select(p=>TypeSignature(p.ParameterType,parameterOwners))}),
 TypeSpecification=>throw new InvalidDataException("Unhandled type specification "+t.GetType().FullName),
 _=>"named-type:"+JsonSerializer.Serialize(new{t.FullName,t.IsValueType,scope=Scope(t.Scope),declaringType=t.DeclaringType is null?null:TypeSignature(t.DeclaringType,parameterOwners)}),
};
    internal static string GenericOwner(IGenericParameterProvider owner)=>owner switch
{
 MethodReference m=>MethodSignature(m,false),
 TypeReference t=>TypeSignature(t,false),
 _=>throw new InvalidDataException("Unhandled generic parameter owner "+owner.GetType().FullName),
};
    internal static string MethodSignature(MethodReference m,bool parameterOwners=true)=>m is GenericInstanceMethod g
 ?"generic-method-instance:"+JsonSerializer.Serialize(new{element=MethodSignature(g.ElementMethod,parameterOwners),arguments=g.GenericArguments.Select(a=>TypeSignature(a,parameterOwners))})
 :"method:"+JsonSerializer.Serialize(new{declaringType=TypeSignature(m.DeclaringType,parameterOwners),m.Name,callingConvention=m.CallingConvention.ToString(),m.HasThis,m.ExplicitThis,genericArity=m.GenericParameters.Count,returns=TypeSignature(m.ReturnType,parameterOwners),parameters=m.Parameters.Select(p=>TypeSignature(p.ParameterType,parameterOwners))});
    internal static string FieldSignature(FieldReference f)=>"field:"+JsonSerializer.Serialize(new{declaringType=TypeSignature(f.DeclaringType),f.Name,type=TypeSignature(f.FieldType)});
    internal static string CallSiteSignature(CallSite c)=>"call-site:"+JsonSerializer.Serialize(new{callingConvention=c.CallingConvention.ToString(),c.HasThis,c.ExplicitThis,returns=TypeSignature(c.ReturnType),parameters=c.Parameters.Select(p=>TypeSignature(p.ParameterType))});
    internal static string? Constant(object? value)=>value switch
{
 null=>null,
 float f=>"float32-bits:"+BitConverter.SingleToUInt32Bits(f).ToString("X8",CultureInfo.InvariantCulture),
 double d=>"float64-bits:"+BitConverter.DoubleToUInt64Bits(d).ToString("X16",CultureInfo.InvariantCulture),
 string s=>"string:"+JsonSerializer.Serialize(s),
 char c=>"char:"+((int)c).ToString(CultureInfo.InvariantCulture),
 bool b=>"bool:"+b,
 IConvertible v=>v.GetType().FullName+":"+v.ToString(CultureInfo.InvariantCulture),
 _=>throw new InvalidDataException("Unhandled scalar "+value.GetType().FullName),
};
    internal static string? Symbol(object? value)=>value switch
{
 null=>null,
 Instruction i=>"offset:"+i.Offset,
 Instruction[] a=>"offsets:"+string.Join(',',a.Select(i=>i.Offset)),
 VariableDefinition v=>"local:"+v.Index+":"+TypeSignature(v.VariableType),
 ParameterDefinition p=>"parameter:"+p.Index+":"+TypeSignature(p.ParameterType),
 TypeReference t=>TypeSignature(t),
 FieldReference f=>FieldSignature(f),
 MethodReference m=>MethodSignature(m),
 MemberReference m=>throw new InvalidDataException("Unhandled member operand "+m.GetType().FullName),
 CallSite c=>CallSiteSignature(c),
 _=>Constant(value),
};
}

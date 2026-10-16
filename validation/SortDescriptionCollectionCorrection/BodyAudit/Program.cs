using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Mono.Cecil;
using Mono.Cecil.Cil;
if(args is not [var beforePath,var afterPath]) throw new ArgumentException("Supply two own RPF.WindowsBase implementations.");
using var before=AssemblyDefinition.ReadAssembly(beforePath);
using var after=AssemblyDefinition.ReadAssembly(afterPath);
if(before.Name.Name!="RPF.WindowsBase" || before.Name.FullName!=after.Name.FullName || new[]{before,after}.Any(a=>a.CustomAttributes.Any(c=>c.AttributeType.Name=="ReferenceAssemblyAttribute"))) throw new InvalidDataException("Own same-identity implementations required; no reference bodies read.");
var oldTypes=before.MainModule.GetTypes().ToDictionary(t=>t.FullName);
var newTypes=after.MainModule.GetTypes().ToDictionary(t=>t.FullName);
var expectedAdded=new[]{"System.ComponentModel.SortDescriptionCollection/EmptyCollection"};
var allowedChanges=new[]{"System.Void System.ComponentModel.SortDescriptionCollection::SetItem(System.Int32,System.ComponentModel.SortDescription)","System.Void System.ComponentModel.SortDescriptionCollection::.cctor()"};
var bodyChanges=new List<object>();
var changedNames=new List<string>();
var failures=new List<string>();
var counts=new Dictionary<string,int>{{"types",0},{"methods",0},{"bodies",0},{"fields",0},{"properties",0},{"events",0}};
bool Equal(object? x,object? y)=>JsonSerializer.Serialize(x)==JsonSerializer.Serialize(y);
void Check(bool value,string message){if(!value)failures.Add(message);}
Check(newTypes.Keys.Except(oldTypes.Keys).Order().SequenceEqual(expectedAdded.Order()),"Exactly one added private Empty subtype");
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
Check(changedNames.Order().SequenceEqual(allowedChanges.Order()),"Exactly SetItem and static Empty producer bodies changed");
var emptyType=newTypes[expectedAdded[0]];
Check(emptyType.IsNestedPrivate && emptyType.IsSealed && emptyType.BaseType.FullName=="System.ComponentModel.SortDescriptionCollection" && emptyType.Fields.Count==0,"Private sealed Empty subtype adds no fields");
Check(emptyType.Interfaces.Select(i=>i.InterfaceType.FullName).SequenceEqual(new[]{"System.Collections.IList","System.Collections.ICollection","System.Collections.IEnumerable"}),"Empty implements precisely the nongeneric IList interface closure emitted by C#");
Check(emptyType.Methods.Select(m=>m.Name).Order().SequenceEqual(new[]{".ctor","System.Collections.IList.get_IsReadOnly","System.Collections.IList.get_IsFixedSize","InsertItem","ClearItems"}.Order()),"Only approved five Empty subtype methods");
var argsType=newTypes["System.ComponentModel.SortDescription"];
Check(argsType.Fields.Count==3 && argsType.Fields.All(f=>!f.IsStatic && f.IsPrivate && !f.IsInitOnly) && argsType.Fields.Select(f=>f.FieldType.FullName).Order().SequenceEqual(new[]{"System.Boolean","System.ComponentModel.ListSortDirection","System.String"}.Order()),"Exactly three private mutable descriptor fields");
var collectionType=newTypes["System.ComponentModel.SortDescriptionCollection"];
Check(collectionType.Fields.Count(f=>!f.IsStatic)==1 && collectionType.Fields.Single(f=>!f.IsStatic).FieldType.FullName=="System.Collections.Specialized.NotifyCollectionChangedEventHandler","Only one instance handler field beyond inherited collection storage");
Check(collectionType.Fields.Count(f=>f.IsStatic)==1 && collectionType.Fields.Single(f=>f.IsStatic).Name=="Empty" && collectionType.Fields.Single(f=>f.IsStatic).IsPublic && collectionType.Fields.Single(f=>f.IsStatic).IsInitOnly,"Only canonical static readonly Empty producer field");
var operation=newTypes["System.Windows.Threading.DispatcherOperation"];
var dispatcher=newTypes["System.Windows.Threading.Dispatcher"];
Console.WriteLine(JsonSerializer.Serialize(new{passed=failures.Count==0,failures,counts,before=Hash(beforePath),after=Hash(afterPath),bodyChanges,added=expectedAdded.Select(n=>new{type=TypeShape(newTypes[n]),fields=newTypes[n].Fields.Select(FieldShape),methods=newTypes[n].Methods.Select(MethodShape)}),retainedDispatcherFields=new{operationInstance=operation.Fields.Count(f=>!f.IsStatic),dispatcherInstance=dispatcher.Fields.Count(f=>!f.IsStatic)},qualification="Every old own WB type/member/field metadata projection compared without mappings or attribute exclusions. Only SetItem and static Empty producer symbolic bodies may differ and both differences are reported; every other body/locals/EH exact. One new private zero-field Empty subtype only. Assembly-level build transport, PE tokens, MVID/PDB are not raw-byte equality. No Microsoft implementation/reference bodies read."},new JsonSerializerOptions{WriteIndented=true}));
return failures.Count==0?0:1;
static string Hash(string p)=>Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(p)));
static string[] Attrs(IEnumerable<CustomAttribute> xs)=>xs.Select(a=>a.AttributeType.FullName+":"+Convert.ToHexStringLower(a.GetBlob())).ToArray();
static object TypeShape(TypeDefinition t)=>new{t.FullName,flags=t.Attributes.ToString(),baseType=t.BaseType?.FullName,attributes=Attrs(t.CustomAttributes),interfaces=t.Interfaces.Select(i=>i.InterfaceType.FullName),generics=t.GenericParameters.Select(Generic)};
static object Generic(GenericParameter p)=>new{p.Name,flags=p.Attributes.ToString(),constraints=p.Constraints.Select(c=>c.ConstraintType.FullName),attributes=Attrs(p.CustomAttributes)};
static object FieldShape(FieldDefinition f)=>new{f.FullName,flags=f.Attributes.ToString(),type=f.FieldType.FullName,f.HasConstant,constant=f.HasConstant?Convert.ToString(f.Constant,CultureInfo.InvariantCulture):null,initial=Convert.ToHexStringLower(f.InitialValue),attributes=Attrs(f.CustomAttributes)};
static object Parameter(ParameterDefinition p)=>new{p.Name,p.Index,rowPresent=p.MetadataToken.RID!=0,type=p.ParameterType.FullName,flags=p.Attributes.ToString(),p.HasConstant,constant=p.HasConstant?Convert.ToString(p.Constant,CultureInfo.InvariantCulture):null,attributes=Attrs(p.CustomAttributes)};
static object MethodShape(MethodDefinition m)=>new{m.FullName,flags=m.Attributes.ToString(),impl=m.ImplAttributes.ToString(),callingConvention=m.CallingConvention.ToString(),m.HasThis,m.ExplicitThis,attributes=Attrs(m.CustomAttributes),overrides=m.Overrides.Select(o=>o.FullName),returns=m.ReturnType.FullName,returnFlags=m.MethodReturnType.Attributes.ToString(),returnAttributes=Attrs(m.MethodReturnType.CustomAttributes),returnRow=m.MethodReturnType.MetadataToken.RID!=0,m.MethodReturnType.HasConstant,returnConstant=m.MethodReturnType.HasConstant?Convert.ToString(m.MethodReturnType.Constant,CultureInfo.InvariantCulture):null,parameters=m.Parameters.Select(Parameter),generics=m.GenericParameters.Select(Generic)};
static object PropertyShape(PropertyDefinition p)=>new{p.Name,flags=p.Attributes.ToString(),type=p.PropertyType.FullName,getter=p.GetMethod?.FullName,setter=p.SetMethod?.FullName,attributes=Attrs(p.CustomAttributes),parameters=p.Parameters.Select(Parameter)};
static object EventShape(EventDefinition e)=>new{e.Name,flags=e.Attributes.ToString(),type=e.EventType.FullName,add=e.AddMethod?.FullName,remove=e.RemoveMethod?.FullName,attributes=Attrs(e.CustomAttributes)};
static object Body(MethodBody b)=>new{b.InitLocals,b.MaxStackSize,locals=b.Variables.Select(v=>new{v.Index,type=v.VariableType.FullName}),instructions=b.Instructions.Select(i=>new{i.Offset,op=i.OpCode.Code.ToString(),operand=Symbol(i.Operand)}),exceptions=b.ExceptionHandlers.Select(e=>new{type=e.HandlerType.ToString(),catchType=e.CatchType?.FullName,tryStart=e.TryStart?.Offset,tryEnd=e.TryEnd?.Offset,handlerStart=e.HandlerStart?.Offset,handlerEnd=e.HandlerEnd?.Offset,filterStart=e.FilterStart?.Offset})};
static string? Symbol(object? value)=>value switch{null=>null,Instruction i=>"offset:"+i.Offset,Instruction[] a=>"offsets:"+string.Join(',',a.Select(i=>i.Offset)),VariableDefinition v=>"local:"+v.Index+":"+v.VariableType.FullName,ParameterDefinition p=>"parameter:"+p.Index+":"+p.ParameterType.FullName,MemberReference m=>m.FullName,CallSite c=>c.ToString(),_=>Convert.ToString(value,CultureInfo.InvariantCulture)};

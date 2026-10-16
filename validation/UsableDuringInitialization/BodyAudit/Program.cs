using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mono.Cecil;
using Mono.Cecil.Cil;
const string Added="System.Windows.Markup.UsableDuringInitializationAttribute";
if(args.Any(a=>a.Contains("microsoft.windowsdesktop.app.ref",StringComparison.Ordinal)))throw new InvalidOperationException("This tool compares RPF bodies only.");
using var before=AssemblyDefinition.ReadAssembly(args[0]);
using var after=AssemblyDefinition.ReadAssembly(args[1]);
if(before.Name.Name!="System.Xaml"||after.Name.Name!="System.Xaml"||before.CustomAttributes.Any(a=>a.AttributeType.FullName=="System.Runtime.CompilerServices.ReferenceAssemblyAttribute")||after.CustomAttributes.Any(a=>a.AttributeType.FullName=="System.Runtime.CompilerServices.ReferenceAssemblyAttribute"))throw new InvalidOperationException("Use only own RPF System.Xaml implementation assemblies.");
var oldTypes=before.MainModule.GetTypes().ToDictionary(t=>t.FullName,StringComparer.Ordinal);
var newTypes=after.MainModule.GetTypes().ToDictionary(t=>t.FullName,StringComparer.Ordinal);
var changes=new List<string>();var rawBodies=new List<string>();
foreach(var pair in oldTypes)
{
 if(!newTypes.TryGetValue(pair.Key,out var candidate)){changes.Add(pair.Key+":missing");continue;}
 if(!JsonNode.DeepEquals(JsonSerializer.SerializeToNode(Shape(pair.Value)),JsonSerializer.SerializeToNode(Shape(candidate))))changes.Add(pair.Key);
 foreach(var method in pair.Value.Methods.Where(m=>m.HasBody))
 {
  var match=candidate.Methods.Single(m=>m.FullName==method.FullName);
  if(!method.Body.Instructions.Select(i=>i.OpCode.Code+":"+Raw(i.Operand)).SequenceEqual(match.Body.Instructions.Select(i=>i.OpCode.Code+":"+Raw(i.Operand))))rawBodies.Add(method.FullName);
 }
}
var additions=newTypes.Keys.Except(oldTypes.Keys).Order().ToArray();
var pass=changes.Count==0&&additions.SequenceEqual([Added]);
Console.WriteLine(JsonSerializer.Serialize(new{scope="All existing RPF System.Xaml public/private metadata, raw custom-attribute blobs, fields, and symbolic executable IL/locals/exception regions. No Microsoft bodies read. Member operands normalize metadata token renumbering by their full symbol signatures.",before=Path.GetFullPath(args[0]),beforeSha=Hash(args[0]),after=Path.GetFullPath(args[1]),afterSha=Hash(args[1]),beforeTypes=oldTypes.Count,afterTypes=newTypes.Count,existingMethods=oldTypes.Values.Sum(t=>t.Methods.Count),existingBodies=oldTypes.Values.Sum(t=>t.Methods.Count(m=>m.HasBody)),existingFields=oldTypes.Values.Sum(t=>t.Fields.Count),changes,additions,rawTokenOperandChanges=rawBodies,passed=pass},new JsonSerializerOptions{WriteIndented=true}));
return pass?0:1;
static object Shape(TypeDefinition t)=>new{t.FullName,Flags=t.Attributes.ToString(),Base=t.BaseType?.FullName,Interfaces=t.Interfaces.Select(i=>i.InterfaceType.FullName).ToArray(),Attrs=Attrs(t.CustomAttributes),Generics=t.GenericParameters.Select(Generic).ToArray(),Methods=t.Methods.Select(m=>new{m.FullName,Flags=m.Attributes.ToString(),Impl=m.ImplAttributes.ToString(),Attrs=Attrs(m.CustomAttributes),Return=m.ReturnType.FullName,ReturnAttrs=Attrs(m.MethodReturnType.CustomAttributes),ReturnFlags=m.MethodReturnType.Attributes.ToString(),Parameters=m.Parameters.Select(p=>new{p.Name,Type=p.ParameterType.FullName,Flags=p.Attributes.ToString(),p.HasConstant,Constant=p.HasConstant?Convert.ToString(p.Constant,CultureInfo.InvariantCulture):null,Attrs=Attrs(p.CustomAttributes)}).ToArray(),Generics=m.GenericParameters.Select(Generic).ToArray(),Body=m.HasBody?Body(m.Body):null}).ToArray(),Fields=t.Fields.Select(f=>new{f.Name,Type=f.FieldType.FullName,Flags=f.Attributes.ToString(),f.HasConstant,Constant=f.HasConstant?Convert.ToString(f.Constant,CultureInfo.InvariantCulture):null,Initial=Convert.ToHexStringLower(f.InitialValue),Attrs=Attrs(f.CustomAttributes)}).ToArray(),Properties=t.Properties.Select(p=>new{p.Name,Type=p.PropertyType.FullName,Flags=p.Attributes.ToString(),Getter=p.GetMethod?.FullName,Setter=p.SetMethod?.FullName,Attrs=Attrs(p.CustomAttributes)}).ToArray(),Events=t.Events.Select(e=>new{e.Name,Type=e.EventType.FullName,Flags=e.Attributes.ToString(),Add=e.AddMethod?.FullName,Remove=e.RemoveMethod?.FullName,Attrs=Attrs(e.CustomAttributes)}).ToArray()};
static object Generic(GenericParameter p)=>new{p.Name,Flags=p.Attributes.ToString(),Constraints=p.Constraints.Select(c=>c.ConstraintType.FullName).ToArray(),Attrs=Attrs(p.CustomAttributes)};
static object Body(MethodBody b)=>new{b.InitLocals,b.MaxStackSize,Locals=b.Variables.Select(v=>new{v.Index,Type=v.VariableType.FullName}).ToArray(),Instructions=b.Instructions.Select(i=>new{i.Offset,Opcode=i.OpCode.Code.ToString(),Operand=Symbol(i.Operand)}).ToArray(),Exceptions=b.ExceptionHandlers.Select(e=>new{Type=e.HandlerType.ToString(),Catch=e.CatchType?.FullName,TryStart=e.TryStart?.Offset,TryEnd=e.TryEnd?.Offset,HandlerStart=e.HandlerStart?.Offset,HandlerEnd=e.HandlerEnd?.Offset,FilterStart=e.FilterStart?.Offset}).ToArray()};
static string[] Attrs(IEnumerable<CustomAttribute> attrs)=>attrs.Select(a=>a.AttributeType.FullName+":"+Convert.ToHexStringLower(a.GetBlob())).ToArray();
static string? Symbol(object? value)=>value switch{null=>null,Instruction i=>"offset:"+i.Offset,Instruction[] a=>"offsets:"+string.Join(",",a.Select(i=>i.Offset)),VariableDefinition v=>"local:"+v.Index+":"+v.VariableType.FullName,ParameterDefinition p=>"parameter:"+p.Index+":"+p.ParameterType.FullName,MemberReference m=>m.FullName,CallSite c=>c.ToString(),_=>Convert.ToString(value,CultureInfo.InvariantCulture)};
static string? Raw(object? value)=>value is MemberReference m?m.MetadataToken.ToString():Symbol(value);
static string Hash(string path)=>Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));

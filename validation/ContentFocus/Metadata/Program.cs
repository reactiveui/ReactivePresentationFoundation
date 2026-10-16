using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
var reference=Path.Combine(Environment.GetEnvironmentVariable("NUGET_PACKAGES")!,"microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0");
var core=Directory.GetDirectories(Path.Combine(Environment.GetEnvironmentVariable("DOTNET_ROOT")!,"packs/Microsoft.NETCore.App.Ref")).Where(p=>Directory.Exists(Path.Combine(p,"ref/net10.0"))).OrderDescending().First()+"/ref/net10.0";
var target=Path.GetFullPath(args[0]);var output=Path.GetFullPath(args[1]);
var paths=new[]{target}.Concat(Directory.GetFiles(Path.GetDirectoryName(target)!,"*.dll")).Concat(Directory.GetFiles(reference,"*.dll")).Concat(Directory.GetFiles(core,"*.dll")).GroupBy(Path.GetFileNameWithoutExtension,StringComparer.OrdinalIgnoreCase).Select(g=>g.First());
using var context=new MetadataLoadContext(new PathAssemblyResolver(paths),"System.Runtime");var assembly=context.LoadFromAssemblyPath(target);var nrt=new NullabilityInfoContext();
var selected=new Dictionary<string,string[]>{["System.Windows.ContentElement"]=["Focus","Focusable","IsEnabled","IsKeyboardFocused","FocusableProperty","IsEnabledProperty","IsKeyboardFocusedProperty","KeyDown","KeyUp","TextInput","MouseWheel","PreviewMouseWheel","KeyDownEvent","KeyUpEvent","TextInputEvent","MouseWheelEvent","PreviewMouseWheelEvent","AddHandler","RemoveHandler","RaiseEvent"],["System.Windows.Input.Keyboard"]=["Focus","FocusedElement"],["System.Windows.IInputElement"]=["Focus","Focusable","IsEnabled","IsKeyboardFocused","KeyDown","KeyUp","TextInput","MouseWheel","PreviewMouseWheel","AddHandler","RemoveHandler","RaiseEvent"]};
var declarations=new SortedDictionary<string,object>();
foreach(var (typeName,names) in selected)
{
 var type=assembly.GetType(typeName,true)!;
 foreach(var member in type.GetMembers(BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly).Where(m=>names.Contains(m.Name)).OrderBy(m=>m.Name))
 {
  string key=typeName+"."+member.Name; object value;
  switch(member)
  {
   case MethodInfo m:key+="("+string.Join(",",m.GetParameters().Select(p=>p.ParameterType.FullName))+")";value=new{kind="method",flags=m.Attributes.ToString(),returnType=m.ReturnType.FullName,read=nrt.Create(m.ReturnParameter).ReadState.ToString(),write=nrt.Create(m.ReturnParameter).WriteState.ToString(),parameters=m.GetParameters().Select(p=>new{p.Name,type=p.ParameterType.FullName,flags=p.Attributes.ToString(),p.HasDefaultValue,read=nrt.Create(p).ReadState.ToString(),write=nrt.Create(p).WriteState.ToString()}).ToArray()};break;
   case PropertyInfo p:value=new{kind="property",type=p.PropertyType.FullName,flags=p.Attributes.ToString(),getFlags=p.GetMethod?.Attributes.ToString(),setFlags=p.SetMethod?.Attributes.ToString(),read=nrt.Create(p).ReadState.ToString(),write=nrt.Create(p).WriteState.ToString()};break;
   case FieldInfo f:value=new{kind="field",type=f.FieldType.FullName,flags=f.Attributes.ToString(),read=nrt.Create(f).ReadState.ToString(),write=nrt.Create(f).WriteState.ToString()};break;
   case EventInfo e:value=new{kind="event",type=e.EventHandlerType?.FullName,flags=e.Attributes.ToString(),addFlags=e.AddMethod?.Attributes.ToString(),removeFlags=e.RemoveMethod?.Attributes.ToString(),read=nrt.Create(e).ReadState.ToString(),write=nrt.Create(e).WriteState.ToString()};break;
   default:continue;
  }
  declarations.Add(key,value);
 }
}
var options=new JsonSerializerOptions{WriteIndented=true};
File.WriteAllText(output,JsonSerializer.Serialize(new{scope="Selected public declarations and effective NRT only; no full genuine IInputElement or native Windows behavior claim. No implementation bodies/private state inspected.",target,sha256=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(target))),declarations},options));
if(args.Length>2)
{
 using var expected=JsonDocument.Parse(File.ReadAllText(args[2]));using var actual=JsonDocument.Parse(File.ReadAllText(output));var left=expected.RootElement.GetProperty("declarations");var right=actual.RootElement.GetProperty("declarations");
 var gaps=left.EnumerateObject().Where(p=>!right.TryGetProperty(p.Name,out var other)||p.Value.GetRawText()!=other.GetRawText()).Select(p=>p.Name).Concat(right.EnumerateObject().Where(p=>!left.TryGetProperty(p.Name,out _)).Select(p=>p.Name)).ToArray();
 File.WriteAllText(Path.Combine(Path.GetDirectoryName(output)!,"metadata-comparison.json"),JsonSerializer.Serialize(new{passed=gaps.Length==0,selectedDeclarationCount=left.EnumerateObject().Count(),differences=gaps},options));if(gaps.Length!=0)throw new InvalidOperationException("Selected metadata differs: "+string.Join(", ",gaps));
}
Console.WriteLine(output);

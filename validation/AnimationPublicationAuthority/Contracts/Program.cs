using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
if (args is not [var before, var after, var framework, var output]) throw new ArgumentException("Use BEFORE-RUNTIME AFTER-RUNTIME FRAMEWORK-REF NEW-OUTPUT.");
using var first = Context(before, framework); using var second = Context(after, framework);
var families = new[] { "RPF.Core", "System.Xaml", "RPF.WindowsBase", "WindowsBase", "PresentationCore", "PresentationFramework" };
var results = new List<object>(); var success = true;
foreach (var family in families)
{
    var oldAssembly = first.LoadFromAssemblyPath(Path.Combine(before, family + ".dll"));
    var newAssembly = second.LoadFromAssemblyPath(Path.Combine(after, family + ".dll"));
    var oldSurface = Surface(oldAssembly); var newSurface = Surface(newAssembly);
    var removed = oldSurface.Except(newSurface).ToArray(); var added = newSurface.Except(oldSurface).ToArray();
    var equal = removed.Length == 0 && added.Length == 0; success &= equal;
    results.Add(new { family, beforeSha256 = Hash(oldAssembly.Location), afterSha256 = Hash(newAssembly.Location), declarationsBefore = oldSurface.Length, declarationsAfter = newSurface.Length, unchanged = equal, removed, added });
}
var layouts = new List<object>();
foreach (var (family, name) in new[] { ("RPF.WindowsBase", "System.Windows.DependencyObject"), ("RPF.WindowsBase", "System.Windows.DependencyObject+ValuePublicationPhase"), ("PresentationCore", "System.Windows.Media.Animation.Animatable"), ("PresentationCore", "System.Windows.Media.Animation.Clock"), ("PresentationCore", "System.Windows.Media.Animation.Animatable+ClockBinding") })
{
    var a = first.LoadFromAssemblyPath(Path.Combine(before, family + ".dll")).GetType(name, true)!;
    var b = second.LoadFromAssemblyPath(Path.Combine(after, family + ".dll")).GetType(name, true)!;
    var oldFields = Fields(a); var newFields = Fields(b); var unchanged = oldFields.SequenceEqual(newFields); success &= unchanged;
    layouts.Add(new { type = name, fieldsBefore = oldFields, fieldsAfter = newFields, unchanged });
}
var beforeWb = first.LoadFromAssemblyPath(Path.Combine(before, "RPF.WindowsBase.dll")); var afterWb = second.LoadFromAssemblyPath(Path.Combine(after, "RPF.WindowsBase.dll"));
var friendsBefore = Friends(beforeWb); var friendsAfter = Friends(afterWb);
var friendAddition = friendsAfter.Except(friendsBefore).ToArray(); var expectedFriend = "PresentationCore, PublicKey=" + Convert.ToHexStringLower(second.LoadFromAssemblyPath(Path.Combine(after, "PresentationCore.dll")).GetName().GetPublicKey()!);
var friendValid = friendsBefore.All(friendsAfter.Contains) && friendAddition.SequenceEqual([expectedFriend]); success &= friendValid;
using (var stream = new FileStream(output, FileMode.CreateNew, FileAccess.Write)) JsonSerializer.Serialize(stream, new { scope = "Whole six-family public/protected metadata, recursive nullable states, selected existing layouts and intentional internal-friend addition; no Microsoft implementation bodies.", families = results, layouts, friendsBefore, friendsAfter, friendAddition, expectedFriend, friendValid, success }, new JsonSerializerOptions { WriteIndented = true });
Console.WriteLine("Six-family API/NRT/attributes, existing fields and exact friend key: " + success); return success ? 0 : 1;
static MetadataLoadContext Context(string runtime, string refs)
{
    var paths = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
    foreach (var path in Directory.GetFiles(runtime, "*.dll").Concat(Directory.GetFiles(refs,"*.dll"))) paths.TryAdd(AssemblyName.GetAssemblyName(path).Name!, path);
    return new MetadataLoadContext(new PathAssemblyResolver(paths.Values), "System.Runtime");
}
static string[] Surface(Assembly assembly)
{
    var rows = new List<string>(); var nullable = new NullabilityInfoContext();
    foreach (var type in assembly.GetExportedTypes().OrderBy(x=>x.FullName, StringComparer.Ordinal))
    {
        rows.Add("T:"+type.FullName+":"+type.Attributes+":"+type.BaseType?.FullName+":"+string.Join(",",type.GetInterfaces().Select(x=>x.FullName).Order())+":"+Attrs(type.CustomAttributes));
        foreach(var method in type.GetMethods(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly).Where(Visible)) rows.Add(type.FullName+":M:"+method+":"+method.Attributes+":"+method.GetMethodImplementationFlags()+":"+Attrs(method.CustomAttributes)+":"+string.Join(";",method.GetParameters().Prepend(method.ReturnParameter).Select(p=>Parameter(p,nullable)))+":"+string.Join(";",method.GetGenericArguments().Select(p=>p.GenericParameterAttributes+":"+string.Join(",",p.GetGenericParameterConstraints().Select(x=>x.ToString())))));
        foreach(var method in type.GetConstructors(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly).Where(Visible)) rows.Add(type.FullName+":C:"+method+":"+method.Attributes+":"+Attrs(method.CustomAttributes)+":"+string.Join(";",method.GetParameters().Select(p=>Parameter(p,nullable))));
        foreach(var property in type.GetProperties(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly).Where(p=>p.GetAccessors(true).Any(Visible))) rows.Add(type.FullName+":P:"+property+":"+property.Attributes+":"+Attrs(property.CustomAttributes)+":"+Nulls(nullable.Create(property)));
        foreach(var ev in type.GetEvents(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly).Where(e=>(e.AddMethod is {} add && Visible(add))||(e.RemoveMethod is {} remove && Visible(remove)))) rows.Add(type.FullName+":E:"+ev.Name+":"+ev.EventHandlerType+":"+ev.Attributes+":"+Attrs(ev.CustomAttributes));
        foreach(var field in type.GetFields(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly).Where(f=>f.IsPublic||f.IsFamily||f.IsFamilyOrAssembly)) rows.Add(type.FullName+":F:"+field.Name+":"+field.FieldType+":"+field.Attributes+":"+Attrs(field.CustomAttributes)+":"+Nulls(nullable.Create(field))+":"+(field.IsLiteral?Convert.ToString(field.GetRawConstantValue(),CultureInfo.InvariantCulture):""));
    }
    return rows.Order(StringComparer.Ordinal).ToArray();
}
static bool Visible(MethodBase method)=>method.IsPublic||method.IsFamily||method.IsFamilyOrAssembly;
static string Parameter(ParameterInfo p,NullabilityInfoContext nullable)=>p.Name+":"+p.ParameterType+":"+p.Attributes+":"+Attrs(p.CustomAttributes)+":"+Nulls(nullable.Create(p))+":"+string.Join(",",p.GetRequiredCustomModifiers().Select(x=>x.FullName))+":"+string.Join(",",p.GetOptionalCustomModifiers().Select(x=>x.FullName))+":"+(p.HasDefaultValue?Convert.ToString(p.RawDefaultValue,CultureInfo.InvariantCulture):"<no-default>");
static string Nulls(NullabilityInfo info)=>info.Type+":"+info.ReadState+"/"+info.WriteState+"("+string.Join(",",info.GenericTypeArguments.Select(Nulls))+")"+(info.ElementType is{} element?Nulls(element):"");
static string Attrs(IEnumerable<CustomAttributeData> attributes)=>string.Join(";",attributes.Select(a=>a.AttributeType.FullName+"("+string.Join(",",a.ConstructorArguments.Select(Value))+")"+string.Join(",",a.NamedArguments.Select(n=>n.MemberName+"="+Value(n.TypedValue)))).Order(StringComparer.Ordinal));
static string Value(CustomAttributeTypedArgument argument)=>argument.ArgumentType+":"+(argument.Value is IEnumerable<CustomAttributeTypedArgument> items?"["+string.Join(",",items.Select(Value))+"]":Convert.ToString(argument.Value,CultureInfo.InvariantCulture));
static string[] Fields(Type type)=>type.GetFields(BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly).Select(f=>f.Name+":"+f.FieldType+":"+f.Attributes+":"+Attrs(f.CustomAttributes)).Order(StringComparer.Ordinal).ToArray();
static string[] Friends(Assembly assembly)=>assembly.CustomAttributes.Where(a=>a.AttributeType.FullName=="System.Runtime.CompilerServices.InternalsVisibleToAttribute").Select(a=>(string)a.ConstructorArguments[0].Value!).Order(StringComparer.Ordinal).ToArray();
static string Hash(string path)=>Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));

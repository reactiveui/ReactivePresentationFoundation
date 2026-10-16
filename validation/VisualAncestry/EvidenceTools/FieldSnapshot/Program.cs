using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
var before=Capture(Path.GetFullPath(args[0]));
var after=Capture(Path.GetFullPath(args[1]));
var privateBefore=PrivateDeclarations(Path.GetFullPath(args[0]));
var privateAfter=PrivateDeclarations(Path.GetFullPath(args[1]));
var privateUnchanged=privateBefore.All(privateAfter.Contains);
var layouts=before.Select(f=>f.Layout).SequenceEqual(after.Select(f=>f.Layout));
var nrt=before.Zip(after).Where(pair=>pair.First.Read!=pair.Second.Read||pair.First.Write!=pair.Second.Write).Select(pair=>new{pair.First.Owner,pair.First.Name,beforeRead=pair.First.Read,beforeWrite=pair.First.Write,afterRead=pair.Second.Read,afterWrite=pair.Second.Write}).ToArray();
Console.WriteLine(JsonSerializer.Serialize(new{scope="Actual emitted RPF fields, declared order, CLR type/flags/modifiers and all non-nullable attributes. Recursive nullable carriers and nonpublic declaration contracts exposed separately.",beforeFields=before.Length,afterFields=after.Length,clrAndNonNullableAttributesUnchanged=layouts,nullableCarrierChanges=nrt,privateExistingDeclarationsUnchanged=privateUnchanged,privateAdded=privateAfter.Except(privateBefore).ToArray(),privateBefore,privateAfter,before,after},new JsonSerializerOptions{WriteIndented=true}));
return layouts&&privateUnchanged?0:1;
static Row[] Capture(string path)
{
    var context=new RuntimeContext(path);
    var nullable=new NullabilityInfoContext();
    var rows=new List<Row>();
    foreach(var type in Types(context.LoadFromAssemblyPath(Path.Combine(path,"PresentationCore.dll")).GetType("System.Windows.Media.Visual",true)!))
    {
        foreach(var field in type.GetFields(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly))
        {
            var attributes=field.GetCustomAttributesData().Where(a=>a.AttributeType.FullName is not ("System.Runtime.CompilerServices.NullableAttribute" or "System.Runtime.CompilerServices.NullableContextAttribute")).Select(a=>a.AttributeType.FullName+":"+string.Join(",",a.ConstructorArguments.Select(v=>v.ToString()))+":"+string.Join(",",a.NamedArguments.Select(v=>v.ToString()))).ToArray();
            var layout=type.FullName+"::"+field.Name+" "+field.FieldType.FullName+" "+field.Attributes+" attrs:"+string.Join(";",attributes)+" required:"+string.Join(",",field.GetRequiredCustomModifiers().Select(t=>t.FullName))+" optional:"+string.Join(",",field.GetOptionalCustomModifiers().Select(t=>t.FullName));
            var info=nullable.Create(field);
            rows.Add(new(type.FullName!,field.Name,layout,State(info),State(info,true)));
        }
    }
    return rows.ToArray();
}
static string State(NullabilityInfo info,bool write=false)=> (write?info.WriteState:info.ReadState)+ (info.ElementType is null?"":"["+State(info.ElementType,write)+"]")+(info.GenericTypeArguments.Length==0?"":"<"+string.Join(",",info.GenericTypeArguments.Select(i=>State(i,write)))+">");
static string[] PrivateDeclarations(string path)
{
    var context=new RuntimeContext(path);
    var nullable=new NullabilityInfoContext();
    var assembly=context.LoadFromAssemblyPath(Path.Combine(path,"PresentationCore.dll"));
    var rows=new List<string>();
    const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly;
    foreach(var type in Types(assembly.GetType("System.Windows.Media.Visual",true)!))
    {
        foreach(var member in type.GetMethods(flags).Cast<MethodBase>().Concat(type.GetConstructors(flags)))
        {
            if(member.IsFamily||member.IsFamilyOrAssembly)continue;
            var positions=member.GetParameters().Select(p=>p.Name+":"+p.ParameterType+":"+State(nullable.Create(p))+":"+State(nullable.Create(p),true));
            var returns=member is MethodInfo method?State(nullable.Create(method.ReturnParameter))+":"+State(nullable.Create(method.ReturnParameter),true):"ctor";
            rows.Add(type.FullName+"::"+member+" "+member.Attributes+" "+returns+" "+string.Join(";",positions));
        }
    }
    return rows.ToArray();
}
static IEnumerable<Type> Types(Type root)
{
    yield return root;
    foreach(var nested in root.GetNestedTypes(BindingFlags.Public|BindingFlags.NonPublic))
        foreach(var type in Types(nested))yield return type;
}
internal sealed record Row(string Owner,string Name,string Layout,string Read,string Write);
internal sealed class RuntimeContext(string directory):AssemblyLoadContext("metadata-fields-only",isCollectible:true)
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path=Path.Combine(directory,name.Name+".dll");
        return File.Exists(path)?LoadFromAssemblyPath(path):null;
    }
}

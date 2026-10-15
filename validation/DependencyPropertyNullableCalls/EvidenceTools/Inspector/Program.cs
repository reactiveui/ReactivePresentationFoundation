using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
var wpf="/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";
var core="/workspace/toolchains/nuget/microsoft.netcore.app.ref/10.0.13/ref/net10.0";
foreach(var item in new[]{(Name:"reference",Path:wpf),(Name:"candidate",Path:Path.GetFullPath(args[0]))})
{
    var paths=Directory.GetFiles(item.Path,"*.dll").Concat(Directory.GetFiles(core,"*.dll")).Concat(Directory.GetFiles(wpf,"*.dll")).GroupBy(Path.GetFileNameWithoutExtension).Select(group=>group.First());
    using var context=new MetadataLoadContext(new PathAssemblyResolver(paths),"System.Runtime");
    foreach(var pair in new[]{("WindowsBase","DependencyProperty"),("WindowsBase","DependencyPropertyKey"),("WindowsBase","PropertyMetadata"),("PresentationCore","UIPropertyMetadata"),("PresentationFramework","FrameworkPropertyMetadata")})
    {
        var assemblyName=pair.Item1=="WindowsBase"&&item.Name=="candidate"?"RPF.WindowsBase":pair.Item1;
        var assembly=context.LoadFromAssemblyPath(Path.Combine(item.Path,assemblyName+".dll"));
        var type=assembly.GetType("System.Windows."+pair.Item2,true)!;
        var nullable=new NullabilityInfoContext();
        const BindingFlags flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly;
        var members=type.GetConstructors(flags).Cast<MethodBase>().Concat(type.GetMethods(flags)).Where(Visible).OrderBy(m=>m.Name,StringComparer.Ordinal).ThenBy(m=>m.ToString(),StringComparer.Ordinal).Select(m=>new{name=m.Name,attributes=m.Attributes.ToString(),implementation=m.GetMethodImplementationFlags().ToString(),customAttributes=Attributes(m.GetCustomAttributesData()),returns=m is MethodInfo method?Parameter(method.ReturnParameter,nullable):null,parameters=m.GetParameters().Select(p=>Parameter(p,nullable)).ToArray()}).ToArray();
        var properties=type.GetProperties(flags).Where(p=>Visible(p.GetMethod)||Visible(p.SetMethod)).OrderBy(p=>p.Name,StringComparer.Ordinal).Select(p=>new{p.Name,type=p.PropertyType.FullName,nullable=PropertyNullable(nullable.Create(p),Visible(p.GetMethod),Visible(p.SetMethod)),rawNullable=Nullable(nullable.Create(p)),attributes=p.Attributes.ToString(),customAttributes=Attributes(p.GetCustomAttributesData()),requiredModifiers=p.GetRequiredCustomModifiers().Select(v=>v.FullName).ToArray(),optionalModifiers=p.GetOptionalCustomModifiers().Select(v=>v.FullName).ToArray(),getter=Visible(p.GetMethod)?p.GetMethod!.Name:null,setter=Visible(p.SetMethod)?p.SetMethod!.Name:null}).ToArray();
        var fields=type.GetFields(flags).Where(f=>f.IsPublic||f.IsFamily||f.IsFamilyOrAssembly||f.IsFamilyAndAssembly).OrderBy(f=>f.Name,StringComparer.Ordinal).Select(f=>new{f.Name,type=f.FieldType.FullName,attributes=f.Attributes.ToString(),nullable=Nullable(nullable.Create(f)),customAttributes=Attributes(f.GetCustomAttributesData()),constant=f.IsLiteral?f.GetRawConstantValue()?.ToString():null}).ToArray();
        var events=type.GetEvents(flags).Where(e=>Visible(e.AddMethod)||Visible(e.RemoveMethod)).OrderBy(e=>e.Name,StringComparer.Ordinal).Select(e=>new{e.Name,type=e.EventHandlerType?.FullName,attributes=e.Attributes.ToString(),customAttributes=Attributes(e.GetCustomAttributesData())}).ToArray();
        Console.WriteLine(JsonSerializer.Serialize(new{snapshot=item.Name,name=type.FullName,assembly=assembly.GetName().Name,guard=new{path=assembly.Location,sha256=Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(assembly.Location)))},attributes=type.Attributes.ToString(),baseType=type.BaseType?.FullName,interfaces=type.GetInterfaces().Select(v=>v.FullName).Order(StringComparer.Ordinal).ToArray(),customAttributes=Attributes(type.GetCustomAttributesData()),members,properties,fields,events}));
    }
}
static bool Visible(MethodBase? value)=>value is not null&&(value.IsPublic||value.IsFamily||value.IsFamilyOrAssembly||value.IsFamilyAndAssembly);
static object Parameter(ParameterInfo p,NullabilityInfoContext nullable)=>new{p.Name,type=p.ParameterType.FullName,p.ParameterType.IsByRef,p.IsIn,p.IsOut,attributes=p.Attributes.ToString(),p.IsOptional,p.HasDefaultValue,defaultValue=p.HasDefaultValue?p.RawDefaultValue?.ToString():null,nullable=Nullable(nullable.Create(p)),customAttributes=Attributes(p.GetCustomAttributesData()),requiredModifiers=p.GetRequiredCustomModifiers().Select(v=>v.FullName).ToArray(),optionalModifiers=p.GetOptionalCustomModifiers().Select(v=>v.FullName).ToArray()};
static object[] Attributes(IList<CustomAttributeData> values)=>values.Select(a=>new{type=a.AttributeType.FullName,arguments=a.ConstructorArguments.Select(v=>v.ToString()).ToArray(),namedArguments=a.NamedArguments.Select(v=>v.ToString()).ToArray()}).Cast<object>().ToArray();
static object Nullable(NullabilityInfo info)=>new{read=info.ReadState.ToString(),write=info.WriteState.ToString(),element=info.ElementType is{}element?Nullable(element):null,generic=info.GenericTypeArguments.Select(Nullable).ToArray()};
static object PropertyNullable(NullabilityInfo info,bool hasGetter,bool hasSetter)=>new{read=hasGetter?info.ReadState.ToString():"Unknown",write=hasSetter?info.WriteState.ToString():"Unknown",element=info.ElementType is{}element?Nullable(element):null,generic=info.GenericTypeArguments.Select(Nullable).ToArray()};

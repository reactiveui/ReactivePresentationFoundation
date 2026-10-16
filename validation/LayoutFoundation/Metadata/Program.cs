using System.Reflection;
using System.Text.Json;
using System.Xml.Linq;
if(args is not [var reference,var core,var candidate,var output]) throw new ArgumentException();
var snapshots=new List<object>();
foreach(var (label,primary) in new[]{("reference",reference),("candidate",candidate)})
{
 var paths=Directory.GetFiles(primary,"*.dll").Concat(Directory.GetFiles(core,"*.dll")).Concat(Directory.GetFiles(reference,"*.dll")).GroupBy(Path.GetFileNameWithoutExtension).Select(g=>g.First());
 using var context=new MetadataLoadContext(new PathAssemblyResolver(paths),"System.Runtime");
 var ni=new NullabilityInfoContext();
 var types=new[]{("PresentationCore","System.Windows.UIElement"),("PresentationFramework","System.Windows.FrameworkElement")}.Select(item=>{
  var t=context.LoadFromAssemblyName(item.Item1).GetType(item.Item2,true)!;
  var methods=t.GetMethods(BindingFlags.DeclaredOnly|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).Where(m=>m.Name is "Measure" or "Arrange" or "MeasureCore" or "ArrangeCore" or "MeasureOverride" or "ArrangeOverride").OrderBy(m=>m.Name).Select(m=>new {m.Name,flags=m.Attributes.ToString(),m.IsPublic,m.IsFamily,m.IsVirtual,m.IsFinal,m.IsAbstract,slot=!m.IsVirtual?"nonvirtual":(m.Attributes&MethodAttributes.NewSlot)!=0?"new":"reuse",custom=Attrs(m.CustomAttributes),returns=Param(m.ReturnParameter),parameters=m.GetParameters().Select(Param).ToArray()}).ToArray();
  return new {name=t.FullName,assembly=t.Assembly.GetName().Name,flags=t.Attributes.ToString(),t.IsAbstract,t.IsSealed,baseType=t.BaseType?.FullName,custom=Attrs(t.CustomAttributes),methods};
  object Param(ParameterInfo p)=>new{p.Name,type=p.ParameterType.FullName,flags=p.Attributes.ToString(),p.IsOptional,p.HasDefaultValue,read=ni.Create(p).ReadState.ToString(),write=ni.Create(p).WriteState.ToString(),custom=Attrs(p.CustomAttributes),required=p.GetRequiredCustomModifiers().Select(x=>x.FullName).ToArray(),optional=p.GetOptionalCustomModifiers().Select(x=>x.FullName).ToArray()};
 }).ToArray();
 snapshots.Add(new {label,types});
}
var xml=new[]{"PresentationCore","PresentationFramework","WindowsBase"}.SelectMany(n=>XDocument.Load(Path.Combine(reference,n+".xml")).Descendants("member")).Where(m=>((string?)m.Attribute("name")) is string id && (id.StartsWith("M:System.Windows.UIElement.Measure",StringComparison.Ordinal)||id.StartsWith("M:System.Windows.UIElement.Arrange",StringComparison.Ordinal)||id.StartsWith("M:System.Windows.FrameworkElement.Measure",StringComparison.Ordinal)||id.StartsWith("M:System.Windows.FrameworkElement.Arrange",StringComparison.Ordinal)||id=="M:System.Windows.Threading.DispatcherObject.VerifyAccess")).Select(m=>m.ToString()).ToArray();
using var stream=new FileStream(output,FileMode.CreateNew,FileAccess.Write);JsonSerializer.Serialize(stream,new{scope="Public reference declarations/XML and current RPF metadata only; no Microsoft implementation bodies",snapshots,xml},new JsonSerializerOptions{WriteIndented=true});
static object[] Attrs(IEnumerable<CustomAttributeData> attrs)=>attrs.Select(a=>(object)new{type=a.AttributeType.FullName,args=a.ConstructorArguments.Select(x=>x.ToString()).ToArray(),named=a.NamedArguments.Select(x=>x.ToString()).ToArray()}).ToArray();

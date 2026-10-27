using System.Reflection;
using System.ComponentModel;
using System.Windows.Controls;
var n=new NullabilityInfoContext();
foreach(var name in new[]{"Items","ItemsSource"}){
 var p=typeof(ItemsControl).GetProperty(name)!;var z=n.Create(p);
 Console.WriteLine($"property;{p.Name};type={p.PropertyType.FullName};get={p.GetMethod?.IsPublic};set={p.SetMethod?.IsPublic};read={z.ReadState};write={z.WriteState}");
 foreach(var a in p.GetCustomAttributesData().Where(a=>a.AttributeType.Namespace!="System.Runtime.CompilerServices").OrderBy(a=>a.AttributeType.FullName))Console.WriteLine($"attribute;{p.Name};{a.AttributeType.FullName};{string.Join("|",a.ConstructorArguments.Select(v=>v.Value))}");
 var cat=p.GetCustomAttributes(false).OfType<CategoryAttribute>().Single();Console.WriteLine($"category;{p.Name};{cat.Category}");
}
var c=typeof(ItemsControl).Assembly.GetType("System.Windows.CustomCategoryAttribute")!;
Console.WriteLine($"categoryType;public={c.IsPublic};sealed={c.IsSealed};base={c.BaseType!.FullName}");
foreach(var k in c.GetConstructors(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance))Console.WriteLine($"ctor;assembly={k.IsAssembly};{string.Join("|",k.GetParameters().Select(p=>p.ParameterType.FullName+":"+p.Name))}");
foreach(var m in c.GetMethods(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.DeclaredOnly))Console.WriteLine($"method;{m.Name};family={m.IsFamily};virtual={m.IsVirtual};return={m.ReturnType.FullName}");
var method=c.GetMethod("GetLocalizedString",BindingFlags.NonPublic|BindingFlags.Instance)!;var instance=c.GetConstructors(BindingFlags.NonPublic|BindingFlags.Instance).Single().Invoke(new object[]{"Content"});foreach(var key in new[]{"Content","Behavior","Layout","Appearance","UnknownCategory"})Console.WriteLine($"localize;{key};{method.Invoke(instance,new object[]{key}) ?? "<null>"}");
foreach(var culture in new[]{"cs","de","es","fr","it","ja","ko","pl","pt-BR","ru","tr","zh-Hans","zh-Hant"}){System.Globalization.CultureInfo.CurrentUICulture=new(culture);Console.WriteLine($"culture;{culture};Content={method.Invoke(instance,new object[]{"Content"})};Navigation={method.Invoke(instance,new object[]{"other"})}");}

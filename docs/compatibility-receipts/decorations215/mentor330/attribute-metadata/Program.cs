using System.Reflection;
using System.Windows;
var t=typeof(AttachedPropertyBrowsableForChildrenAttribute);
static string Attrs(IEnumerable<CustomAttributeData> data)=>string.Join("|",data.Select(x=>x.ToString()).Order(StringComparer.Ordinal));
Console.WriteLine($"type:{t.Attributes}:{Attrs(t.GetCustomAttributesData())}");
foreach(var m in t.GetMembers(BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly).OrderBy(x=>x.MemberType).ThenBy(x=>x.ToString(),StringComparer.Ordinal)) {
Console.WriteLine($"member:{m.MemberType}:{m}:{Attrs(m.GetCustomAttributesData())}");
if(m is MethodBase b){ Console.WriteLine($"flags:{b.Attributes}:{b.GetMethodImplementationFlags()}");foreach(var p in b.GetParameters())Console.WriteLine($"param:{p.Name}:{p.Attributes}:{Attrs(p.GetCustomAttributesData())}"); }
}
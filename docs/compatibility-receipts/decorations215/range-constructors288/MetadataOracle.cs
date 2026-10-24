using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Documents;
internal static class Program
{
 private static void Main()
 {
  var t=typeof(Hyperlink);var c=t.GetConstructor(new[]{typeof(TextPointer),typeof(TextPointer)})!;
  Console.WriteLine($"Runtime={RuntimeInformation.FrameworkDescription};OS={RuntimeInformation.OSDescription};Arch={RuntimeInformation.ProcessArchitecture}");
  Console.WriteLine($"Framework={t.Assembly.FullName};Path={t.Assembly.Location}");
  foreach(var a in t.GetCustomAttributesData())Console.WriteLine($"TypeAttribute={a.AttributeType.FullName}({string.Join(",",a.ConstructorArguments)});Named={string.Join(",",a.NamedArguments)}");
  foreach(var a in c.GetCustomAttributesData())Console.WriteLine($"ConstructorAttribute={a.AttributeType.FullName}({string.Join(",",a.ConstructorArguments)});Named={string.Join(",",a.NamedArguments)}");
  foreach(var p in c.GetParameters()){var n=new NullabilityInfoContext().Create(p);Console.WriteLine($"Parameter={p.Position};Name={p.Name};Type={p.ParameterType.FullName};Attributes={p.Attributes};Read={n.ReadState};Write={n.WriteState}");}
 }
}

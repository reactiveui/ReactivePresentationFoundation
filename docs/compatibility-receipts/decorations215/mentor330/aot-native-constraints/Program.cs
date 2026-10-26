using System.Reflection;
using System.Windows;
using System.ComponentModel;
Console.WriteLine(System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription);
var dp=DependencyProperty.Register("P",typeof(S),typeof(Owner));
Console.WriteLine("DP default="+((S)dp.DefaultMetadata.DefaultValue).X+" ctorcalls="+S.Calls);
foreach(var m in typeof(DependencyProperty).GetMethods().Where(x=>x.Name.StartsWith("Register"))) { Console.WriteLine(m); Console.WriteLine("attributes:"+string.Join("|",m.GetCustomAttributesData())); foreach(var p in m.GetParameters()) Console.WriteLine("  "+p.Name+":"+string.Join("|",p.GetCustomAttributesData())); }
Console.WriteLine("Expression:"+string.Join("|",typeof(Expression).GetCustomAttributesData()));
foreach(var m in typeof(TypeDescriptionProvider).GetMethods().Where(x=>x.Name is "GetTypeDescriptor" or "GetExtendedTypeDescriptor")) {Console.WriteLine(m+":"+string.Join("|",m.GetCustomAttributesData()));foreach(var p in m.GetParameters())Console.WriteLine(p.Name+":"+string.Join("|",p.GetCustomAttributesData()));}
foreach(var m in typeof(Delegate).GetMethods().Where(x=>x.Name is "DynamicInvoke" or "get_Method")) Console.WriteLine(m+":"+string.Join("|",m.GetCustomAttributesData()));
foreach(var m in typeof(System.Reflection.MethodBase).GetMethods().Where(x=>x.Name=="Invoke")) Console.WriteLine(m+":"+string.Join("|",m.GetCustomAttributesData()));
foreach(var m in typeof(ICustomTypeDescriptor).GetMethods()) Console.WriteLine(m+":"+string.Join("|",m.GetCustomAttributesData()));
public struct S {public static int Calls; public int X;public S(){Calls++;X=123;}}
public class Owner:DependencyObject{}

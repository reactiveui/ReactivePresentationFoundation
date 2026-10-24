using System.Reflection;
using System.Windows;
var type=typeof(DependencyPropertyHelper);
Console.WriteLine($"type/{type.FullName}/abstract={type.IsAbstract}/sealed={type.IsSealed}/attributes={type.Attributes}");
foreach(var method in type.GetMethods(BindingFlags.Public|BindingFlags.Static|BindingFlags.DeclaredOnly)) {
 Console.WriteLine($"method/{method}/{method.Attributes}/params="+string.Join(",",method.GetParameters().Select(p=>$"{p.Name}:{p.ParameterType}:{p.Attributes}")));
}
foreach(var item in new[]{0,1})try{
 var value=DependencyPropertyHelper.GetValueSource(item==0?null!:new DependencyObject(),null!);Console.WriteLine(value);
}catch(ArgumentException e){Console.WriteLine($"null/{item}/{e.GetType().Name}/{e.ParamName}");}
Console.WriteLine(DependencyPropertyHelper.GetValueSource(new DependencyObject(),FrameworkElement.WidthProperty).BaseValueSource);

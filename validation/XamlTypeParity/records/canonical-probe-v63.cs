using System.Reflection;
using System.Xaml;
using Rpf.XamlTypeParity;
var type=typeof(TypeParityCases).GetNestedType("ExposedType",BindingFlags.NonPublic);
foreach(var target in new[]{typeof(DuckWrappedList),typeof(DuckCollection),typeof(EnumeratorDuck),typeof(DuckDictionary),typeof(ExplicitCollection),typeof(EnumerableOnly),typeof(NonEnumerableAdder),typeof(MultiAddObject),typeof(ICollection<string>),typeof(IDictionary<string,int>),typeof(List<string>),typeof(string[])})
foreach(var prepare in new[]{"none"})
{
 var instance=(XamlType)Activator.CreateInstance(type,BindingFlags.Public|BindingFlags.Instance,null,new object[]{"Probe",new XamlSchemaContext(),null},null);
 type.GetField("RuntimeType").SetValue(instance,target);
 switch(prepare){case "none":break;case "member":_=instance.GetMember("Missing");break;case "all":_=instance.GetAllMembers();break;case "attached":_=instance.GetAllAttachableMembers();break;case "GetXamlNamespaces":_=instance.GetXamlNamespaces();break;default:_=typeof(XamlType).GetProperty(prepare).GetValue(instance);break;}
 try{_=type.GetMethod("Defaults").Invoke(instance,null);System.Console.WriteLine($"{target.Name} {prepare} PASS");}
 catch(TargetInvocationException e){System.Console.WriteLine($"{target.Name} {prepare} {type.GetField("LastStep").GetValue(instance)} {e.InnerException.GetType()}");}
}

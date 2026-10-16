using System.Xaml;
using System.Xaml.Schema;
using System.Windows.Markup;
using System.ComponentModel;

public static class LanguageLookupCases
{
    public static Dictionary<string,object> Run()
    {
        var rows = new Dictionary<string,object>();
        var context = new XamlSchemaContext(new[]{typeof(XamlLanguage).Assembly});
        string[] types = ["Array","ArrayExtension","Member","MemberDefinition","Null","NullExtension","Property","PropertyDefinition","Reference","ReferenceExtension","Static","StaticExtension","Type","TypeExtension","String","Double","Int16","Int32","Int64","Boolean","XData","Object","Char","Single","Byte","Decimal","Uri","TimeSpan","MarkupExtension","ValueSerializer","INameScope"];
        string[] directives = ["Arguments","AsyncRecords","Class","Code","ClassModifier","ConnectionId","FactoryMethod","FieldModifier","Key","_Initialization","_Items","Members","ClassAttributes","Name","_PositionalParameters","Shared","Subclass","SynchronousMode","TypeArguments","Uid","_UnknownContent","base","lang","space"];
        var namespaces = new[]{("xaml",XamlLanguage.Xaml2006Namespace),("xml",XamlLanguage.Xml1998Namespace),("unknown","urn:context:supplement:language:unknown")};
        foreach(string name in Variants(types))
        foreach(var ns in namespaces)
        {
            try { rows["type."+ns.Item1+"."+name]=context.GetXamlType(new XamlTypeName(ns.Item2,name))?.UnderlyingType?.FullName; }
            catch(Exception e) { rows["type."+ns.Item1+"."+name]=new{error=e.GetType().FullName,param=(e as ArgumentException)?.ParamName}; }
        }
        foreach(string name in Variants(directives))
        foreach(var ns in namespaces)
        {
            XamlDirective directive=context.GetXamlDirective(ns.Item2,name);
            rows["directive."+ns.Item1+"."+name]=directive is null?null:new[]{directive.Name,directive.PreferredXamlNamespace};
        }
        string ownNamespace="clr-namespace:ContextSupplementFixture;assembly="+typeof(ContextSupplementFixture.Generic<>).Assembly.GetName().Name;
        foreach(Type argument in new[]{typeof(List<>),typeof(Dictionary<,>),typeof(List<>).GetGenericArguments()[0],typeof(string)})
        {
            var open = new XamlSchemaContext(new[]{typeof(ContextSupplementFixture.Generic<>).Assembly,typeof(string).Assembly});
            var exposed=new ExposedContext(new[]{typeof(ContextSupplementFixture.Generic<>).Assembly,typeof(string).Assembly});
            XamlType descriptor=exposed.Named(ownNamespace,"Generic",open.GetXamlType(argument));
            rows["generic.argument."+argument]=descriptor is null?null:new object[]{descriptor.UnderlyingType.ToString(),descriptor.UnderlyingType.ContainsGenericParameters};
        }
        PropertyDescriptor property=TypeDescriptor.GetProperties(typeof(ContextSupplementFixture.TextProperty))["Text"];
        rows["serializer.static.type"]=SerializerShape(ValueSerializer.GetSerializerFor(typeof(string)));
        rows["serializer.static.type.context"]=SerializerShape(ValueSerializer.GetSerializerFor(typeof(string),null));
        rows["serializer.static.property"]=SerializerShape(ValueSerializer.GetSerializerFor(property));
        rows["serializer.static.property.context"]=SerializerShape(ValueSerializer.GetSerializerFor(property,null));
        return rows;
    }

    private static object SerializerShape(ValueSerializer serializer)=>serializer is null?null:new object[]{serializer.CanConvertFromString("sample",null),serializer.ConvertFromString("sample",null),serializer.CanConvertToString("sample",null),serializer.ConvertToString("sample",null)};

    private static IEnumerable<string> Variants(IEnumerable<string> names)
    {
        var variants=new HashSet<string>(StringComparer.Ordinal);
        for(int length=0;length<=32;length++) variants.Add(new string('A',length));
        foreach(string name in names)
        {
            variants.Add(name);variants.Add(name.ToLowerInvariant());variants.Add(name.ToUpperInvariant());
            variants.Add("_"+name);variants.Add(name+"_");variants.Add(name+"Extension");variants.Add(name[..^1]);
            for(int index=0;index<name.Length;index++)
            {
                char[] misspelling=name.ToCharArray();misspelling[index]='_';variants.Add(new string(misspelling));
                misspelling[index]=char.IsUpper(name[index])?char.ToLowerInvariant(name[index]):char.ToUpperInvariant(name[index]);variants.Add(new string(misspelling));
            }
        }
        return variants.Order(StringComparer.Ordinal);
    }

    private sealed class ExposedContext(IEnumerable<System.Reflection.Assembly> assemblies):XamlSchemaContext(assemblies)
    {
        public XamlType Named(string ns,string name,params XamlType[] arguments)=>GetXamlType(ns,name,arguments);
    }
}

namespace ContextSupplementFixture
{
    public class Generic<T> { }
    public sealed class TextProperty { public string Text { get;set;} }
}

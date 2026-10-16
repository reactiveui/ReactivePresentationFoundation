using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Windows.Markup;
using System.Xaml;

namespace Rpf.XamlTypeParity;
public static partial class TypeParityCases
{
    private static void Converters(Dictionary<string,object> rows,XamlSchemaContext schema)
    {
        void Row(string name,Func<object> action)=>rows[name]=Safe(action);
        foreach(var mode in new[]{"type","event","event.nodestination"}) {var service=new LoggedServices(schema,mode!="event.nodestination");var converter=schema.GetXamlType(mode=="type"?typeof(Type):typeof(EventHandler)).TypeConverter.ConverterInstance;Row("convert.services."+mode,()=>new {value=Safe(()=>Normalize(mode=="type"?converter.ConvertTo(service,CultureInfo.InvariantCulture,typeof(string),typeof(string)):converter.ConvertFrom(service,CultureInfo.InvariantCulture,"Changed"))),calls=service.Calls});}
        var full=new ConverterContext{SchemaContext=schema};full.Services.UnionWith(new[]{typeof(IXamlTypeResolver),typeof(IXamlSchemaContextProvider),typeof(INamespacePrefixLookup),typeof(IRootObjectProvider),typeof(IDestinationTypeProvider)});
        var empty=new ConverterContext();var nullSchema=new ConverterContext();nullSchema.Services.Add(typeof(IXamlSchemaContextProvider));
        var nullTypeSchema=new ConverterContext{SchemaContext=new NullTypeSchema()};nullTypeSchema.Services.UnionWith(new[]{typeof(IXamlSchemaContextProvider),typeof(INamespacePrefixLookup)});
        foreach(var type in new[]{typeof(Type),typeof(Type[]),typeof(DateTime),typeof(DateTimeOffset),typeof(EventHandler)})
        {
            var converter=schema.GetXamlType(type).TypeConverter.ConverterInstance;
            foreach(var source in new[]{null,typeof(string),typeof(int),typeof(InstanceDescriptor)}) Row($"convert.capability.from.{type.Name}.{source?.Name??"null"}",()=>converter.CanConvertFrom(null,source));
            foreach(var destination in new[]{null,typeof(string),typeof(int),typeof(InstanceDescriptor)}) Row($"convert.capability.to.{type.Name}.{destination?.Name??"null"}",()=>converter.CanConvertTo(null,destination));
            foreach(var context in new (string Name,ITypeDescriptorContext Context)[]{("none",null),("empty",empty),("full",full),("nullSchema",nullSchema),("nullType",nullTypeSchema)})
            {
                foreach(var value in new object[]{null,3,"p:String",""}) Row($"convert.from.{type.Name}.{context.Name}.{value??"null"}",()=>Normalize(converter.ConvertFrom(context.Context,CultureInfo.InvariantCulture,value)));
            }
            foreach(var value in new object[]{null,3,typeof(string),new DateTime(2024,2,3,4,5,6,DateTimeKind.Utc),new DateTimeOffset(2024,2,3,4,5,6,TimeSpan.FromHours(2))})
            foreach(var destination in new[]{null,typeof(string),typeof(int),typeof(InstanceDescriptor)})
            foreach(var context in new (string Name,ITypeDescriptorContext Context)[]{("none",null),("full",full),("empty",empty),("nullSchema",nullSchema),("nullType",nullTypeSchema)})
                Row($"convert.to.{type.Name}.{context.Name}.{value?.GetType().Name??"null"}.{destination?.Name??"null"}",()=>Normalize(converter.ConvertTo(context.Context,CultureInfo.InvariantCulture,value,destination)));
        }
        Row("convert.date.valid",()=>Normalize(schema.GetXamlType(typeof(DateTime)).TypeConverter.ConverterInstance.ConvertFrom(null,CultureInfo.InvariantCulture,"2024-02-03T04:05:06Z")));
        Row("convert.offset.valid",()=>Normalize(schema.GetXamlType(typeof(DateTimeOffset)).TypeConverter.ConverterInstance.ConvertFrom(null,CultureInfo.InvariantCulture," 2024-02-03T04:05:06+02:00 ")));
        Row("convert.offset.culturenull",()=>Normalize(schema.GetXamlType(typeof(DateTimeOffset)).TypeConverter.ConverterInstance.ConvertFrom(null,null,"2024-02-03T04:05:06+02:00")));
        Row("convert.offset.toculturenull",()=>schema.GetXamlType(typeof(DateTimeOffset)).TypeConverter.ConverterInstance.ConvertTo(null,null,new DateTimeOffset(2024,2,3,4,5,6,TimeSpan.Zero),typeof(string)));
        var eventConverter=schema.GetXamlType(typeof(EventHandler)).TypeConverter.ConverterInstance;
        foreach(var config in new[]{"norootservice","nodestinationservice","nullroot","nulldestination","full"})
            Row("convert.event."+config,()=>{var c=new ConverterContext{SchemaContext=schema,RootObject=new EventRoot(),Destination=typeof(EventHandler)};c.Services.UnionWith(new[]{typeof(IRootObjectProvider),typeof(IDestinationTypeProvider)});if(config=="norootservice")c.Services.Remove(typeof(IRootObjectProvider));if(config=="nodestinationservice")c.Services.Remove(typeof(IDestinationTypeProvider));if(config=="nullroot")c.RootObject=null;if(config=="nulldestination")c.Destination=null;return Normalize(eventConverter.ConvertFrom(c,null,"Changed"));});
        foreach(var type in new[]{typeof(string),typeof(int),typeof(DayOfWeek),typeof(Uri),typeof(AttributedFixture)})Row("convert.descriptor."+type.Name,()=>{var c=schema.GetXamlType(type).TypeConverter;return new {c.Name,type=c.ConverterType?.FullName,target=c.TargetType?.Name,same=ReferenceEquals(c.ConverterInstance,c.ConverterInstance)};});
    }
    private static object Normalize(object value)=>value switch {
        Type type=>type.FullName,Type[] types=>types.Select(x=>x.FullName).ToArray(),DateTime date=>date.ToString("O",CultureInfo.InvariantCulture),DateTimeOffset date=>date.ToString("O",CultureInfo.InvariantCulture),Delegate d=>d.Method.Name,
        InstanceDescriptor d=>new{member=d.MemberInfo?.ToString(),arguments=d.Arguments.Cast<object>().Select(Normalize).ToArray(),d.IsComplete},_=>value};
    private sealed class LoggedServices(XamlSchemaContext schema,bool destination):ITypeDescriptorContext,IRootObjectProvider,IDestinationTypeProvider,IXamlSchemaContextProvider,INamespacePrefixLookup {public List<string> Calls=new();public object RootObject{get{Calls.Add("root");return new EventRoot();}}public XamlSchemaContext SchemaContext{get{Calls.Add("schema");return schema;}}public Type GetDestinationType(){Calls.Add("destination");return typeof(EventHandler);}public string LookupPrefix(string ns){Calls.Add("prefix");return "p";}public object GetService(Type type){Calls.Add(type.Name);return type==typeof(IDestinationTypeProvider)&&!destination?null:this;}public IContainer Container=>null;public object Instance=>null;public PropertyDescriptor PropertyDescriptor=>null;public bool OnComponentChanging()=>true;public void OnComponentChanged(){}}
    private sealed class NullTypeSchema:XamlSchemaContext {public override XamlType GetXamlType(Type type)=>null;}
    private sealed class ConverterContext:ITypeDescriptorContext,IXamlTypeResolver,IXamlSchemaContextProvider,INamespacePrefixLookup,IRootObjectProvider,IDestinationTypeProvider
    {
        public HashSet<Type> Services=new();public XamlSchemaContext SchemaContext{get;set;}public object RootObject{get;set;}public Type Destination;
        public IContainer Container=>null;public object Instance=>RootObject;public PropertyDescriptor PropertyDescriptor=>null;public bool OnComponentChanging()=>true;public void OnComponentChanged(){}public object GetService(Type serviceType)=>Services.Contains(serviceType)?this:null;public Type Resolve(string qualifiedTypeName)=>typeof(string);public string LookupPrefix(string ns)=>"p";public Type GetDestinationType()=>Destination;
    }
}

using System;
using System.ComponentModel;
using System.Reflection;
using System.Windows;
public static class Program
{
    [STAThread]public static void Main()
    {
        _=Attached.ValueProperty;
        foreach(var item in new (string,TypeConverter?)[]{("public",new TypeConverter()),("internal",new InternalConverter()),("nested",new Holder.NestedConverter()),("nested-public-holder",new PublicHolder.NestedConverter()),("null",null)})
        {
            var parent=new Descriptor(item.Item2);var view=Create(parent,new DependencyObject());
            try{var result=view.GetConverter();Console.WriteLine($"converter-{item.Item1};{result is null};{ReferenceEquals(result,item.Item2)};{parent.Calls}");}catch(Exception e){Console.WriteLine($"converter-{item.Item1};ERROR:{e.GetType().Name};{parent.Calls}");}
        }
        var sentinel=new InvalidOperationException("sentinel");var throwing=new Descriptor(new TypeConverter()){Failure=sentinel};try{Create(throwing,new DependencyObject()).GetConverter();}catch(Exception e){Console.WriteLine($"converter-throw;{e.GetType().Name};{ReferenceEquals(e,sentinel)};{throwing.Calls}");}
        var provider=(TypeDescriptionProvider)Activator.CreateInstance(typeof(DependencyObject).Assembly.GetType("MS.Internal.ComponentModel.DependencyObjectProvider")!)!;
        foreach(var entry in new (string,object?)[]{("null",null),("type",typeof(DependencyObject)),("object",new DependencyObject()),("foreign",new object())})
        {
            try{var d=provider.GetExtendedTypeDescriptor(entry.Item2!);Console.WriteLine($"guard-{entry.Item1};{d!.GetType().FullName=="MS.Internal.ComponentModel.APCustomTypeDescriptor"};{d.GetProperties()["Attached.Value"] is not null}");}catch(Exception e){Console.WriteLine($"guard-{entry.Item1};ERROR:{e.GetType().Name}");}
        }
        var proxy=new object();var associated=new DependencyObject();TypeDescriptor.CreateAssociation(proxy,associated);
        try{var view=provider.GetExtendedTypeDescriptor(proxy);Console.WriteLine($"association;{view!.GetProperties()["Attached.Value"] is not null}");}finally{TypeDescriptor.RemoveAssociation(proxy,associated);}
    }
    private static ICustomTypeDescriptor Create(ICustomTypeDescriptor parent,object owner)=>(ICustomTypeDescriptor)Activator.CreateInstance(typeof(DependencyObject).Assembly.GetType("MS.Internal.ComponentModel.APCustomTypeDescriptor")!,BindingFlags.Instance|BindingFlags.NonPublic,null,new object[]{parent,owner},null)!;
}
internal sealed class InternalConverter:TypeConverter{}
internal static class Holder { public sealed class NestedConverter:TypeConverter{} }
public static class PublicHolder { public sealed class NestedConverter:TypeConverter{} }
public sealed class Descriptor(TypeConverter? converter):CustomTypeDescriptor
{
    public int Calls {get;private set;}
    public Exception? Failure {get;set;}
    public override TypeConverter? GetConverter(){Calls++;if(Failure is not null)throw Failure;return converter;}
}
public static class Attached
{
    public static readonly DependencyProperty ValueProperty=DependencyProperty.RegisterAttached("Value",typeof(int),typeof(Attached));
    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]public static int GetValue(DependencyObject owner)=>(int)owner.GetValue(ValueProperty);
}

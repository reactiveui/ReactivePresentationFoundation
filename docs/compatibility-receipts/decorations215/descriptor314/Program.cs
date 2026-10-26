using System;
using System.ComponentModel;
using System.Linq;
using System.Windows;
public static class Program
{
    [STAThread]
    public static void Main()
    {
        _=AttachOwner.OpenProperty;_=Foreign.ValueProperty;_=Host.ValueProperty;
        var host=new Host();
        Show("initial",host);
        host.Value=1;host.SetValue(AttachOwner.OpenProperty,0);host.SetValue(AttachOwner.WrongProperty,0);host.SetValue(AttachOwner.NullProperty,null);host.SetValue(AttachOwner.HiddenProperty,7);host.SetValue(Foreign.ValueProperty,9);
        Show("set",host);
        host.ClearValue(AttachOwner.OpenProperty);host.ClearValue(AttachOwner.WrongProperty);host.ClearValue(AttachOwner.NullProperty);host.ClearValue(Foreign.ValueProperty);host.ClearValue(Host.ValueProperty);
        Show("cleared",host);
        Query("other-default",new Other(),null,false);
        Query("other-valid",new Other(),PropertyFilterOptions.Valid,true);
        Query("plain-default",new PlainTarget(),null,false);
        foreach(var filter in new[]{PropertyFilterOptions.None,PropertyFilterOptions.SetValues,PropertyFilterOptions.Valid,PropertyFilterOptions.UnsetValues})
        {
            try{var values=TypeDescriptor.GetProperties(typeof(Host),new Attribute[]{new PropertyFilterAttribute(filter)});Console.WriteLine($"type-{filter};{Names(values)}");}catch(Exception e){Console.WriteLine($"type-{filter};ERROR:{e.GetType().Name}:{(e as ArgumentException)?.ParamName}");}
        }
        AttachOwner.LateProperty=DependencyProperty.RegisterAttached("Late",typeof(int),typeof(AttachOwner));
        Query("late-registration",host,null,true);
    }
    private static void Show(string label,object owner)
    {
        Query(label+"-default",owner,null,false);
        foreach(var filter in new[]{PropertyFilterOptions.None,PropertyFilterOptions.Invalid,PropertyFilterOptions.Valid,PropertyFilterOptions.SetValues,PropertyFilterOptions.UnsetValues,PropertyFilterOptions.Valid|PropertyFilterOptions.SetValues,PropertyFilterOptions.Valid|PropertyFilterOptions.UnsetValues,PropertyFilterOptions.SetValues|PropertyFilterOptions.UnsetValues,PropertyFilterOptions.All,(PropertyFilterOptions)32})
        {Query(label+"-all-"+(int)filter,owner,filter,false);Query(label+"-extended-"+(int)filter,owner,filter,true);}
    }
    private static void Query(string label,object owner,PropertyFilterOptions? filter,bool extended)
    {
        try
        {
            Attribute[]? attrs=filter.HasValue?new Attribute[]{new PropertyFilterAttribute(filter.Value)}:null;
            var values=extended?TypeDescriptor.GetProvider(owner).GetExtendedTypeDescriptor(owner).GetProperties(attrs):TypeDescriptor.GetProperties(owner,attrs);
            Console.WriteLine(label+";"+Names(values));
        }catch(Exception e){Console.WriteLine(label+$";ERROR:{e.GetType().Name}:{(e as ArgumentException)?.ParamName}");}
    }
    private static string Names(PropertyDescriptorCollection values)=>string.Join(",",values.Cast<PropertyDescriptor>().Select(p=>p.Name).Where(n=>n.StartsWith("AttachOwner.")||n=="Foreign.Value"||n=="Value"||n=="Plain").OrderBy(n=>n,StringComparer.Ordinal));
}
[AttributeUsage(AttributeTargets.Class,Inherited=true)]public sealed class TagAttribute:Attribute{}
[Tag]public class Host:DependencyObject
{
    public static readonly DependencyProperty ValueProperty=DependencyProperty.Register(nameof(Value),typeof(int),typeof(Host),new PropertyMetadata(1));
    public int Value {get=>(int)GetValue(ValueProperty);set=>SetValue(ValueProperty,value);}
    public string Plain {get;set;}="";
}
[Tag]public sealed class Other:DependencyObject{}
public sealed class PlainTarget:DependencyObject{}
public sealed class Foreign:DependencyObject
{
    public static readonly DependencyProperty ValueProperty=DependencyProperty.Register(nameof(Value),typeof(int),typeof(Foreign));
    public int Value {get=>(int)GetValue(ValueProperty);set=>SetValue(ValueProperty,value);}
}
public static class AttachOwner
{
    public static readonly DependencyProperty OpenProperty=DependencyProperty.RegisterAttached("Open",typeof(int),typeof(AttachOwner));
    public static readonly DependencyProperty AllowedProperty=DependencyProperty.RegisterAttached("Allowed",typeof(int),typeof(AttachOwner));
    public static readonly DependencyProperty WrongProperty=DependencyProperty.RegisterAttached("Wrong",typeof(int),typeof(AttachOwner));
    public static readonly DependencyProperty TaggedProperty=DependencyProperty.RegisterAttached("Tagged",typeof(int),typeof(AttachOwner));
    public static readonly DependencyProperty UnionProperty=DependencyProperty.RegisterAttached("Union",typeof(int),typeof(AttachOwner));
    public static readonly DependencyProperty NullProperty=DependencyProperty.RegisterAttached("Null",typeof(string),typeof(AttachOwner));
    public static readonly DependencyProperty HiddenProperty=DependencyProperty.RegisterAttached("Hidden",typeof(int),typeof(AttachOwner));
    public static DependencyProperty? LateProperty;
    public static int GetOpen(DependencyObject owner)=>(int)owner.GetValue(OpenProperty);
    public static void SetOpen(DependencyObject owner,int value)=>owner.SetValue(OpenProperty,value);
    [AttachedPropertyBrowsableForType(typeof(Host))]public static int GetAllowed(DependencyObject owner)=>(int)owner.GetValue(AllowedProperty);
    public static void SetAllowed(DependencyObject owner,int value)=>owner.SetValue(AllowedProperty,value);
    [AttachedPropertyBrowsableForType(typeof(Other))]public static int GetWrong(DependencyObject owner)=>(int)owner.GetValue(WrongProperty);
    public static void SetWrong(DependencyObject owner,int value)=>owner.SetValue(WrongProperty,value);
    [AttachedPropertyBrowsableWhenAttributePresent(typeof(TagAttribute))]public static int GetTagged(Host owner)=>(int)owner.GetValue(TaggedProperty);
    public static void SetTagged(Host owner,int value)=>owner.SetValue(TaggedProperty,value);
    [AttachedPropertyBrowsableForType(typeof(Host)),AttachedPropertyBrowsableForType(typeof(Other))]public static int GetUnion(Host owner)=>(int)owner.GetValue(UnionProperty);
    public static void SetUnion(Host owner,int value)=>owner.SetValue(UnionProperty,value);
    public static string? GetNull(DependencyObject owner)=>(string?)owner.GetValue(NullProperty);
    public static void SetNull(DependencyObject owner,string? value)=>owner.SetValue(NullProperty,value);
    [AttachedPropertyBrowsableForType(typeof(Host))]public static int GetLate(DependencyObject owner)=>(int)owner.GetValue(LateProperty!);
    public static void SetLate(DependencyObject owner,int value)=>owner.SetValue(LateProperty!,value);
}

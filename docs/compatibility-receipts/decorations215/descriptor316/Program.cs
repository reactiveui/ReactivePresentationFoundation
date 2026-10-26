using System;
using System.ComponentModel;
using System.Windows;
public static class Program
{
    [STAThread]public static void Main()
    {
        foreach(var item in new[]{("NarrowSetter",Accessors.NarrowSetterProperty),("WrongReturn",Accessors.WrongReturnProperty),("ObjectArg",Accessors.ObjectArgProperty),("SubtypeArg",Accessors.SubtypeArgProperty),("SetterOnly",Accessors.SetterOnlyProperty),("Inherited",DerivedAccess.InheritedProperty),("Hidden",Hidden.ValueProperty),("Mismatch",Mismatch.ValueProperty)})
        {foreach(var ignore in new[]{false,true}){try{var dpd=DependencyPropertyDescriptor.FromName(item.Item2.Name,item.Item2.OwnerType,typeof(Target),ignore);Console.WriteLine($"{item.Item1}-{ignore};{Show(dpd)}");}catch(Exception e){Console.WriteLine($"{item.Item1}-{ignore};ERROR:{e.GetType().Name}");}}}
        foreach(var ignore in new[]{false,true}){var d=DependencyPropertyDescriptor.FromName("Value",typeof(Mismatch),typeof(Mismatch),ignore);Console.WriteLine($"mismatch-own-{ignore};{Show(d)}");}
        foreach(var ignore in new[]{false,true}){var d=DependencyPropertyDescriptor.FromName("Value",typeof(Hidden),typeof(Hidden),ignore);Console.WriteLine($"hidden-own-{ignore};{Show(d)}");}        var storedTarget=new Target();var storedDescriptor=DependencyPropertyDescriptor.FromProperty(Accessors.NarrowSetterProperty,typeof(Target))!;storedDescriptor.SetValue(storedTarget,1);Console.WriteLine($"narrow-storage;{storedTarget.GetValue(Accessors.NarrowSetterProperty)};{Accessors.SetterCalls}");
        var mapping=new ReflectionMapping(TypeDescriptor.GetProvider(typeof(Mismatch)),typeof(Mismatch),typeof(Shape));
        TypeDescriptor.AddProvider(mapping,typeof(Mismatch));
        try{Console.WriteLine("mapped-direct;"+Show(DependencyPropertyDescriptor.FromProperty(Mismatch.ValueProperty,typeof(Mismatch))));}finally{TypeDescriptor.RemoveProvider(mapping,typeof(Mismatch));}
        var dependencyMapping=new ReflectionMapping(TypeDescriptor.GetProvider(typeof(DependencyObject)),typeof(DependencyObject),typeof(Target));
        TypeDescriptor.AddProvider(dependencyMapping,typeof(DependencyObject));
        try{Console.WriteLine("mapped-getter;"+Show(DependencyPropertyDescriptor.FromProperty(Accessors.WrongReturnProperty,typeof(Target))));}finally{TypeDescriptor.RemoveProvider(dependencyMapping,typeof(DependencyObject));}
    }
    private static string Show(DependencyPropertyDescriptor? d)=>d is null?"null":$"{d.Name};{d.IsAttached};{d.PropertyType.Name};{d.ComponentType.Name};{d.IsReadOnly}";
}
public sealed class Target:DependencyObject{}
public static class Accessors
{
    public static readonly DependencyProperty NarrowSetterProperty=DependencyProperty.RegisterAttached("NarrowSetter",typeof(object),typeof(Accessors));
    public static object GetNarrowSetter(DependencyObject d)=>"value";
    public static int SetterCalls;
    public static void SetNarrowSetter(DependencyObject d,string value){SetterCalls++;d.SetValue(NarrowSetterProperty,value);}
    public static readonly DependencyProperty WrongReturnProperty=DependencyProperty.RegisterAttached("WrongReturn",typeof(int),typeof(Accessors));
    public static readonly DependencyProperty ObjectArgProperty=DependencyProperty.RegisterAttached("ObjectArg",typeof(int),typeof(Accessors));
    public static readonly DependencyProperty SubtypeArgProperty=DependencyProperty.RegisterAttached("SubtypeArg",typeof(int),typeof(Accessors));
    public static readonly DependencyProperty SetterOnlyProperty=DependencyProperty.RegisterAttached("SetterOnly",typeof(int),typeof(Accessors));
    public static string GetWrongReturn(DependencyObject d)=>"bad";
    public static int GetObjectArg(object d)=>0;
    public static int GetSubtypeArg(Target d)=>0;
    public static void SetSetterOnly(DependencyObject d,int value){}
}
public class BaseAccess:DependencyObject
{
    public static readonly DependencyProperty InheritedProperty=DependencyProperty.RegisterAttached("Inherited",typeof(int),typeof(DerivedAccess));
    public static int GetInherited(DependencyObject d)=>0;
}
public sealed class DerivedAccess:BaseAccess{}
public class Hidden:DependencyObject
{
    public static readonly DependencyProperty ValueProperty=DependencyProperty.Register("Value",typeof(int),typeof(Hidden));
    private int Value=>0;
}
public class Mismatch:DependencyObject
{
    public static readonly DependencyProperty ValueProperty=DependencyProperty.Register("Value",typeof(int),typeof(Mismatch));
    public string Value=>"bad";
}
public sealed class Shape { public int Value=>0; }
public sealed class ReflectionMapping(TypeDescriptionProvider parent,Type original,Type reflection):TypeDescriptionProvider(parent)
{
    public override Type GetReflectionType(Type objectType,object? instance)=>objectType==original?reflection:base.GetReflectionType(objectType,instance);
}